using AwesomeAssertions;
using WeddingPlanner.Domain.Events;

namespace WeddingPlanner.UnitTests.Domain.Events;

public class WeddingEventTests
{
    private static readonly Guid WeddingId = Guid.NewGuid();
    private static readonly DateTime UtcNow = new(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly EventDate = new(2027, 11, 20);
    private static readonly TimeOnly StartTime = new(15, 30);

    private static WeddingEvent CreateCeremony() =>
        WeddingEvent.Create(WeddingId, "Ceremony", EventDate, StartTime, "Kumeu Valley Estate", "1 Vineyard Road, Kumeu", UtcNow);

    [Fact]
    public void Create_sets_the_details()
    {
        var weddingEvent = CreateCeremony();

        weddingEvent.Id.Should().NotBeEmpty();
        weddingEvent.WeddingId.Should().Be(WeddingId);
        weddingEvent.Name.Should().Be("Ceremony");
        weddingEvent.Date.Should().Be(EventDate);
        weddingEvent.StartTime.Should().Be(StartTime);
        weddingEvent.VenueName.Should().Be("Kumeu Valley Estate");
        weddingEvent.VenueAddress.Should().Be("1 Vineyard Road, Kumeu");
        weddingEvent.CreatedAtUtc.Should().Be(UtcNow);
    }

    [Fact]
    public void Create_allows_only_a_name()
    {
        var weddingEvent = WeddingEvent.Create(WeddingId, "Tea ceremony", null, null, null, null, UtcNow);

        weddingEvent.Date.Should().BeNull();
        weddingEvent.StartTime.Should().BeNull();
        weddingEvent.VenueName.Should().BeNull();
        weddingEvent.VenueAddress.Should().BeNull();
    }

    [Fact]
    public void Create_trims_the_text()
    {
        var weddingEvent = WeddingEvent.Create(WeddingId, "  Ceremony  ", null, null, "  Venue  ", "  Address  ", UtcNow);

        weddingEvent.Name.Should().Be("Ceremony");
        weddingEvent.VenueName.Should().Be("Venue");
        weddingEvent.VenueAddress.Should().Be("Address");
    }

    [Fact]
    public void Create_stores_blank_venue_text_as_null()
    {
        var weddingEvent = WeddingEvent.Create(WeddingId, "Ceremony", null, null, "   ", "", UtcNow);

        weddingEvent.VenueName.Should().BeNull();
        weddingEvent.VenueAddress.Should().BeNull();
    }

    [Fact]
    public void Create_gives_each_event_its_own_id()
    {
        CreateCeremony().Id.Should().NotBe(CreateCeremony().Id);
    }

    [Fact]
    public void Create_rejects_an_empty_wedding_id()
    {
        var act = () => WeddingEvent.Create(Guid.Empty, "Ceremony", null, null, null, null, UtcNow);

        act.Should().Throw<ArgumentException>().WithParameterName("weddingId");
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Create_rejects_a_time_that_is_not_utc(DateTimeKind kind)
    {
        var notUtc = DateTime.SpecifyKind(UtcNow, kind);

        var act = () => WeddingEvent.Create(WeddingId, "Ceremony", null, null, null, null, notUtc);

        act.Should().Throw<ArgumentException>().WithParameterName("utcNow");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_a_blank_name(string name)
    {
        var act = () => WeddingEvent.Create(WeddingId, name, null, null, null, null, UtcNow);

        act.Should().Throw<ArgumentException>().WithParameterName("name");
    }

    [Fact]
    public void Create_allows_text_of_exactly_the_maximum_lengths()
    {
        var weddingEvent = WeddingEvent.Create(
            WeddingId,
            new string('a', EventConstraints.NameMaxLength),
            null,
            null,
            new string('b', EventConstraints.VenueNameMaxLength),
            new string('c', EventConstraints.VenueAddressMaxLength),
            UtcNow);

        weddingEvent.Name.Should().HaveLength(EventConstraints.NameMaxLength);
        weddingEvent.VenueName.Should().HaveLength(EventConstraints.VenueNameMaxLength);
        weddingEvent.VenueAddress.Should().HaveLength(EventConstraints.VenueAddressMaxLength);
    }

    [Fact]
    public void Create_rejects_a_name_longer_than_the_maximum()
    {
        var name = new string('a', EventConstraints.NameMaxLength + 1);

        var act = () => WeddingEvent.Create(WeddingId, name, null, null, null, null, UtcNow);

        act.Should().Throw<ArgumentException>().WithParameterName("name");
    }

    [Fact]
    public void Create_rejects_a_venue_name_longer_than_the_maximum()
    {
        var venueName = new string('a', EventConstraints.VenueNameMaxLength + 1);

        var act = () => WeddingEvent.Create(WeddingId, "Ceremony", null, null, venueName, null, UtcNow);

        act.Should().Throw<ArgumentException>().WithParameterName("venueName");
    }

    [Fact]
    public void Create_rejects_a_venue_address_longer_than_the_maximum()
    {
        var venueAddress = new string('a', EventConstraints.VenueAddressMaxLength + 1);

        var act = () => WeddingEvent.Create(WeddingId, "Ceremony", null, null, null, venueAddress, UtcNow);

        act.Should().Throw<ArgumentException>().WithParameterName("venueAddress");
    }

    [Fact]
    public void Update_replaces_the_details_but_keeps_the_id_wedding_and_creation_time()
    {
        var weddingEvent = CreateCeremony();
        var id = weddingEvent.Id;
        var newDate = new DateOnly(2027, 11, 21);

        weddingEvent.Update("Reception", newDate, new TimeOnly(18, 0), null, null);

        weddingEvent.Name.Should().Be("Reception");
        weddingEvent.Date.Should().Be(newDate);
        weddingEvent.StartTime.Should().Be(new TimeOnly(18, 0));
        weddingEvent.VenueName.Should().BeNull();
        weddingEvent.VenueAddress.Should().BeNull();
        weddingEvent.Id.Should().Be(id);
        weddingEvent.WeddingId.Should().Be(WeddingId);
        weddingEvent.CreatedAtUtc.Should().Be(UtcNow);
    }

    [Fact]
    public void Update_that_fails_leaves_the_event_unchanged()
    {
        var weddingEvent = CreateCeremony();
        var tooLongAddress = new string('a', EventConstraints.VenueAddressMaxLength + 1);

        var act = () => weddingEvent.Update("Reception", null, null, "New venue", tooLongAddress);

        act.Should().Throw<ArgumentException>().WithParameterName("venueAddress");
        weddingEvent.Name.Should().Be("Ceremony");
        weddingEvent.Date.Should().Be(EventDate);
        weddingEvent.VenueName.Should().Be("Kumeu Valley Estate");
    }
}
