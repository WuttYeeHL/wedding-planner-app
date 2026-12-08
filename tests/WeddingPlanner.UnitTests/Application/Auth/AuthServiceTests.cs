using AwesomeAssertions;
using WeddingPlanner.Application.Auth;
using WeddingPlanner.Application.Common;

namespace WeddingPlanner.UnitTests.Application.Auth;

public class AuthServiceTests
{
    private readonly FakeIdentityService _identityService = new();
    private readonly FakeTokenService _tokenService = new();
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _authService = new AuthService(
            new RegisterRequestValidator(), new LoginRequestValidator(), _identityService, _tokenService);
    }

    [Fact]
    public async Task Register_with_invalid_request_returns_validation_error_without_creating_a_user()
    {
        var request = new RegisterRequest("not-an-email", "Str0ng!Pass", "Alice");

        var result = await _authService.RegisterAsync(request, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.ValidationErrors.Should().ContainKey(nameof(RegisterRequest.Email));
        _identityService.CreateCalls.Should().BeEmpty();
    }

    [Fact]
    public async Task Register_with_valid_request_creates_the_user_with_trimmed_email_and_display_name()
    {
        var request = new RegisterRequest("  alice@example.com ", "Str0ng!Pass", " Alice  ");

        var result = await _authService.RegisterAsync(request, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        _identityService.CreateCalls.Should().ContainSingle()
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

    [Fact]
    public async Task Login_with_invalid_request_returns_validation_error_without_checking_credentials()
    {
        var result = await _authService.LoginAsync(new LoginRequest("", ""), TestContext.Current.CancellationToken);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        _identityService.CheckCalls.Should().BeEmpty();
    }

    [Fact]
    public async Task Login_with_valid_credentials_returns_a_token_for_that_user()
    {
        var result = await _authService.LoginAsync(
            new LoginRequest(" alice@example.com ", "Str0ng!Pass"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(FakeTokenService.Token);
        _identityService.CheckCalls.Should().ContainSingle().Which.Should().Be(("alice@example.com", "Str0ng!Pass"));
        _tokenService.IssuedFor.Should().ContainSingle().Which.Email.Should().Be("alice@example.com");
    }

    [Fact]
    public async Task Login_with_rejected_credentials_returns_the_error_without_issuing_a_token()
    {
        _identityService.NextError = AuthErrors.InvalidCredentials;

        var result = await _authService.LoginAsync(
            new LoginRequest("alice@example.com", "wrong"),
            TestContext.Current.CancellationToken);

        result.Error.Should().Be(AuthErrors.InvalidCredentials);
        _tokenService.IssuedFor.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_current_user_returns_the_stored_user()
    {
        var stored = new UserResponse(Guid.NewGuid(), "alice@example.com", "Alice");
        _identityService.StoredUsers.Add(stored);

        var result = await _authService.GetCurrentUserAsync(stored.Id, TestContext.Current.CancellationToken);

        result.Value.Should().Be(stored);
    }

    [Fact]
    public async Task Get_current_user_for_a_deleted_account_returns_user_not_found()
    {
        var result = await _authService.GetCurrentUserAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

        result.Error.Should().Be(AuthErrors.UserNotFound);
    }

    /// <summary>Records calls and returns a success, or <see cref="NextError"/> when set.</summary>
    private sealed class FakeIdentityService : IIdentityService
    {
        public List<(string Email, string Password, string DisplayName)> CreateCalls { get; } = [];

        public List<(string Email, string Password)> CheckCalls { get; } = [];

        public Error? NextError { get; set; }

        public List<UserResponse> StoredUsers { get; } = [];

        public Task<UserResponse?> FindUserAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(StoredUsers.SingleOrDefault(u => u.Id == userId));

        public Task<Result<UserResponse>> CreateUserAsync(
            string email, string password, string displayName, CancellationToken cancellationToken)
        {
            CreateCalls.Add((email, password, displayName));
            return Task.FromResult(Respond(email, displayName));
        }

        public Task<Result<UserResponse>> CheckCredentialsAsync(
            string email, string password, CancellationToken cancellationToken)
        {
            CheckCalls.Add((email, password));
            return Task.FromResult(Respond(email, "Alice"));
        }

        private Result<UserResponse> Respond(string email, string displayName) =>
            NextError is null
                ? Result<UserResponse>.Success(new UserResponse(Guid.NewGuid(), email, displayName))
                : Result<UserResponse>.Failure(NextError);
    }

    private sealed class FakeTokenService : ITokenService
    {
        public static readonly TokenResponse Token = new("fake-token", DateTimeOffset.UnixEpoch);

        public List<UserResponse> IssuedFor { get; } = [];

        public TokenResponse CreateAccessToken(UserResponse user)
        {
            IssuedFor.Add(user);
            return Token;
        }
    }
}
