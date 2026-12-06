using System.Globalization;
using System.Text.RegularExpressions;

namespace ProductCatalog.Infrastructure.Persistence.Seed;

// The sample JSON stores prices as text such as "$15 - $100" (DD-04 §3).
public static partial class PriceRangeParser
{
    public static (decimal Min, decimal Max) Parse(string text)
    {
        var match = PriceRange().Match(text);
        if (!match.Success)
        {
            throw new FormatException($"'{text}' is not a price range such as '$15 - $100'.");
        }

        return (ParseAmount(match.Groups["min"].Value), ParseAmount(match.Groups["max"].Value));
    }

    private static decimal ParseAmount(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^\s*\$(?<min>\d+(\.\d+)?)\s*-\s*\$(?<max>\d+(\.\d+)?)\s*$")]
    private static partial Regex PriceRange();
}
