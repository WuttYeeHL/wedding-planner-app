using AwesomeAssertions;
using WeddingPlanner.Application.Auth;

namespace WeddingPlanner.UnitTests.Application.Auth;

public class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _validator = new();

    private static RegisterRequest ValidRequest() => new("alice@example.com", "Str0ng!Pass", "Alice");

    [Fact]
    public void Valid_request_passes()
    {
        var result = _validator.Validate(ValidRequest());

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    public void Invalid_email_fails(string email)
    {
        var result = _validator.Validate(ValidRequest() with { Email = email });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(RegisterRequest.Email));
    }

    [Fact]
    public void Email_longer_than_the_maximum_fails()
    {
        var email = new string('a', UserConstraints.EmailMaxLength) + "@example.com";

        var result = _validator.Validate(ValidRequest() with { Email = email });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(RegisterRequest.Email));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Sh0rt!x")] // 7 characters
    public void Missing_or_short_password_fails(string password)
    {
        var result = _validator.Validate(ValidRequest() with { Password = password });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(RegisterRequest.Password));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_display_name_fails(string displayName)
    {
        var result = _validator.Validate(ValidRequest() with { DisplayName = displayName });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(RegisterRequest.DisplayName));
    }

    [Fact]
    public void Display_name_longer_than_the_maximum_fails()
    {
        var displayName = new string('a', UserConstraints.DisplayNameMaxLength + 1);

        var result = _validator.Validate(ValidRequest() with { DisplayName = displayName });

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(RegisterRequest.DisplayName));
    }
}
