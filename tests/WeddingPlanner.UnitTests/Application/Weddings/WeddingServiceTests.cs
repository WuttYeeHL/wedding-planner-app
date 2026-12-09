using AwesomeAssertions;
using WeddingPlanner.Application.Common;
using WeddingPlanner.Application.Weddings;
using WeddingPlanner.Domain.Weddings;

namespace WeddingPlanner.UnitTests.Application.Weddings;

public class WeddingServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 30, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private readonly FakeWeddingRepository _repository = new();
    private readonly WeddingService _service;

    public WeddingServiceTests()
    {
        _service = new WeddingService(new CreateWeddingRequestValidator(), _repository, new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task Create_with_invalid_request_returns_validation_error_without_saving()
    {
        var request = new CreateWeddingRequest("", null, -1m);

        var result = await _service.CreateAsync(UserId, request, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.ValidationErrors.Should().ContainKeys(
            nameof(CreateWeddingRequest.Name), nameof(CreateWeddingRequest.TotalBudget));
        _repository.Weddings.Should().BeEmpty();
        _repository.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Create_saves_the_wedding_with_the_user_as_owner()
    {
        var request = new CreateWeddingRequest("  Alex & Sam ", new DateOnly(2027, 11, 20), 35_000m);

        var result = await _service.CreateAsync(UserId, request, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        var saved = _repository.Weddings.Should().ContainSingle().Subject;
        saved.Members.Should().ContainSingle().Which.UserId.Should().Be(UserId);
        _repository.SaveCount.Should().Be(1);

        result.Value.Should().Be(new WeddingResponse(
            saved.Id, "Alex & Sam", new DateOnly(2027, 11, 20), 35_000m, Now.UtcDateTime, WeddingRole.Owner));
    }

    [Fact]
    public async Task Create_uses_utc_time_from_the_time_provider()
    {
        var result = await _service.CreateAsync(
            UserId, new CreateWeddingRequest("Alex & Sam", null, 0m), TestContext.Current.CancellationToken);

        result.Value.CreatedAtUtc.Should().Be(Now.UtcDateTime);
        result.Value.CreatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task Get_returns_the_wedding_for_a_member()
    {
        var wedding = AddWedding("Alex & Sam", new DateOnly(2027, 11, 20), owner: UserId);

        var result = await _service.GetByIdAsync(wedding.Id, UserId, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(wedding.Id);
        result.Value.MyRole.Should().Be(WeddingRole.Owner);
    }

    [Fact]
    public async Task Get_returns_not_found_for_a_user_who_is_not_a_member()
    {
        var wedding = AddWedding("Alex & Sam", new DateOnly(2027, 11, 20), owner: OtherUserId);

        var result = await _service.GetByIdAsync(wedding.Id, UserId, TestContext.Current.CancellationToken);

        result.Error.Should().Be(WeddingErrors.NotFound);
    }

    [Fact]
    public async Task Get_returns_not_found_for_a_wedding_that_does_not_exist()
    {
        var result = await _service.GetByIdAsync(Guid.NewGuid(), UserId, TestContext.Current.CancellationToken);

        result.Error.Should().Be(WeddingErrors.NotFound);
    }

    [Fact]
    public async Task List_returns_only_the_users_weddings()
    {
        var mine = AddWedding("Alex & Sam", new DateOnly(2027, 11, 20), owner: UserId);
        AddWedding("Someone Else", new DateOnly(2027, 1, 1), owner: OtherUserId);

        var list = await _service.ListMineAsync(UserId, TestContext.Current.CancellationToken);

        list.Should().ContainSingle().Which.Should().Be(
            new WeddingSummaryResponse(mine.Id, "Alex & Sam", new DateOnly(2027, 11, 20), WeddingRole.Owner));
    }

    [Fact]
    public async Task List_orders_by_date_with_undated_weddings_last_then_by_name()
    {
        AddWedding("Undated B", null, owner: UserId);
        AddWedding("Later", new DateOnly(2028, 3, 1), owner: UserId);
        AddWedding("undated a", null, owner: UserId);
        AddWedding("Sooner", new DateOnly(2027, 2, 1), owner: UserId);

        var list = await _service.ListMineAsync(UserId, TestContext.Current.CancellationToken);

        list.Select(w => w.Name).Should().Equal("Sooner", "Later", "undated a", "Undated B");
    }

    [Fact]
    public async Task List_is_empty_for_a_user_with_no_weddings()
    {
        AddWedding("Someone Else", null, owner: OtherUserId);

        var list = await _service.ListMineAsync(UserId, TestContext.Current.CancellationToken);

        list.Should().BeEmpty();
    }

    private Wedding AddWedding(string name, DateOnly? date, Guid owner)
    {
        var wedding = Wedding.Create(name, date, 10_000m, owner, Now.UtcDateTime);
        _repository.Weddings.Add(wedding);
        return wedding;
    }

    /// <summary>In-memory repository that applies the same membership filter as the real one.</summary>
    private sealed class FakeWeddingRepository : IWeddingRepository
    {
        public List<Wedding> Weddings { get; } = [];

        public int SaveCount { get; private set; }

        public void Add(Wedding wedding) => Weddings.Add(wedding);

        public Task<Wedding?> GetForMemberAsync(Guid weddingId, Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Weddings.SingleOrDefault(w => w.Id == weddingId && IsMember(w, userId)));

        public Task<IReadOnlyList<Wedding>> ListForMemberAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Wedding>>(Weddings.Where(w => IsMember(w, userId)).ToList());

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveCount++;
            return Task.CompletedTask;
        }

        private static bool IsMember(Wedding wedding, Guid userId) => wedding.Members.Any(m => m.UserId == userId);
    }

    /// <summary>A clock that always returns the same time.</summary>
    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
