using Shouldly;
using System.Globalization;

namespace SmartStrings.Tests;

/// <summary>
/// 3.0 nested paths such as {User.Name} and C#-style alignment such as {name,-10}.
/// </summary>
public class V3PathAndAlignmentTests
{
    private class User
    {
        public string? Name { get; set; }
        public DateTime? Since { get; set; }
        public Address? Address { get; set; }
    }

    private class Address
    {
        public string? City { get; set; }
    }

    private class Model
    {
        public User? User { get; set; }
        public Dictionary<string, object?>? Tags { get; set; }
    }

    private static Model Ana() => new()
    {
        User = new User
        {
            Name = "Ana",
            Since = new DateTime(2025, 12, 17),
            Address = new Address { City = "Recife" }
        },
        Tags = new Dictionary<string, object?> { ["plan"] = "Gold" }
    };

    private static IReadOnlyList<string> MissingKeys<T>(string template, T values) =>
        Should.Throw<MissingPlaceholderValuesException>(() => template.FillStrict(values)).MissingKeys;

    // Nested paths

    [Theory]
    [InlineData("{User.Name}", "Ana")]
    [InlineData("{user.name}", "Ana")]
    [InlineData("{User.Address.City}", "Recife")]
    [InlineData("{User.Since:yyyy-MM-dd}", "2025-12-17")]
    [InlineData("{Tags.plan}", "Gold")]
    public void Fill_WithPath_ReadsNestedValue(string template, string expected)
    {
        template.Fill(Ana()).ShouldBe(expected);
    }

    [Fact]
    public void Fill_WithDictionaryRoot_FollowsPath()
    {
        var values = new Dictionary<string, object?> { ["user"] = new User { Name = "Ana" } };

        "{user.Name}".Fill(values).ShouldBe("Ana");
    }

    [Theory]
    [InlineData("{User.Name??Guest}", "Guest")]
    [InlineData("{User.Address.City??-}", "-")]
    [InlineData("[{User.Name}]", "[]")]
    public void Fill_WithNullInPath_UsesFallbackWithoutThrowing(string template, string expected)
    {
        template.Fill(new Model()).ShouldBe(expected);
    }

    [Fact]
    public void Fill_WithUnknownNestedProperty_UsesFallback()
    {
        "{User.Nmae??Guest}".Fill(Ana()).ShouldBe("Guest");
    }

    [Fact]
    public void Fill_WithMap_ReadsPathWithoutBinding()
    {
        "{User.Name}".Fill(Ana(), map => { }).ShouldBe("Ana");
    }

    [Fact]
    public void Fill_WithMap_BoundPathOverridesModel()
    {
        "{User.Name}".Fill(Ana(), map => map.Bind("User.Name", _ => "Bia")).ShouldBe("Bia");
    }

    [Theory]
    [InlineData("{User..Name}")]
    [InlineData("{User.}")]
    public void Fill_WithMalformedPath_ThrowsFormatException(string template)
    {
        Should.Throw<FormatException>(() => template.Fill(Ana()));
    }

    // Strict filling and validation

    [Fact]
    public void FillStrict_WithPath_FillsTemplate()
    {
        "{User.Name} - {User.Address.City}".FillStrict(Ana()).ShouldBe("Ana - Recife");
    }

    [Fact]
    public void FillStrict_WithNullInPathAndNoFallback_ReportsFullPath()
    {
        MissingKeys("{User.Name}", new Model()).ShouldBe(new[] { "User.Name" });
    }

    [Fact]
    public void FillStrict_WithNullInPathAndFallback_UsesIt()
    {
        "{User.Name??Guest}".FillStrict(new Model()).ShouldBe("Guest");
    }

    [Fact]
    public void FillStrict_WithUnknownNestedPropertyAndFallback_Throws()
    {
        MissingKeys("{User.Nmae??Guest}", Ana()).ShouldBe(new[] { "User.Nmae" });
    }

    [Fact]
    public void FillStrict_WithNullParentAndUnknownNestedProperty_Throws()
    {
        // The declared type shows that the property does not exist, even with a null parent.
        MissingKeys("{User.Nmae??Guest}", new Model()).ShouldBe(new[] { "User.Nmae" });
    }

    [Fact]
    public void Placeholders_ListsFullPaths()
    {
        SmartTemplate.Parse("{User.Name} {user.name} {User.Since:d}").Placeholders
            .ShouldBe(new[] { "User.Name", "User.Since" });
    }

    [Fact]
    public void Validate_WithValidPaths_DoesNotThrow()
    {
        // Keys of a dictionary property are only known at run time.
        var template = SmartTemplate.Parse("{User.Address.City} {User.Since:d} {Tags.anything}");

        Should.NotThrow(() => template.Validate<Model>());
    }

    [Fact]
    public void Validate_WithUnknownNestedProperty_ReportsFullPath()
    {
        var template = SmartTemplate.Parse("{User.Nmae} {User.Address.Town}");

        var exception = Should.Throw<MissingPlaceholderValuesException>(() => template.Validate<Model>());

        exception.MissingKeys.ShouldBe(new[] { "User.Nmae", "User.Address.Town" });
    }

    // Alignment

    [Theory]
    [InlineData("[{name,6}]", "[   Ana]")]
    [InlineData("[{name,-6}]", "[Ana   ]")]
    [InlineData("[{name,2}]", "[Ana]")]
    [InlineData("[{missing,4}]", "[    ]")]
    [InlineData("[{missing,4??-}]", "[   -]")]
    public void Fill_WithAlignment_PadsText(string template, string expected)
    {
        template.Fill(new { name = "Ana" }).ShouldBe(expected);
    }

    [Theory]
    [InlineData("[{name, 6}]", "[   Ana]")]
    [InlineData("[{name , 6}]", "[   Ana]")]
    [InlineData("[{name ,-6}]", "[Ana   ]")]
    [InlineData("[{name, -6??-}]", "[Ana   ]")]
    public void Fill_WithSpacesAroundAlignmentComma_PadsText(string template, string expected)
    {
        template.Fill(new { name = "Ana" }).ShouldBe(expected);
    }

    [Fact]
    public void Fill_WithAlignmentAtTheLimit_PadsText()
    {
        "{name,9999}".Fill(new { name = "Ana" }).Length.ShouldBe(9999);
    }

    [Theory]
    [InlineData("{name,10000}")]
    [InlineData("{name,-10000}")]
    [InlineData("{name,99999999999}")]
    public void Fill_WithAlignmentOverTheLimit_ThrowsWithTheLimitInTheMessage(string template)
    {
        var exception = Should.Throw<FormatException>(() => template.Fill(new { name = "Ana" }));

        exception.Message.ShouldContain("9999");
    }

    [Fact]
    public void Fill_WithAlignmentAndFormat_PadsFormattedValue()
    {
        var result = "[{price,8:C2}]".Fill(new { price = 29.99m }, new CultureInfo("en-US"));

        result.ShouldBe("[  $29.99]");
    }

    [Fact]
    public void FillStrict_WithAlignment_PadsText()
    {
        "[{name,-5}]".FillStrict(new { name = "Ana" }).ShouldBe("[Ana  ]");
    }

    [Theory]
    [InlineData("{name,}")]
    [InlineData("{name,x}")]
    public void Fill_WithInvalidAlignment_ThrowsFormatException(string template)
    {
        Should.Throw<FormatException>(() => template.Fill(new { name = "Ana" }));
    }
}
