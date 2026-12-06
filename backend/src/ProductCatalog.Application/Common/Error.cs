namespace ProductCatalog.Application.Common;

// ADR-0005: the Api maps each type to one HTTP status; the code is the stable value the UI reads.
public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    RuleViolation,
}

public sealed record Error(ErrorType Type, string Code, string Message)
{
    public const string ValidationCode = "validation";

    public static Error Validation(string code, string message) => new(ErrorType.Validation, code, message);

    public static Error NotFound(string code, string message) => new(ErrorType.NotFound, code, message);

    public static Error Conflict(string code, string message) => new(ErrorType.Conflict, code, message);

    public static Error RuleViolation(string code, string message) => new(ErrorType.RuleViolation, code, message);

    public static Error InvalidInput(string message) => Validation(ValidationCode, message);
}
