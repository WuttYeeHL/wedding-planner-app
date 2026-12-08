using AwesomeAssertions;
using WeddingPlanner.Application.Auth;

namespace WeddingPlanner.UnitTests.Application.Auth;

public class LoginRequestValidatorTests
{
    private readonly LoginRequestValidator _validator = new();

    [Fact]
    public void Valid_request_passes()
    {
        var result = _validator.Validate(new LoginRequest("alice@example.com", "anything"));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_email_fails(string email)
    {
        var result = _validator.Validate(new LoginRequest(email, "anything"));

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(LoginRequest.Email));
    }

    [Fact]
    public void Missing_password_fails()
    {
        var result = _validator.Validate(new LoginRequest("alice@example.com", ""));

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(LoginRequest.Password));
    }
}
