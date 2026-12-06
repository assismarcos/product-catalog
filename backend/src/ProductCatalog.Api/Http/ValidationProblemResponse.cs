using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using ProductCatalog.Application.Common;

namespace ProductCatalog.Api.Http;

// The automatic [ApiController] 400 has no `code`; the UI reads one on every error (api.md, error catalog).
public static class ValidationProblemResponse
{
    public static IActionResult Create(ActionContext context)
    {
        var factory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problem = factory.CreateValidationProblemDetails(context.HttpContext, context.ModelState);
        problem.Extensions["code"] = Error.ValidationCode;

        // Request records bind through their constructors, so ModelState keys keep the C# names ("Name");
        // the UI matches errors to form fields by their JSON names ("name").
        var errors = problem.Errors.ToList();
        problem.Errors.Clear();
        foreach (var (field, messages) in errors)
        {
            problem.Errors[JsonNamingPolicy.CamelCase.ConvertName(field)] = messages;
        }

        return new BadRequestObjectResult(problem)
        {
            ContentTypes = { "application/problem+json" },
        };
    }
}
