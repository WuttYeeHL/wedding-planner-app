using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using WeddingPlanner.Application.Common;

namespace WeddingPlanner.Api.Common;

/// <summary>Turns an Application <see cref="Error"/> into an RFC 9457 ProblemDetails response.</summary>
public static class ErrorResults
{
    public static ActionResult ToProblem(this ControllerBase controller, Error error)
    {
        if (error.Type == ErrorType.Validation)
        {
            var modelState = new ModelStateDictionary();
            foreach (var (field, messages) in error.ValidationErrors)
            {
                // camelCase keys ("displayName") so the frontend can match them to its JSON field names.
                var key = JsonNamingPolicy.CamelCase.ConvertName(field);
                foreach (var message in messages)
                {
                    modelState.AddModelError(key, message);
                }
            }

            return controller.ValidationProblem(modelState);
        }

        var statusCode = error.Type switch
        {
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            _ => throw new UnreachableException($"No HTTP status mapped for error type {error.Type}."),
        };

        var problem = controller.ProblemDetailsFactory.CreateProblemDetails(
            controller.HttpContext, statusCode, detail: error.Description);
        problem.Extensions["code"] = error.Code; // Stable code the frontend can switch on.

        return new ObjectResult(problem) { StatusCode = statusCode };
    }
}
