namespace ProductCatalog.Domain;

internal static class Guard
{
    public static string RequiredText(string? value, int maxLength, string field)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException($"{field} is required.");
        }

        return MaxLength(trimmed, maxLength, field);
    }

    public static string? OptionalText(string? value, int maxLength, string field)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : MaxLength(trimmed, maxLength, field);
    }

    private static string MaxLength(string value, int maxLength, string field) =>
        value.Length <= maxLength
            ? value
            : throw new DomainException($"{field} must be at most {maxLength} characters.");
}
