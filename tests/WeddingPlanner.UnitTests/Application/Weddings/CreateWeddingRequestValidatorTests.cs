using AwesomeAssertions;
using WeddingPlanner.Application.Weddings;
using WeddingPlanner.Domain.Weddings;

namespace WeddingPlanner.UnitTests.Application.Weddings;

public class CreateWeddingRequestValidatorTests
{
    private readonly CreateWeddingRequestValidator _validator = new();

    private static CreateWeddingRequest ValidRequest() => new("Alex & Sam", new DateOnly(2027, 11, 20), 35_000m);

    [Fact]
    public void Valid_request_passes()
    {
        var result = _validator.Validate(ValidRequest());

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Request_without_a_date_and_with_a_zero_budget_passes()
    {
        var result = _validator.Validate(ValidRequest() with { WeddingDate = null, TotalBudget = 0m });

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_name_fails(string? name)
    {
        var result = _validator.Validate(ValidRequest() with { Name = name! });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(CreateWeddingRequest.Name));
    }

    [Fact]
    public void Name_longer_than_the_maximum_fails()
    {
        var name = new string('a', WeddingConstraints.NameMaxLength + 1);

        var result = _validator.Validate(ValidRequest() with { Name = name });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(CreateWeddingRequest.Name));
    }

    [Fact]
    public void Negative_budget_fails()
    {
        var result = _validator.Validate(ValidRequest() with { TotalBudget = -1m });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(CreateWeddingRequest.TotalBudget));
    }

    [Fact]
    public void Budget_with_more_than_two_decimal_places_fails()
    {
        var result = _validator.Validate(ValidRequest() with { TotalBudget = 100.005m });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(CreateWeddingRequest.TotalBudget));
    }

    [Fact]
    public void Budget_with_trailing_zeros_passes()
    {
        var result = _validator.Validate(ValidRequest() with { TotalBudget = 100.500m });

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Largest_budget_that_fits_the_column_passes()
    {
        // decimal(18,2): 16 digits before the decimal point, 2 after.
        var result = _validator.Validate(ValidRequest() with { TotalBudget = 9_999_999_999_999_999.99m });

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Budget_too_large_for_the_column_fails()
    {
        // 17 digits before the decimal point do not fit decimal(18,2).
        var result = _validator.Validate(ValidRequest() with { TotalBudget = 10_000_000_000_000_000m });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(CreateWeddingRequest.TotalBudget));
    }
}
