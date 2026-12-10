using AwesomeAssertions;
using WeddingPlanner.Application.Events;
using WeddingPlanner.Domain.Events;

namespace WeddingPlanner.UnitTests.Application.Events;

/// <summary>
/// The rules live in <see cref="EventDetailsValidator{T}"/>; they are tested through the create validator,
/// plus a check that the update validator applies the same rules.
/// </summary>
public class EventRequestValidatorTests
{
    private readonly CreateEventRequestValidator _validator = new();

    private static CreateEventRequest ValidRequest() =>
        new("Ceremony", new DateOnly(2027, 11, 20), new TimeOnly(15, 30), "Kumeu Valley Estate", "1 Vineyard Road, Kumeu");

    [Fact]
    public void Valid_request_passes()
    {
        var result = _validator.Validate(ValidRequest());

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Request_with_only_a_name_passes()
    {
        var result = _validator.Validate(new CreateEventRequest("Tea ceremony", null, null, null, null));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Blank_venue_text_passes()
    {
        var result = _validator.Validate(ValidRequest() with { VenueName = "   ", VenueAddress = "" });

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_name_fails(string? name)
    {
        var result = _validator.Validate(ValidRequest() with { Name = name! });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(CreateEventRequest.Name));
    }

    [Fact]
    public void Text_of_exactly_the_maximum_lengths_passes()
    {
        var request = ValidRequest() with
        {
            Name = new string('a', EventConstraints.NameMaxLength),
            VenueName = new string('b', EventConstraints.VenueNameMaxLength),
            VenueAddress = new string('c', EventConstraints.VenueAddressMaxLength),
        };

        var result = _validator.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Name_longer_than_the_maximum_fails()
    {
        var result = _validator.Validate(ValidRequest() with { Name = new string('a', EventConstraints.NameMaxLength + 1) });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(CreateEventRequest.Name));
    }

    [Fact]
    public void Venue_name_longer_than_the_maximum_fails()
    {
        var result = _validator.Validate(
            ValidRequest() with { VenueName = new string('a', EventConstraints.VenueNameMaxLength + 1) });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(CreateEventRequest.VenueName));
    }

    [Fact]
    public void Venue_address_longer_than_the_maximum_fails()
    {
        var result = _validator.Validate(
            ValidRequest() with { VenueAddress = new string('a', EventConstraints.VenueAddressMaxLength + 1) });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(CreateEventRequest.VenueAddress));
    }

    [Fact]
    public void Update_validator_applies_the_same_rules()
    {
        var validator = new UpdateEventRequestValidator();
        var request = new UpdateEventRequest("", null, null, null, new string('a', EventConstraints.VenueAddressMaxLength + 1));

        var result = validator.Validate(request);

        result.Errors.Select(e => e.PropertyName).Should().BeEquivalentTo(
            nameof(UpdateEventRequest.Name), nameof(UpdateEventRequest.VenueAddress));
    }
}
