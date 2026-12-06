using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Api.Http;
using ProductCatalog.Application.Common;

namespace ProductCatalog.IntegrationTests.Api;

// Pure test: no database, no trait, so it runs with the unit filter (ADR-0008).
public class ResultMappingTests
{
    [Theory]
    [InlineData(ErrorType.Validation, 400)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    [InlineData(ErrorType.RuleViolation, 422)]
    public void ToProblem_MapsErrorTypesToStatusCodes(ErrorType type, int expectedStatus)
    {
        // Arrange
        var error = new Error(type, "category.some_code", "Something specific went wrong.");
        var httpContext = new DefaultHttpContext { TraceIdentifier = "trace-1" };

        // Act
        var result = error.ToProblem(httpContext);

        // Assert (ADR-0005: every failure carries a documented code)
        result.StatusCode.ShouldBe(expectedStatus);
        var problem = result.Value.ShouldBeOfType<ProblemDetails>();
        problem.Status.ShouldBe(expectedStatus);
        problem.Detail.ShouldBe("Something specific went wrong.");
        problem.Extensions["code"].ShouldBe("category.some_code");
        problem.Extensions["traceId"].ShouldBe("trace-1");
    }
}
