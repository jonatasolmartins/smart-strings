using Shouldly;
using System.Globalization;

namespace SmartStrings.Tests;

/// <summary>
/// 3.0 encoders: only placeholder values are encoded, after formatting and before alignment.
/// </summary>
public class V3EncoderTests
{
    private static readonly CultureInfo Brazil = new("pt-BR");
    private static readonly TemplateEncoder Brackets = new(value => "<" + value + ">");

    // Built-in and custom encoders

    [Fact]
    public void Url_EncodesValuesAsComponents()
    {
        var result = "https://api.com/search?q={query}".Fill(new { query = "books & games" }, Encoders.Url);

        result.ShouldBe("https://api.com/search?q=books%20%26%20games");
    }

    [Fact]
    public void Html_EncodesValuesButNotTheTemplate()
    {
        var result = "<p>Hi {name}</p>".Fill(new { name = "<b>" }, Encoders.Html);

        result.ShouldBe("<p>Hi &lt;b&gt;</p>");
    }

    [Fact]
    public void CustomEncoder_IsApplied()
    {
        "{name}".Fill(new { name = "Ana" }, Brackets).ShouldBe("<Ana>");
    }

    [Fact]
    public void CustomEncoder_WithNullFunction_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => new TemplateEncoder(null!));
    }

    [Fact]
    public void Fill_WithNullEncoder_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => "{name}".Fill(new { name = "Ana" }, (TemplateEncoder)null!));
    }

    // What is encoded

    [Fact]
    public void Fallback_IsNotEncoded()
    {
        "{name??a&b}".Fill(new { }, Encoders.Url).ShouldBe("a&b");
    }

    [Fact]
    public void Encoder_IsAppliedAfterFormat()
    {
        var result = "{total:N2}".Fill(new { total = 29.9m }, Brazil, Encoders.Url);

        result.ShouldBe("29%2C90");
    }

    [Fact]
    public void Alignment_IsAppliedAfterEncoding()
    {
        "[{name,6}]".Fill(new { name = "a" }, Brackets).ShouldBe("[   <a>]");
    }

    [Fact]
    public void Encoder_AppliesToSingleValueDictionaryAndPaths()
    {
        "{v}".Fill("a b", Encoders.Url).ShouldBe("a%20b");
        "{v}".Fill(new Dictionary<string, string?> { ["v"] = "a b" }, Encoders.Url).ShouldBe("a%20b");
        "{user.name}".Fill(new { user = new { name = "a b" } }, Encoders.Url).ShouldBe("a%20b");
    }

    // Strict filling, SmartTemplate and TemplateString

    [Fact]
    public void FillStrict_EncodesAndReportsMissing()
    {
        "{v}".FillStrict(new { v = "a b" }, Encoders.Url).ShouldBe("a%20b");
        "{n:N2}".FillStrict(new { n = 1.5m }, Brazil, Encoders.Url).ShouldBe("1%2C50");
        Should.Throw<MissingPlaceholderValuesException>(() => "{v}".FillStrict(new { }, Encoders.Url));
    }

    [Fact]
    public void TryFill_Encodes()
    {
        "{v}".TryFill(new { v = "a b" }, Encoders.Url, out var result, out _).ShouldBeTrue();
        result.ShouldBe("a%20b");

        "{n:N2}".TryFill(new { n = 1.5m }, Brazil, Encoders.Url, out result, out _).ShouldBeTrue();
        result.ShouldBe("1%2C50");
    }

    [Fact]
    public void SmartTemplate_Encodes()
    {
        var template = SmartTemplate.Parse("{v}");
        var values = new { v = "a b" };

        template.Fill(values, Encoders.Url).ShouldBe("a%20b");
        template.FillStrict(values, Brazil, Encoders.Url).ShouldBe("a%20b");
        template.TryFill(values, Encoders.Url, out var result, out _).ShouldBeTrue();
        result.ShouldBe("a%20b");
    }

    [Fact]
    public void TemplateString_Encodes()
    {
        var values = new { v = "a b" };

        TemplateString.Fill("{v}", values, Encoders.Url).ShouldBe("a%20b");
        TemplateString.FillStrict("{v}", values, Encoders.Url).ShouldBe("a%20b");
        TemplateString.TryFill("{v}", values, Encoders.Url, out var result, out _).ShouldBeTrue();
        result.ShouldBe("a%20b");
    }

    // Formatter

    [Fact]
    public void Formatter_UsesItsCultureAndTheEncoder()
    {
        ISmartFormatter formatter = new SmartFormatter(Brazil);
        var values = new { total = 29.9m };

        formatter.Fill("{total:N2}", values, Encoders.Url).ShouldBe("29%2C90");
        formatter.FillStrict("{total:N2}", values, Encoders.Url).ShouldBe("29%2C90");
        formatter.TryFill("{total:N2}", values, Encoders.Url, out var result, out _).ShouldBeTrue();
        result.ShouldBe("29%2C90");
    }
}
