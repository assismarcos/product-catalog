using ProductCatalog.Application.Common;

namespace ProductCatalog.UnitTests.Application.Common;

// ADR-0005: expected failures travel as Result values with a typed Error.
public class ResultTests
{
    private static Error SomeError => Error.Conflict("category.name_taken", "A category named 'Business' already exists.");

    [Fact]
    public void Success_ExposesValueAndNoError()
    {
        // Act
        var result = Result<int>.Success(42);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.IsFailure.ShouldBeFalse();
        result.Value.ShouldBe(42);
        result.Error.ShouldBeNull();
    }

    [Fact]
    public void Failure_ExposesErrorAndIsNotSuccess()
    {
        // Act
        var result = Result<int>.Failure(SomeError);

        // Assert
        result.IsSuccess.ShouldBeFalse();
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(SomeError);
    }

    [Fact]
    public void Value_WhenFailed_ThrowsInvalidOperationException()
    {
        // Arrange
        var result = Result<int>.Failure(SomeError);

        // Act and assert
        Should.Throw<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void ImplicitConversion_FromError_ReturnsFailure()
    {
        // Act
        Result<int> result = SomeError;

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(SomeError);
    }

    [Fact]
    public void ImplicitConversion_FromValue_ReturnsSuccess()
    {
        // Act
        Result<string> result = "saved";

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe("saved");
    }
}
