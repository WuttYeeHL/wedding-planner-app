using AwesomeAssertions;
using WeddingPlanner.Application.Auth;
using WeddingPlanner.Application.Common;

namespace WeddingPlanner.UnitTests.Application.Auth;

public class AuthServiceTests
{
    private readonly FakeIdentityService _identityService = new();
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _authService = new AuthService(new RegisterRequestValidator(), _identityService);
    }

    [Fact]
    public async Task Register_with_invalid_request_returns_validation_error_without_creating_a_user()
    {
        var request = new RegisterRequest("not-an-email", "Str0ng!Pass", "Alice");

        var result = await _authService.RegisterAsync(request, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.ValidationErrors.Should().ContainKey(nameof(RegisterRequest.Email));
        _identityService.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task Register_with_valid_request_creates_the_user_with_trimmed_email_and_display_name()
    {
        var request = new RegisterRequest("  alice@example.com ", "Str0ng!Pass", " Alice  ");

        var result = await _authService.RegisterAsync(request, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        _identityService.Calls.Should().ContainSingle()
            .Which.Should().Be(("alice@example.com", "Str0ng!Pass", "Alice"));
    }

    [Fact]
    public async Task Register_returns_the_identity_service_error()
    {
        _identityService.NextError = AuthErrors.EmailAlreadyInUse;

        var result = await _authService.RegisterAsync(
            new RegisterRequest("alice@example.com", "Str0ng!Pass", "Alice"),
            TestContext.Current.CancellationToken);

        result.Error.Should().Be(AuthErrors.EmailAlreadyInUse);
    }

    /// <summary>Records calls and returns a success, or <see cref="NextError"/> when set.</summary>
    private sealed class FakeIdentityService : IIdentityService
    {
        public List<(string Email, string Password, string DisplayName)> Calls { get; } = [];

        public Error? NextError { get; set; }

        public Task<Result<UserResponse>> CreateUserAsync(
            string email, string password, string displayName, CancellationToken cancellationToken)
        {
            Calls.Add((email, password, displayName));

            var result = NextError is null
                ? Result<UserResponse>.Success(new UserResponse(Guid.NewGuid(), email, displayName))
                : Result<UserResponse>.Failure(NextError);

            return Task.FromResult(result);
        }
    }
}
