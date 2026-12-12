using Shouldly;
using System.Globalization;

namespace SmartStrings.Tests;

/// <summary>
/// 3.0 template syntax: "??" for fallback and ":" for format. Braces form a placeholder only when a name
/// is attached to the opening brace; "{{name}}" writes "{name}"; other braces are ordinary text.
/// </summary>
public class V3SyntaxTests
{
    private class Model
    {
        public string? Name { get; set; }
        public int? Count { get; set; }
        public DateTime? Date { get; set; }
        public object? Any { get; set; }
    }

    // Fallback

    [Theory]
    [InlineData("Hi {name??Guest}", "Hi Guest")]
    [InlineData("Hi {name??}", "Hi ")]
    [InlineData("{name??a:b}", "a:b")]
    [InlineData("{count:N0??not available}", "not available")]
    public void Fill_WithNullValue_UsesFallback(string template, string expected)
    {
        template.Fill(new Model()).ShouldBe(expected);
    }

    [Fact]
    public void Fill_WithValue_IgnoresFallback()
    {
        "Hi {name??Guest}".Fill(new Model { Name = "Ana" }).ShouldBe("Hi Ana");
    }

    [Fact]
    public void Fill_WithMissingKeyInDictionary_UsesFallback()
    {
        "Hi {name??Guest}".Fill(new Dictionary<string, string?>()).ShouldBe("Hi Guest");
    }

    [Fact]
    public void Fill_WithMap_UsesFallback()
    {
        "Hi {name??Guest}".Fill(new Model(), map => { }).ShouldBe("Hi Guest");
    }

    // ':' is always a format

    [Fact]
    public void Fill_WithFormatAndNullValue_DoesNotPrintTheFormat()
    {
        "[{count:N0}]".Fill(new Model()).ShouldBe("[]");
    }

    [Fact]
    public void Fill_WithColonsInFormatAndFallback_SplitsAtTheDoubleQuestionMark()
    {
        var model = new Model { Date = new DateTime(2025, 12, 17, 14, 30, 0) };

        "{date:HH:mm??--}".Fill(model, CultureInfo.InvariantCulture).ShouldBe("14:30");
        "{date:HH:mm??--}".Fill(new Model(), CultureInfo.InvariantCulture).ShouldBe("--");
    }

    [Fact]
    public void Fill_WithFormatOnNonFormattableValue_ThrowsFormatException()
    {
        var exception = Should.Throw<FormatException>(() => "{name:Guest}".Fill(new Model { Name = "Ana" }));

        exception.Message.ShouldContain("??");
    }

    [Fact]
    public void Fill_WithInvalidFormat_ThrowsFormatException()
    {
        Should.Throw<FormatException>(() => "{count:Q9Q}".Fill(new { count = Guid.Empty }));
    }

    // Escaped placeholder

    [Theory]
    [InlineData("{{name}}", "{name}")]
    [InlineData("{{count:N0??-}}", "{count:N0??-}")]
    [InlineData("Use {{name}}: {name}", "Use {name}: Ana")]
    public void Fill_WithEscapedPlaceholder_WritesItAsText(string template, string expected)
    {
        template.Fill(new Model { Name = "Ana" }).ShouldBe(expected);
    }

    // "{{...}}" writes its content as text, even when it is not a valid placeholder

    [Theory]
    [InlineData("{{user-id}}", "{user-id}")]
    [InlineData("{{user.name | upper}}", "{user.name | upper}")]
    [InlineData("{{name }}", "{name }")]
    [InlineData("/users/{{user-id}}/{name}", "/users/{user-id}/Ana")]
    public void Fill_WithEscapedText_DoesNotValidateIt(string template, string expected)
    {
        template.Fill(new Model { Name = "Ana" }).ShouldBe(expected);
    }

    [Fact]
    public void FillStrict_WithEscapedText_IsNotAPlaceholder()
    {
        var template = SmartTemplate.Parse("{{user-id}}");

        template.Placeholders.ShouldBeEmpty();
        template.FillStrict(new Model()).ShouldBe("{user-id}");
    }

    [Theory]
    [InlineData("{{user-id")]
    [InlineData("{{user-id}")]
    [InlineData("{{a{b}}")]
    [InlineData("{{a}b}}")]
    [InlineData("{{user-id\n}}")]
    public void Fill_WithBrokenEscape_ThrowsFormatException(string template)
    {
        Should.Throw<FormatException>(() => template.Fill(new Model()));
    }

    // Runs of braces, as in C#: an odd number writes the value between literal braces, an even number writes text

    [Theory]
    [InlineData("{{{name}}}", "{Ana}")]
    [InlineData("{{{{name}}}}", "{{name}}")]
    [InlineData("{{{{{name}}}}}", "{{Ana}}")]
    [InlineData("{{{{user-id}}}}", "{{user-id}}")]
    [InlineData("Use {{name}}: {{{name}}}", "Use {name}: {Ana}")]
    [InlineData("{\"tag\": \"{{{name}}}\"}", "{\"tag\": \"{Ana}\"}")]
    public void Fill_WithRunOfBraces_FollowsCSharp(string template, string expected)
    {
        template.Fill(new Model { Name = "Ana" }).ShouldBe(expected);
    }

    [Theory]
    [InlineData("{{{count:N0??-}}}", "{1,234}")]
    [InlineData("{{{name??Guest}}}", "{Guest}")]
    [InlineData("{{{name}}}", "{}")]
    [InlineData("{{{count,7}}}", "{   1234}")]
    public void Fill_WithValueBetweenBraces_AppliesPlaceholderRules(string template, string expected)
    {
        template.Fill(new Model { Count = 1234 }, CultureInfo.InvariantCulture).ShouldBe(expected);
    }

