using FluentValidation.Results;

namespace WeddingPlanner.Application.Common;

public static class ValidationResultExtensions
{
    /// <summary>Groups FluentValidation failures by property into a validation <see cref="Error"/>.</summary>
    public static Error ToError(this ValidationResult validation) =>
        Error.Validation(validation.Errors
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray()));
}
