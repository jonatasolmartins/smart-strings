using Shouldly;
using System.Globalization;

namespace SmartStrings.Tests;

public class SmartTemplateTests
{
    private class Order
    {
        public int UserId { get; set; }
        public DateTime? Date { get; set; }
    }

    private interface IHasId
    {
        int Id { get; }
    }

    private interface IHasName : IHasId
    {
        string Name { get; }
    }

    private const string Url = "/users/{userId}/orders?d={date:yyyy-MM-dd}";

    // Parse and Placeholders

    [Fact]
    public void Parse_WithNullTemplate_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => SmartTemplate.Parse(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("/health")]
    public void Parse_WithoutPlaceholders_HasEmptyList(string template)
    {
        SmartTemplate.Parse(template).Placeholders.ShouldBeEmpty();
    }

    [Fact]
    public void Placeholders_ListsNamesInOrderWithoutFormats()
    {
        SmartTemplate.Parse(Url).Placeholders.ShouldBe(new[] { "userId", "date" });
    }

    [Fact]
    public void Placeholders_IgnoresRepetitionsAndCase()
    {
        SmartTemplate.Parse("{Id} {name} {id}").Placeholders.ShouldBe(new[] { "Id", "name" });
    }

    [Fact]
    public void Placeholders_CannotBeModified()
    {
        var placeholders = SmartTemplate.Parse(Url).Placeholders;

        (placeholders is string[]).ShouldBeFalse();
        (placeholders is IList<string> list && !list.IsReadOnly).ShouldBeFalse();
    }

    // Validate

    [Fact]
    public void Validate_WithAllProperties_DoesNotThrow()
    {
        Should.NotThrow(() => SmartTemplate.Parse(Url).Validate<Order>());
    }

    [Fact]
    public void Validate_WithUnknownPlaceholders_ReportsThemEvenWithFallback()
    {
        var template = SmartTemplate.Parse("{userId} {usrId} {status:active}");

        var exception = Should.Throw<MissingPlaceholderValuesException>(() => template.Validate<Order>());

        exception.MissingKeys.ShouldBe(new[] { "usrId", "status" });
    }

    [Theory]
    [InlineData(typeof(Dictionary<string, object>))]
    [InlineData(typeof(IReadOnlyDictionary<string, string>))]
    [InlineData(typeof(int))]
    [InlineData(typeof(string))]
    [InlineData(typeof(Guid))]
    public void Validate_WithDictionaryOrSingleValueType_ThrowsArgumentException(Type type)
    {
        var validate = typeof(SmartTemplate).GetMethod(nameof(SmartTemplate.Validate))!.MakeGenericMethod(type);
        var template = SmartTemplate.Parse(Url);

        var exception = Should.Throw<System.Reflection.TargetInvocationException>(() => validate.Invoke(template, null));

        exception.InnerException.ShouldBeOfType<ArgumentException>();
    }

    [Fact]
    public void Validate_WithInterface_IncludesInheritedProperties()
    {
        Should.NotThrow(() => SmartTemplate.Parse("{id} {name}").Validate<IHasName>());
    }

    // Filling

    [Fact]
    public void Fill_CanBeReusedWithDifferentValues()
    {
        var template = SmartTemplate.Parse(Url);

        template.Fill(new Order { UserId = 1, Date = new DateTime(2025, 12, 17) })
            .ShouldBe("/users/1/orders?d=2025-12-17");
        template.Fill(new Order { UserId = 2, Date = new DateTime(2026, 1, 5) })
            .ShouldBe("/users/2/orders?d=2026-01-05");
    }

    [Fact]
    public void Fill_WithCulture_AppliesIt()
    {
        var result = SmartTemplate.Parse("{price:C2}").Fill(new { price = 29.99m }, new CultureInfo("en-US"));

        result.ShouldBe("$29.99");
    }

    [Fact]
    public void Fill_WithMissingValue_IsTolerant()
    {
        SmartTemplate.Parse("Hi {name??Guest}").Fill(new { }).ShouldBe("Hi Guest");
    }

    [Fact]
    public void FillStrict_WithMissingValue_Throws()
    {
        var template = SmartTemplate.Parse(Url);

        var exception = Should.Throw<MissingPlaceholderValuesException>(() => template.FillStrict(new Order()));

        exception.MissingKeys.ShouldBe(new[] { "date" });
    }

    [Fact]
    public void FillStrict_WithCulture_AppliesIt()
    {
        var result = SmartTemplate.Parse("{price:C2}").FillStrict(new { price = 29.99m }, new CultureInfo("en-US"));

        result.ShouldBe("$29.99");
    }

    [Fact]
    public void TryFill_WithCulture_AppliesIt()
    {
        var template = SmartTemplate.Parse("{price:C2}");

        template.TryFill(new { price = 29.99m }, new CultureInfo("en-US"), out var result, out _).ShouldBeTrue();
        result.ShouldBe("$29.99");
    }

    [Fact]
    public void TryFill_ReportsSuccessAndFailure()
    {
        var template = SmartTemplate.Parse("Hi {name}");

        template.TryFill(new { name = "Ana" }, out var result, out var missing).ShouldBeTrue();
        result.ShouldBe("Hi Ana");
        missing.ShouldBeEmpty();

        template.TryFill(new { }, out result, out missing).ShouldBeFalse();
        result.ShouldBeNull();
        missing.ShouldBe(new[] { "name" });
    }
}
