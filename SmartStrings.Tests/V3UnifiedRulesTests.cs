using Shouldly;
using System.Globalization;

namespace SmartStrings.Tests;

/// <summary>
/// 3.0 rules: loose values fill by index, and objects and dictionaries behave the same.
/// </summary>
public class V3UnifiedRulesTests
{
    // Several strings: numeric placeholders, by index

    [Theory]
    [InlineData("{0} {1} {0}", "x y x")]
    [InlineData("{1}, {0}", "y, x")]
    [InlineData("[{0,3}][{1,-3}]", "[  x][y  ]")]
    public void Fill_WithSeveralStrings_UsesTheNumberAsIndex(string template, string expected)
    {
        template.Fill("x", "y").ShouldBe(expected);
    }

    [Fact]
    public void Fill_WithNullStringAndFallback_UsesFallback()
    {
        "{0} {1??-}".Fill("x", (string)null!).ShouldBe("x -");
    }

    [Theory]
    [InlineData("{name} {plan}")]   // names instead of indexes
    [InlineData("{0} {plan}")]      // mixed
    [InlineData("{0}")]             // one value left over
    [InlineData("{0} {1} {2}")]     // one value missing
    [InlineData("{0} {2}")]         // the second value would never be used
    [InlineData("text")]            // no placeholders
    [InlineData("")]
    public void Fill_WithSeveralStringsThatDoNotMatch_ThrowsArgumentException(string template)
    {
        Should.Throw<ArgumentException>(() => template.Fill("x", "y"));
    }

    // A single value: one placeholder name

    [Theory]
    [InlineData("Hi {name}", "Hi Ana")]
    [InlineData("{name}, welcome, {Name}", "Ana, welcome, Ana")]
    [InlineData("{0}, welcome", "Ana, welcome")]
    public void Fill_WithOneString_FillsEveryOccurrenceOfTheName(string template, string expected)
    {
        template.Fill("Ana").ShouldBe(expected);
    }

    [Theory]
    [InlineData("{name} {plan}")]
    [InlineData("{1}")]
    [InlineData("text")]
    [InlineData("")]
    public void Fill_WithOneStringThatDoesNotMatch_ThrowsArgumentException(string template)
    {
        Should.Throw<ArgumentException>(() => template.Fill("Ana"));
    }

    [Fact]
    public void Fill_WithOneFormattableValue_AppliesTheFormat()
    {
        "{total:N2} ({total:N0})".Fill(5.5m, CultureInfo.InvariantCulture).ShouldBe("5.50 (6)");
    }

    [Fact]
    public void Fill_WithOneNonStringValueAndTwoNames_ThrowsArgumentException()
    {
        Should.Throw<ArgumentException>(() => "{a} {b}".Fill(5));
    }

    // Names ignore case in objects and dictionaries

    [Fact]
    public void Fill_WithDictionary_IgnoresCase()
    {
        "{name}".Fill(new Dictionary<string, string?> { ["Name"] = "Ana" }).ShouldBe("Ana");
        "{NAME}".Fill(new Dictionary<string, object?> { ["Name"] = "Ana" }).ShouldBe("Ana");
    }

    [Fact]
    public void Fill_WithNestedDictionary_IgnoresCase()
    {
        var model = new { tags = new Dictionary<string, object?> { ["Plan"] = "Gold" } };

        "{Tags.plan}".Fill(model).ShouldBe("Gold");
    }

    [Fact]
    public void Fill_WithKeysDifferingOnlyInCase_PrefersTheExactKey()
    {
        var values = new Dictionary<string, string?> { ["name"] = "lower", ["Name"] = "upper" };

        "{name} {Name}".Fill(values).ShouldBe("lower upper");
    }

    [Fact]
    public void Fill_WithAmbiguousKey_ThrowsArgumentException()
    {
        var values = new Dictionary<string, string?> { ["name"] = "lower", ["Name"] = "upper" };

        Should.Throw<ArgumentException>(() => "{NAME}".Fill(values));
    }

    [Fact]
    public void FillStrict_WithDictionary_IgnoresCase()
    {
        "{name}".FillStrict(new Dictionary<string, string?> { ["Name"] = "Ana" }).ShouldBe("Ana");
    }

    // An empty string is a value everywhere

    [Fact]
    public void Fill_WithEmptyString_IsAValueInEverySource()
    {
        const string template = "[{name??Guest}]";

        template.Fill(new { name = "" }).ShouldBe("[]");
        template.Fill(new Dictionary<string, string?> { ["name"] = "" }).ShouldBe("[]");
        template.Fill(new Dictionary<string, object?> { ["name"] = "" }).ShouldBe("[]");
        template.Fill(new { name = "x" }, map => map["name"] = "").ShouldBe("[]");
    }

    [Fact]
    public void FillStrict_WithEmptyStringInDictionary_IsAValue()
    {
        "[{name}]".FillStrict(new Dictionary<string, string?> { ["name"] = "" }).ShouldBe("[]");
    }

    // A null template is always an error

    [Fact]
    public void EveryFill_WithNullTemplate_ThrowsArgumentNullException()
    {
        string template = null!;

        var calls = new Action[]
        {
            () => template.Fill("x"),
            () => template.Fill("x", "y"),
            () => template.Fill(new Dictionary<string, string?>()),
            () => template.Fill(new { }),
            () => template.Fill(new { }, CultureInfo.InvariantCulture),
            () => template.Fill(new { }, map => { }),
            () => TemplateString.Fill(template, "x")
        };

        foreach (var call in calls)
        {
            Should.Throw<ArgumentNullException>(call);
        }
    }
}
