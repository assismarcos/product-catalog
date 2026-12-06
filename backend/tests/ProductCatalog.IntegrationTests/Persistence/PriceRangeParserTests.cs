using ProductCatalog.Infrastructure.Persistence.Seed;

namespace ProductCatalog.IntegrationTests.Persistence;

// Pure test: no database, no trait, so it runs with the unit filter (ADR-0008).
public class PriceRangeParserTests
{
    [Theory]
    [InlineData("$15 - $100", 15, 100)]
    [InlineData("$100 - $1000", 100, 1000)]
    [InlineData(" $19.99-$20.50 ", 19.99, 20.50)]
    public void Parse_ReadsMinAndMaxFromPriceRange(string text, double min, double max)
    {
        // Act
        var (priceMin, priceMax) = PriceRangeParser.Parse(text);

        // Assert
        priceMin.ShouldBe((decimal)min); // AC-13
        priceMax.ShouldBe((decimal)max);
    }

    [Theory]
    [InlineData("")]
    [InlineData("15 - 100")]
    [InlineData("$15")]
    [InlineData("$abc - $10")]
    [InlineData("from $15 to $100")]
    public void Parse_WithUnexpectedText_ThrowsFormatException(string text)
    {
        // Act and assert
        Should.Throw<FormatException>(() => PriceRangeParser.Parse(text));
    }
}
