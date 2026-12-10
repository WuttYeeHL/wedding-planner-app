using AwesomeAssertions;
using WeddingPlanner.Application.Common;
using WeddingPlanner.Application.Events;
using WeddingPlanner.Application.Weddings;
using WeddingPlanner.Domain.Events;
using WeddingPlanner.Domain.Weddings;
using WeddingPlanner.UnitTests.Application.Fakes;

namespace WeddingPlanner.UnitTests.Application.Events;

public class EventServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private readonly FakeWeddingRepository _weddings = new();
    private readonly FakeEventRepository _events;
    private readonly EventService _service;

    public EventServiceTests()
    {
        _events = new FakeEventRepository(_weddings);
        _service = new EventService(
            new CreateEventRequestValidator(),
            new UpdateEventRequestValidator(),
            _weddings,
            _events,
            new FixedTimeProvider(Now));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static CreateEventRequest CeremonyRequest() =>
        new("  Ceremony ", new DateOnly(2027, 11, 20), new TimeOnly(15, 30), "Kumeu Valley Estate", "1 Vineyard Road, Kumeu");

    // ---- Create ----

    [Fact]
    public async Task Create_saves_the_event_for_a_member()
    {
        var wedding = AddWedding(owner: UserId);

        var result = await _service.CreateAsync(wedding.Id, UserId, CeremonyRequest(), Ct);

        result.IsSuccess.Should().BeTrue();
        var saved = _events.Events.Should().ContainSingle().Subject;
        _events.SaveCount.Should().Be(1);
        result.Value.Should().Be(new EventResponse(
            saved.Id, wedding.Id, "Ceremony", new DateOnly(2027, 11, 20), new TimeOnly(15, 30),
            "Kumeu Valley Estate", "1 Vineyard Road, Kumeu", Now.UtcDateTime));
    }

    [Fact]
    public async Task Create_uses_utc_time_from_the_time_provider()
    {
        var wedding = AddWedding(owner: UserId);

        var result = await _service.CreateAsync(wedding.Id, UserId, CeremonyRequest(), Ct);

        result.Value.CreatedAtUtc.Should().Be(Now.UtcDateTime);
        result.Value.CreatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task Create_with_invalid_request_returns_validation_error_without_saving()
    {
        var wedding = AddWedding(owner: UserId);
        var request = CeremonyRequest() with { Name = "" };

        var result = await _service.CreateAsync(wedding.Id, UserId, request, Ct);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.ValidationErrors.Should().ContainKey(nameof(CreateEventRequest.Name));
        _events.Events.Should().BeEmpty();
        _events.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Create_for_a_wedding_the_user_is_not_a_member_of_returns_not_found()
    {
        var wedding = AddWedding(owner: OtherUserId);

        var result = await _service.CreateAsync(wedding.Id, UserId, CeremonyRequest(), Ct);

        result.Error.Should().Be(WeddingErrors.NotFound);
        _events.Events.Should().BeEmpty();
    }

    [Fact]
    public async Task Create_for_a_non_member_returns_not_found_even_when_the_request_is_invalid()
    {
        var wedding = AddWedding(owner: OtherUserId);

        var result = await _service.CreateAsync(wedding.Id, UserId, CeremonyRequest() with { Name = "" }, Ct);

        result.Error.Should().Be(WeddingErrors.NotFound);
    }

    [Fact]
    public async Task Create_for_a_wedding_that_does_not_exist_returns_not_found()
    {
        var result = await _service.CreateAsync(Guid.NewGuid(), UserId, CeremonyRequest(), Ct);

        result.Error.Should().Be(WeddingErrors.NotFound);
    }

    // ---- List ----

    [Fact]
    public async Task List_returns_only_the_weddings_events()
    {
        var wedding = AddWedding(owner: UserId);
        var otherWedding = AddWedding(owner: UserId);
        var ceremony = AddEvent(wedding, "Ceremony", null, null);
        AddEvent(otherWedding, "Other wedding's event", null, null);

        var result = await _service.ListAsync(wedding.Id, UserId, Ct);

        result.Value.Should().ContainSingle().Which.Id.Should().Be(ceremony.Id);
    }

    [Fact]
    public async Task List_orders_by_date_then_start_time_with_missing_values_last_then_by_name()
    {
        var wedding = AddWedding(owner: UserId);
        var day1 = new DateOnly(2027, 11, 20);
        var day2 = new DateOnly(2027, 11, 21);
        AddEvent(wedding, "Undated b", null, null);
        AddEvent(wedding, "Day 2 lunch", day2, new TimeOnly(12, 0));
        AddEvent(wedding, "Day 1 untimed", day1, null);
        AddEvent(wedding, "undated a", null, null);
        AddEvent(wedding, "Day 1 reception", day1, new TimeOnly(18, 0));
        AddEvent(wedding, "Day 1 ceremony", day1, new TimeOnly(15, 0));

        var result = await _service.ListAsync(wedding.Id, UserId, Ct);

        result.Value.Select(e => e.Name).Should().Equal(
            "Day 1 ceremony", "Day 1 reception", "Day 1 untimed", "Day 2 lunch", "undated a", "Undated b");
    }

    [Fact]
    public async Task List_is_empty_for_a_wedding_with_no_events()
    {
        var wedding = AddWedding(owner: UserId);

        var result = await _service.ListAsync(wedding.Id, UserId, Ct);

        result.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task List_for_a_wedding_the_user_is_not_a_member_of_returns_not_found()
    {
        var wedding = AddWedding(owner: OtherUserId);
        AddEvent(wedding, "Ceremony", null, null);

        var result = await _service.ListAsync(wedding.Id, UserId, Ct);

        result.Error.Should().Be(WeddingErrors.NotFound);
    }

    // ---- Get ----

    [Fact]
    public async Task Get_returns_the_event_for_a_member()
    {
        var wedding = AddWedding(owner: UserId);
        var ceremony = AddEvent(wedding, "Ceremony", null, null);

        var result = await _service.GetByIdAsync(wedding.Id, ceremony.Id, UserId, Ct);

        result.Value.Id.Should().Be(ceremony.Id);
        result.Value.Name.Should().Be("Ceremony");
    }

    [Fact]
    public async Task Get_returns_not_found_for_a_user_who_is_not_a_member()
    {
        var wedding = AddWedding(owner: OtherUserId);
        var ceremony = AddEvent(wedding, "Ceremony", null, null);

        var result = await _service.GetByIdAsync(wedding.Id, ceremony.Id, UserId, Ct);

        result.Error.Should().Be(EventErrors.NotFound);
    }

    [Fact]
    public async Task Get_returns_not_found_when_the_event_belongs_to_another_wedding()
    {
        var wedding = AddWedding(owner: UserId);
        var otherWedding = AddWedding(owner: UserId);
        var otherEvent = AddEvent(otherWedding, "Ceremony", null, null);

        var result = await _service.GetByIdAsync(wedding.Id, otherEvent.Id, UserId, Ct);

        result.Error.Should().Be(EventErrors.NotFound);
    }

    [Fact]
    public async Task Get_returns_not_found_for_an_event_that_does_not_exist()
    {
        var wedding = AddWedding(owner: UserId);

        var result = await _service.GetByIdAsync(wedding.Id, Guid.NewGuid(), UserId, Ct);

        result.Error.Should().Be(EventErrors.NotFound);
    }

    // ---- Update ----

    [Fact]
    public async Task Update_replaces_the_details_and_saves()
    {
        var wedding = AddWedding(owner: UserId);
        var ceremony = AddEvent(wedding, "Ceremony", new DateOnly(2027, 11, 20), new TimeOnly(15, 0));
        var request = new UpdateEventRequest("Reception", new DateOnly(2027, 11, 21), null, "  The Hall ", null);

        var result = await _service.UpdateAsync(wedding.Id, ceremony.Id, UserId, request, Ct);

        result.Value.Should().Be(new EventResponse(
            ceremony.Id, wedding.Id, "Reception", new DateOnly(2027, 11, 21), null, "The Hall", null, Now.UtcDateTime));
        ceremony.Name.Should().Be("Reception");
        _events.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Update_with_invalid_request_returns_validation_error_without_changing_or_saving()
    {
        var wedding = AddWedding(owner: UserId);
        var ceremony = AddEvent(wedding, "Ceremony", null, null);

        var result = await _service.UpdateAsync(
            wedding.Id, ceremony.Id, UserId, new UpdateEventRequest("", null, null, null, null), Ct);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        ceremony.Name.Should().Be("Ceremony");
        _events.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Update_returns_not_found_for_a_user_who_is_not_a_member()
    {
        var wedding = AddWedding(owner: OtherUserId);
        var ceremony = AddEvent(wedding, "Ceremony", null, null);

        var result = await _service.UpdateAsync(
            wedding.Id, ceremony.Id, UserId, new UpdateEventRequest("Reception", null, null, null, null), Ct);

        result.Error.Should().Be(EventErrors.NotFound);
        ceremony.Name.Should().Be("Ceremony");
    }

    // ---- Delete ----

    [Fact]
    public async Task Delete_removes_the_event_and_saves()
    {
        var wedding = AddWedding(owner: UserId);
        var ceremony = AddEvent(wedding, "Ceremony", null, null);

        var result = await _service.DeleteAsync(wedding.Id, ceremony.Id, UserId, Ct);

        result.IsSuccess.Should().BeTrue();
        _events.Events.Should().BeEmpty();
        _events.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Delete_returns_not_found_for_a_user_who_is_not_a_member()
    {
        var wedding = AddWedding(owner: OtherUserId);
        var ceremony = AddEvent(wedding, "Ceremony", null, null);

        var result = await _service.DeleteAsync(wedding.Id, ceremony.Id, UserId, Ct);

        result.Error.Should().Be(EventErrors.NotFound);
        _events.Events.Should().ContainSingle();
    }

    [Fact]
    public async Task Delete_returns_not_found_when_the_event_belongs_to_another_wedding()
    {
        var wedding = AddWedding(owner: UserId);
        var otherWedding = AddWedding(owner: UserId);
        var otherEvent = AddEvent(otherWedding, "Ceremony", null, null);

        var result = await _service.DeleteAsync(wedding.Id, otherEvent.Id, UserId, Ct);

        result.Error.Should().Be(EventErrors.NotFound);
        _events.Events.Should().ContainSingle();
    }

    private Wedding AddWedding(Guid owner)
    {
        var wedding = Wedding.Create("Alex & Sam", null, 10_000m, owner, Now.UtcDateTime);
        _weddings.Weddings.Add(wedding);
        return wedding;
    }

    private WeddingEvent AddEvent(Wedding wedding, string name, DateOnly? date, TimeOnly? startTime)
    {
        var weddingEvent = WeddingEvent.Create(wedding.Id, name, date, startTime, null, null, Now.UtcDateTime);
        _events.Events.Add(weddingEvent);
        return weddingEvent;
    }
}
