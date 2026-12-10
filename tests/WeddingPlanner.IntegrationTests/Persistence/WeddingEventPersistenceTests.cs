using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WeddingPlanner.Domain.Events;
using WeddingPlanner.Domain.Weddings;
using WeddingPlanner.Infrastructure.Persistence;
using WeddingPlanner.IntegrationTests.Fixtures;

namespace WeddingPlanner.IntegrationTests.Persistence;

/// <summary>Proves the EF Core mapping for events works against real SQL Server.</summary>
public class WeddingEventPersistenceTests(WeddingPlannerApiFactory factory)
{
    private static readonly DateTime UtcNow = new(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Event_round_trips()
    {
        var ct = TestContext.Current.CancellationToken;
        var wedding = await SaveWeddingAsync(ct);
        var weddingEvent = WeddingEvent.Create(
            wedding.Id, "Ceremony", new DateOnly(2027, 11, 20), new TimeOnly(15, 30),
            "Kumeu Valley Estate", "1 Vineyard Road, Kumeu", UtcNow);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Events.Add(weddingEvent);
            await db.SaveChangesAsync(ct);
        }

        // A fresh context, so the event is really read from the database, not EF's in-memory tracking.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var loaded = await db.Events.SingleAsync(e => e.Id == weddingEvent.Id, ct);

            loaded.WeddingId.Should().Be(wedding.Id);
            loaded.Name.Should().Be("Ceremony");
            loaded.Date.Should().Be(new DateOnly(2027, 11, 20));
            loaded.StartTime.Should().Be(new TimeOnly(15, 30));
            loaded.VenueName.Should().Be("Kumeu Valley Estate");
            loaded.VenueAddress.Should().Be("1 Vineyard Road, Kumeu");
            loaded.CreatedAtUtc.Should().Be(UtcNow);
            loaded.CreatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
        }
    }

    [Fact]
    public async Task Event_with_only_a_name_round_trips_with_nulls()
    {
        var ct = TestContext.Current.CancellationToken;
        var wedding = await SaveWeddingAsync(ct);
        var weddingEvent = WeddingEvent.Create(wedding.Id, "Tea ceremony", null, null, null, null, UtcNow);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Events.Add(weddingEvent);
            await db.SaveChangesAsync(ct);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var loaded = await db.Events.SingleAsync(e => e.Id == weddingEvent.Id, ct);

            loaded.Date.Should().BeNull();
            loaded.StartTime.Should().BeNull();
            loaded.VenueName.Should().BeNull();
            loaded.VenueAddress.Should().BeNull();
        }
    }

    [Fact]
    public async Task Event_for_a_wedding_that_does_not_exist_is_rejected_by_the_database()
    {
        var ct = TestContext.Current.CancellationToken;
        var weddingEvent = WeddingEvent.Create(Guid.NewGuid(), "Ceremony", null, null, null, null, UtcNow);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Events.Add(weddingEvent);

        var act = () => db.SaveChangesAsync(ct);

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Deleting_a_wedding_deletes_its_events()
    {
        var ct = TestContext.Current.CancellationToken;
        var wedding = await SaveWeddingAsync(ct);
        var weddingEvent = WeddingEvent.Create(wedding.Id, "Ceremony", null, null, null, null, UtcNow);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Events.Add(weddingEvent);
            await db.SaveChangesAsync(ct);
        }

        // ExecuteDeleteAsync sends a DELETE straight to SQL Server, so this tests the database's
        // ON DELETE CASCADE rule rather than EF deleting tracked events itself.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Weddings.Where(w => w.Id == wedding.Id).ExecuteDeleteAsync(ct);

            var exists = await db.Events.AnyAsync(e => e.Id == weddingEvent.Id, ct);
            exists.Should().BeFalse();
        }
    }

    private async Task<Wedding> SaveWeddingAsync(CancellationToken ct)
    {
        var userId = await TestUsers.CreateAsync(factory, ct);
        var wedding = Wedding.Create("Alex & Sam", null, 0m, userId, UtcNow);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Weddings.Add(wedding);
        await db.SaveChangesAsync(ct);

        return wedding;
    }
}
