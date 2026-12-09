namespace WeddingPlanner.Application.Common;

/// <summary>The kind of failure. The Api maps each kind to an HTTP status code.</summary>
public enum ErrorType
{
    Validation,
    Conflict,
    Unauthorized,
    NotFound,
}

/// <summary>An expected failure, with a stable <see cref="Code"/> the frontend can rely on.</summary>
public sealed record Error(string Code, string Description, ErrorType Type)
{
    /// <summary>Messages per field (e.g. "Email"), only for <see cref="ErrorType.Validation"/>.</summary>
    public IReadOnlyDictionary<string, string[]> ValidationErrors { get; init; } = new Dictionary<string, string[]>();

    public static Error Validation(IReadOnlyDictionary<string, string[]> errors) =>
        new("Validation", "One or more validation errors occurred.", ErrorType.Validation) { ValidationErrors = errors };

    public static Error Conflict(string code, string description) => new(code, description, ErrorType.Conflict);

    public static Error Unauthorized(string code, string description) => new(code, description, ErrorType.Unauthorized);

    public static Error NotFound(string code, string description) => new(code, description, ErrorType.NotFound);
}
