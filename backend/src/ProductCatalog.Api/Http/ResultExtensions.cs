using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Application.Common;

namespace ProductCatalog.Api.Http;

// ADR-0005 / ADR-0006: controllers stay one line; every failure becomes a ProblemDetails with a code.
public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result) =>
        result.IsSuccess ? controller.Ok(result.Value) : result.Error.ToProblem(controller.HttpContext);

    public static IActionResult ToActionResult(this ControllerBase controller, Result result) =>
        result.IsSuccess ? controller.NoContent() : result.Error.ToProblem(controller.HttpContext);

    public static IActionResult ToCreatedResult<T>(
        this ControllerBase controller,
        Result<T> result,
        string actionName,
        Func<T, object> routeValues) =>
        result.IsSuccess
            ? controller.CreatedAtAction(actionName, routeValues(result.Value), result.Value)
            : result.Error.ToProblem(controller.HttpContext);

    public static ObjectResult ToProblem(this Error error, HttpContext httpContext)
    {
        var status = StatusCodeFor(error.Type);
        var problem = new ProblemDetails
        {
            Type = $"https://httpstatuses.io/{status}",
            Title = TitleFor(error.Type),
            Status = status,
            Detail = error.Message,
            Instance = httpContext.Request.Path,
        };
        problem.Extensions["code"] = error.Code;
        problem.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        return new ObjectResult(problem)
        {
            StatusCode = status,
            ContentTypes = { "application/problem+json" },
        };
    }

    private static int StatusCodeFor(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.RuleViolation => StatusCodes.Status422UnprocessableEntity,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown error type."),
    };

    private static string TitleFor(ErrorType type) => type switch
    {
        ErrorType.Validation => "The request is not valid",
        ErrorType.NotFound => "Not found",
        ErrorType.Conflict => "Conflict with the current data",
        ErrorType.RuleViolation => "Business rule violated",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown error type."),
    };
}
