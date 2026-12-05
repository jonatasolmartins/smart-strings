using Shouldly;
using System.Globalization;

namespace SmartStrings.Tests;

public class StrictFillTests
{
    private class Model
    {
        public string? Name { get; set; }
        public decimal? Price { get; set; }
        public DateTime? Date { get; set; }
    }

    private static IReadOnlyList<string> MissingKeys<T>(string template, T values) =>
        Should.Throw<MissingPlaceholderValuesException>(() => template.FillStrict(values)).MissingKeys;

    // Values present

    [Fact]
    public void FillStrict_WithAllValues_FillsTemplate()
    {
        var result = "Hi {name??Guest}".FillStrict(new Model { Name = "Ana" });

        result.ShouldBe("Hi Ana");
    }

    [Fact]
    public void FillStrict_WithFormatAndCulture_AppliesBoth()
    {
        var result = "{price:C2}".FillStrict(new Model { Price = 29.99m }, new CultureInfo("en-US"));

        result.ShouldBe("$29.99");
    }

    [Fact]
    public void FillStrict_WithDictionary_FillsTemplate()
    {
        var values = new Dictionary<string, object?> { ["name"] = "Ana" };

        "Hi {name}".FillStrict(values).ShouldBe("Hi Ana");
    }

    [Fact]
    public void FillStrict_WithTemplateWithoutPlaceholders_ReturnsTemplate()
    {
        "Hello".FillStrict(new { }).ShouldBe("Hello");
    }

    [Fact]
    public void FillStrict_WithEmptyStringProperty_TreatsItAsValue()
    {
        "[{name??Guest}]".FillStrict(new Model { Name = "" }).ShouldBe("[]");
    }

    // Unknown placeholder: probably a typo, so a fallback does not save it

    [Fact]
    public void FillStrict_WithUnknownPlaceholder_Throws()
    {
        MissingKeys("Hi {nmae}", new Model { Name = "Ana" }).ShouldBe(new[] { "nmae" });
    }

    [Fact]
    public void FillStrict_WithUnknownPlaceholderAndFallback_Throws()
    {
        MissingKeys("Hi {nmae??Guest}", new Model { Name = "Ana" }).ShouldBe(new[] { "nmae" });
    }

    [Fact]
    public void FillStrict_WithKeyMissingFromDictionary_Throws()
    {
        MissingKeys("Hi {name??Guest}", new Dictionary<string, string?>()).ShouldBe(new[] { "name" });
    }

    [Fact]
    public void FillStrict_WithNullModel_ThrowsForEveryPlaceholder()
    {
        MissingKeys("{a} {b:x}", (Model?)null).ShouldBe(new[] { "a", "b" });
    }

    [Fact]
    public void FillStrict_ReportsEveryMissingKeyOnceInOrder()
    {
        MissingKeys("{b} {a} {b}", new { }).ShouldBe(new[] { "b", "a" });
    }

    // Known placeholder with a null value

    [Fact]
    public void FillStrict_WithNullValueAndFallback_UsesFallback()
    {
        "Hi {name??Guest}".FillStrict(new Model()).ShouldBe("Hi Guest");
    }

    [Fact]
    public void FillStrict_WithNullValueAndNoFallback_Throws()
    {
        MissingKeys("Hi {name}", new Model()).ShouldBe(new[] { "name" });
    }

    [Theory]
    [InlineData("{price:C2}", "price")]
    [InlineData("{date:yyyy-MM-dd}", "date")]
    public void FillStrict_WithNullFormattableProperty_TreatsTextAsFormatAndThrows(string template, string key)
    {
        MissingKeys(template, new Model()).ShouldBe(new[] { key });
    }

    [Fact]
    public void FillStrict_WithEmptyStringInDictionaryAndNoFallback_Throws()
    {
        var values = new Dictionary<string, string?> { ["name"] = "" };

        MissingKeys("Hi {name}", values).ShouldBe(new[] { "name" });
    }

    [Fact]
    public void FillStrict_WithNullTemplate_ThrowsArgumentNullException()
    {
        string template = null!;

        Should.Throw<ArgumentNullException>(() => template.FillStrict(new { }));
    }

    [Fact]
    public void FillStrict_WithSingleValue_ThrowsArgumentException()
    {
        Should.Throw<ArgumentException>(() => "{n}".FillStrict(5));
    }

    // TryFill

    [Fact]
    public void TryFill_WithCulture_AppliesIt()
    {
        var success = "{price:C2}".TryFill(
            new { price = 29.99m }, new CultureInfo("pt-BR"), out var result, out var missing);

        success.ShouldBeTrue();
        result.ShouldBe(29.99m.ToString("C2", new CultureInfo("pt-BR")));
        missing.ShouldBeEmpty();
    }

    [Fact]
    public void TryFill_WithCultureAndMissingValue_ReturnsFalse()
    {
        var success = "{name}".TryFill(new { }, new CultureInfo("pt-BR"), out var result, out var missing);

        success.ShouldBeFalse();
        result.ShouldBeNull();
        missing.ShouldBe(new[] { "name" });
    }

    // TemplateString parity

    [Fact]
    public void TemplateString_OffersStrictFilling()
    {
        var culture = new CultureInfo("en-US");
        var values = new { price = 29.99m };

        TemplateString.FillStrict("{price:C2}", values, culture).ShouldBe("$29.99");

        TemplateString.TryFill("{price:C2}", values, culture, out var result, out _).ShouldBeTrue();
        result.ShouldBe("$29.99");

        TemplateString.TryFill("{other}", values, out result, out var missing).ShouldBeFalse();
        missing.ShouldBe(new[] { "other" });
    }

    [Fact]
    public void TryFill_WithAllValues_ReturnsTrueAndResult()
    {
        var success = "Hi {name}".TryFill(new Model { Name = "Ana" }, out var result, out var missing);

        success.ShouldBeTrue();
        result.ShouldBe("Hi Ana");
        missing.ShouldBeEmpty();
    }

    [Fact]
    public void TryFill_WithMissingValues_ReturnsFalseAndMissingKeys()
    {
        var success = "{name} {nmae}".TryFill(new Model(), out var result, out var missing);

        success.ShouldBeFalse();
        result.ShouldBeNull();
        missing.ShouldBe(new[] { "name", "nmae" });
    }
}
