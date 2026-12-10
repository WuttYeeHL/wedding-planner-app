using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using WeddingPlanner.Application.Events;
using WeddingPlanner.Application.Weddings;
using WeddingPlanner.Domain.Events;
using WeddingPlanner.Domain.Weddings;
using WeddingPlanner.IntegrationTests.Fixtures;

namespace WeddingPlanner.IntegrationTests.Persistence;

/// <summary>
/// The membership filter runs as SQL, so it is tested against real SQL Server
/// (the unit tests' fake repository only imitates it).
/// </summary>
public class EventRepositoryTests(WeddingPlannerApiFactory factory)
{
    private static readonly DateTime UtcNow = new(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Get_returns_the_event_for_a_member()
    {
        var ownerId = await TestUsers.CreateAsync(factory, Ct);
        var wedding = await SaveWeddingAsync(ownerId);
        var ceremony = await SaveEventAsync(wedding.Id, "Ceremony");

        var loaded = await GetForMemberAsync(wedding.Id, ceremony.Id, ownerId);

        loaded.Should().NotBeNull();
        loaded.Id.Should().Be(ceremony.Id);
        loaded.Name.Should().Be("Ceremony");
    }

    [Fact]
    public async Task Get_returns_null_for_a_user_who_is_not_a_member()
    {
        var ownerId = await TestUsers.CreateAsync(factory, Ct);
        var otherUserId = await TestUsers.CreateAsync(factory, Ct);
        var wedding = await SaveWeddingAsync(ownerId);
        var ceremony = await SaveEventAsync(wedding.Id, "Ceremony");

        var loaded = await GetForMemberAsync(wedding.Id, ceremony.Id, otherUserId);

        loaded.Should().BeNull();
    }

    [Fact]
    public async Task Get_returns_null_when_the_event_belongs_to_another_wedding()
    {
        // The user is a member of both weddings, so only the wedding id check stops this.
        var ownerId = await TestUsers.CreateAsync(factory, Ct);
        var wedding = await SaveWeddingAsync(ownerId);
        var otherWedding = await SaveWeddingAsync(ownerId);
        var otherEvent = await SaveEventAsync(otherWedding.Id, "Ceremony");

        var loaded = await GetForMemberAsync(wedding.Id, otherEvent.Id, ownerId);

        loaded.Should().BeNull();
    }

    [Fact]
    public async Task Get_returns_null_for_an_event_that_does_not_exist()
    {
        var ownerId = await TestUsers.CreateAsync(factory, Ct);
        var wedding = await SaveWeddingAsync(ownerId);

        var loaded = await GetForMemberAsync(wedding.Id, Guid.NewGuid(), ownerId);

        loaded.Should().BeNull();
    }

    [Fact]
    public async Task List_returns_only_the_weddings_events_for_a_member()
    {
        var ownerId = await TestUsers.CreateAsync(factory, Ct);
        var wedding = await SaveWeddingAsync(ownerId);
        var otherWedding = await SaveWeddingAsync(ownerId);
        var ceremony = await SaveEventAsync(wedding.Id, "Ceremony");
        var reception = await SaveEventAsync(wedding.Id, "Reception");
        await SaveEventAsync(otherWedding.Id, "Other wedding's event");

        var list = await ListForMemberAsync(wedding.Id, ownerId);

        list.Select(e => e.Id).Should().BeEquivalentTo([ceremony.Id, reception.Id]);
    }

    [Fact]
    public async Task List_is_empty_for_a_user_who_is_not_a_member()
    {
        var ownerId = await TestUsers.CreateAsync(factory, Ct);
        var otherUserId = await TestUsers.CreateAsync(factory, Ct);
        var wedding = await SaveWeddingAsync(ownerId);
        await SaveEventAsync(wedding.Id, "Ceremony");

        var list = await ListForMemberAsync(wedding.Id, otherUserId);

        list.Should().BeEmpty();
    }

    [Fact]
    public async Task Changes_to_a_loaded_event_are_saved()
    {
        var ownerId = await TestUsers.CreateAsync(factory, Ct);
        var wedding = await SaveWeddingAsync(ownerId);
        var ceremony = await SaveEventAsync(wedding.Id, "Ceremony");

        using (var scope = factory.Services.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IEventRepository>();
            var loaded = await repository.GetForMemberAsync(wedding.Id, ceremony.Id, ownerId, Ct);
            loaded!.Update("Reception", null, null, "The Hall", null);
            await repository.SaveChangesAsync(Ct);
        }

        var reloaded = await GetForMemberAsync(wedding.Id, ceremony.Id, ownerId);
        reloaded!.Name.Should().Be("Reception");
        reloaded.VenueName.Should().Be("The Hall");
    }

    [Fact]
    public async Task Removed_event_is_deleted()
    {
        var ownerId = await TestUsers.CreateAsync(factory, Ct);
        var wedding = await SaveWeddingAsync(ownerId);
        var ceremony = await SaveEventAsync(wedding.Id, "Ceremony");

        using (var scope = factory.Services.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IEventRepository>();
            var loaded = await repository.GetForMemberAsync(wedding.Id, ceremony.Id, ownerId, Ct);
            repository.Remove(loaded!);
            await repository.SaveChangesAsync(Ct);
        }

        var reloaded = await GetForMemberAsync(wedding.Id, ceremony.Id, ownerId);
        reloaded.Should().BeNull();
    }

    [Fact]
    public void Event_service_and_its_dependencies_are_registered()
    {
        // Catches a missing DI registration (repository, validators, clock) before the endpoints exist.
        using var scope = factory.Services.CreateScope();

        var service = scope.ServiceProvider.GetService<EventService>();

        service.Should().NotBeNull();
    }

    // Each call uses its own scope (and so its own DbContext), like separate HTTP requests do.
    private async Task<Wedding> SaveWeddingAsync(Guid ownerId)
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IWeddingRepository>();

        var wedding = Wedding.Create("Alex & Sam", null, 10_000m, ownerId, UtcNow);
        repository.Add(wedding);
        await repository.SaveChangesAsync(Ct);

        return wedding;
    }

    private async Task<WeddingEvent> SaveEventAsync(Guid weddingId, string name)
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IEventRepository>();

        var weddingEvent = WeddingEvent.Create(weddingId, name, null, null, null, null, UtcNow);
        repository.Add(weddingEvent);
        await repository.SaveChangesAsync(Ct);

        return weddingEvent;
    }

    private async Task<WeddingEvent?> GetForMemberAsync(Guid weddingId, Guid eventId, Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IEventRepository>();

        return await repository.GetForMemberAsync(weddingId, eventId, userId, Ct);
    }

    private async Task<IReadOnlyList<WeddingEvent>> ListForMemberAsync(Guid weddingId, Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IEventRepository>();

        return await repository.ListForMemberAsync(weddingId, userId, Ct);
    }
}