    [Fact]
    public void Fill_WithNestedPathBetweenBraces_WritesTheValue()
    {
        "{{{user.name}}}".Fill(new { user = new { name = "Ana" } }).ShouldBe("{Ana}");
    }

    [Fact]
    public void Fill_WithEncoderAndValueBetweenBraces_EncodesOnlyTheValue()
    {
        "{{{name}}}".Fill(new Model { Name = "a b" }, Encoders.Url).ShouldBe("{a%20b}");
    }

    [Fact]
    public void FillStrict_WithValueBetweenBraces_RequiresTheValue()
    {
        var template = SmartTemplate.Parse("{{{nmae}}}");

        template.Placeholders.ShouldBe(new[] { "nmae" });
        Should.Throw<MissingPlaceholderValuesException>(() => template.FillStrict(new Model()));
    }

    [Theory]
    [InlineData("{{{name}}")]
    [InlineData("{{{name}")]
    [InlineData("{{{name")]
    [InlineData("{{{{name}}}")]
    [InlineData("{{{user-id}}}")]
    public void Fill_WithUnbalancedOrInvalidRunOfBraces_ThrowsFormatException(string template)
    {
        Should.Throw<FormatException>(() => template.Fill(new Model { Name = "Ana" }));
    }

    // Extra closing braces and spaced names stay as they are

    [Theory]
    [InlineData("{name}}", "Ana}")]
    [InlineData("{{name}}}", "{name}}")]
    [InlineData("{{{name}}}}", "{Ana}}")]
    [InlineData("{{{ name }}}", "{{{ name }}}")]
    public void Fill_WithOtherBraces_KeepsThem(string template, string expected)
    {
        template.Fill(new Model { Name = "Ana" }).ShouldBe(expected);
    }

    // Braces that are ordinary text

    [Theory]
    [InlineData("function() {}")]
    [InlineData("fim}")]
    [InlineData("{\"id\": 1}")]
    [InlineData("{\"a\":{\"b\":1}}")]
    [InlineData("a { color: red }")]
    [InlineData("{ return x; }")]
    [InlineData("{\n  name\n}")]
    [InlineData("{{ name }}")]
    public void Fill_WithBracesThatAreNotPlaceholders_KeepsText(string template)
    {
        template.Fill(new Model { Name = "Ana" }).ShouldBe(template);
        SmartTemplate.Parse(template).Placeholders.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("{\"user\": \"{name}\"}", "{\"user\": \"Ana\"}")]
    [InlineData("{\"a\":{\"b\":\"{name}\"}}", "{\"a\":{\"b\":\"Ana\"}}")]
    [InlineData("{\n  \"user\": {\n    \"name\": \"{name}\"\n  }\n}", "{\n  \"user\": {\n    \"name\": \"Ana\"\n  }\n}")]
    public void Fill_WithJsonTemplate_ReplacesOnlyPlaceholders(string template, string expected)
    {
        template.Fill(new Model { Name = "Ana" }).ShouldBe(expected);
    }

    // Malformed placeholders

    [Theory]
    [InlineData("{user-id}")]
    [InlineData("{name")]
    [InlineData("{a{b}")]
    [InlineData("{name }")]
    [InlineData("{ name}")]
    public void Fill_WithMalformedPlaceholder_ThrowsFormatException(string template)
    {
        Should.Throw<FormatException>(() => template.Fill(new Model()));
    }

    [Fact]
    public void Fill_WithSpacesAroundName_ThrowsWithHint()
    {
        var exception = Should.Throw<FormatException>(() => "Hi { name }".Fill(new Model { Name = "Ana" }));

        exception.Message.ShouldContain("{name}");
    }

    [Theory]
    [InlineData("{user-id}")]
    [InlineData("{name")]
    public void Parse_WithInvalidTemplate_ThrowsFormatException(string template)
    {
        Should.Throw<FormatException>(() => SmartTemplate.Parse(template));
    }

    // SmartTemplate and strict filling

    [Fact]
    public void Placeholders_SkipEscapedBracesAndOmitFallbacks()
    {
        var template = SmartTemplate.Parse("{{literal}} {name??Guest} {count:N0??-}");

        template.Placeholders.ShouldBe(new[] { "name", "count" });
    }

    [Fact]
    public void FillStrict_WithNullValueAndFallback_UsesIt()
    {
        "{count:N0??none}".FillStrict(new Model()).ShouldBe("none");
    }

    [Fact]
    public void FillStrict_WithUnknownKeyAndFallback_Throws()
    {
        var exception = Should.Throw<MissingPlaceholderValuesException>(
            () => "{nmae??Guest}".FillStrict(new Model()));

        exception.MissingKeys.ShouldBe(new[] { "nmae" });
    }

    [Fact]
    public void Validate_WithFormatOnNonFormattableProperty_ThrowsFormatException()
    {
        var template = SmartTemplate.Parse("{name:Guest}");

        Should.Throw<FormatException>(() => template.Validate<Model>());
    }

    [Fact]
    public void Validate_WithFormatOnFormattableOrObjectProperty_DoesNotThrow()
    {
        var template = SmartTemplate.Parse("{count:N0} {date:d} {any:N2}");

        Should.NotThrow(() => template.Validate<Model>());
    }
}
