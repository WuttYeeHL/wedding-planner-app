using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using WeddingPlanner.Application.Weddings;
using WeddingPlanner.Domain.Weddings;
using WeddingPlanner.IntegrationTests.Fixtures;

namespace WeddingPlanner.IntegrationTests.Persistence;

/// <summary>
/// The membership filter runs as SQL, so it is tested against real SQL Server
/// (the unit tests' fake repository only imitates it).
/// </summary>
public class WeddingRepositoryTests(WeddingPlannerApiFactory factory)
{
    private static readonly DateTime UtcNow = new(2026, 12, 9, 10, 30, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Get_returns_the_wedding_with_its_members_for_a_member()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = await TestUsers.CreateAsync(factory, ct);
        var wedding = await SaveWeddingAsync("Alex & Sam", ownerId, ct);

        var loaded = await GetForMemberAsync(wedding.Id, ownerId, ct);

        loaded.Should().NotBeNull();
        loaded.Id.Should().Be(wedding.Id);
        loaded.Members.Should().ContainSingle().Which.UserId.Should().Be(ownerId);
    }

    [Fact]
    public async Task Get_returns_null_for_a_user_who_is_not_a_member()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = await TestUsers.CreateAsync(factory, ct);
        var otherUserId = await TestUsers.CreateAsync(factory, ct);
        var wedding = await SaveWeddingAsync("Alex & Sam", ownerId, ct);

        var loaded = await GetForMemberAsync(wedding.Id, otherUserId, ct);

        loaded.Should().BeNull();
    }

    [Fact]
    public async Task Get_returns_null_for_a_wedding_that_does_not_exist()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = await TestUsers.CreateAsync(factory, ct);

        var loaded = await GetForMemberAsync(Guid.NewGuid(), userId, ct);

        loaded.Should().BeNull();
    }

    [Fact]
    public async Task List_returns_only_the_users_weddings_with_their_members()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = await TestUsers.CreateAsync(factory, ct);
        var otherUserId = await TestUsers.CreateAsync(factory, ct);
        var first = await SaveWeddingAsync("First", userId, ct);
        var second = await SaveWeddingAsync("Second", userId, ct);
        await SaveWeddingAsync("Someone else's", otherUserId, ct);

        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IWeddingRepository>();
        var list = await repository.ListForMemberAsync(userId, ct);

        list.Select(w => w.Id).Should().BeEquivalentTo([first.Id, second.Id]);
        list.Should().AllSatisfy(w => w.Members.Should().ContainSingle().Which.UserId.Should().Be(userId));
    }

    [Fact]
    public async Task List_is_empty_for_a_user_with_no_weddings()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = await TestUsers.CreateAsync(factory, ct);

        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IWeddingRepository>();
        var list = await repository.ListForMemberAsync(userId, ct);

        list.Should().BeEmpty();
    }

    // Each call uses its own scope (and so its own DbContext), like separate HTTP requests do.
    private async Task<Wedding> SaveWeddingAsync(string name, Guid ownerId, CancellationToken ct)
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IWeddingRepository>();

        var wedding = Wedding.Create(name, null, 10_000m, ownerId, UtcNow);
        repository.Add(wedding);
        await repository.SaveChangesAsync(ct);

        return wedding;
    }

    private async Task<Wedding?> GetForMemberAsync(Guid weddingId, Guid userId, CancellationToken ct)
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IWeddingRepository>();

        return await repository.GetForMemberAsync(weddingId, userId, ct);
    }
}
