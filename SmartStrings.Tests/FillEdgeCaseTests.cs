using Shouldly;
using System.Globalization;

namespace SmartStrings.Tests;

/// <summary>
/// Scenarios where Fill currently corrupts, drops or rejects the value it receives.
/// </summary>
public class FillEdgeCaseTests
{
    // Values containing '$' must be inserted literally

    [Theory]
    [InlineData("a$0b")]
    [InlineData("US$$5")]
    [InlineData("$&")]
    public void Fill_WithDollarSignInSingleValue_InsertsValueLiterally(string value)
    {
        var result = "value={v}".Fill(value);

        result.ShouldBe("value=" + value);
    }

    // Dictionaries other than Dictionary<string, string?>

    [Fact]
    public void Fill_WithDictionaryOfObject_ReplacesByKey()
    {
        var values = new Dictionary<string, object> { ["name"] = "Ana" };

        var result = "Hi {name??Guest}".Fill(values);

        result.ShouldBe("Hi Ana");
    }

    [Fact]
    public void Fill_WithIDictionaryVariable_ReplacesByKey()
    {
        IDictionary<string, string?> values = new Dictionary<string, string?> { ["name"] = "Ana" };

        var result = "Hi {name??Guest}".Fill(values);

        result.ShouldBe("Hi Ana");
    }

    [Fact]
    public void Fill_WithIReadOnlyDictionaryVariable_ReplacesByKey()
    {
        IReadOnlyDictionary<string, string?> values = new Dictionary<string, string?> { ["name"] = "Ana" };

        var result = "Hi {name??Guest}".Fill(values);

        result.ShouldBe("Hi Ana");
    }

    [Fact]
    public void Fill_WithSortedDictionary_ReplacesByKey()
    {
        var values = new SortedDictionary<string, string?> { ["name"] = "Ana" };

        var result = "Hi {name??Guest}".Fill(values);

        result.ShouldBe("Hi Ana");
    }

    // Model whose declared type differs from its runtime type

    [Fact]
    public void Fill_WithModelDeclaredAsObject_ReadsRuntimeProperties()
    {
        object model = new { name = "Ana" };

        var result = "Hi {name??Guest}".Fill(model);

        result.ShouldBe("Hi Ana");
    }

    // Single values that are not primitives

    [Fact]
    public void Fill_WithSingleGuid_ReplacesPlaceholder()
    {
        var id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        var result = "id={id}".Fill(id);

        result.ShouldBe("id=aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    }

    [Fact]
    public void Fill_WithSingleDateTime_ReplacesPlaceholder()
    {
        var moment = new DateTime(2025, 12, 17, 14, 30, 0);

        var result = "when={when}".Fill(moment);

        result.ShouldBe("when=" + moment.ToString(CultureInfo.CurrentCulture));
    }

    [Fact]
    public void Fill_WithSingleEnum_ReplacesPlaceholder()
    {
        var result = "day={day}".Fill(DayOfWeek.Monday);

        result.ShouldBe("day=Monday");
    }

    [Fact]
    public void Fill_WithSingleNullableInt_ReplacesPlaceholder()
    {
        int? count = 5;

        var result = "count={count}".Fill(count);

        result.ShouldBe("count=5");
    }

    // Overload with manual mapping

    [Fact]
    public void Fill_WithMap_AppliesFormatToModelProperty()
    {
        var model = new { date = new DateTime(2025, 12, 17) };

        var result = "{date:yyyy-MM-dd}".Fill(model, map => { });

        result.ShouldBe("2025-12-17");
    }

    [Fact]
    public void Fill_WithMap_AppliesFormatToBoundValue()
    {
        var model = new { Order = new { CreatedAt = new DateTime(2025, 12, 17) } };

        var result = "{date:yyyy-MM-dd}".Fill(model, map => map.Bind("date", m => m.Order.CreatedAt));

        result.ShouldBe("2025-12-17");
    }

    // Model with an indexer

    private class ModelWithIndexer
    {
        public string Name { get; set; } = "Ana";

        public string this[int index] => index.ToString();
    }

    [Fact]
    public void Fill_WithModelHavingIndexer_IgnoresIndexerAndReplacesProperties()
    {
        var result = "Hi {Name}".Fill(new ModelWithIndexer());

        result.ShouldBe("Hi Ana");
    }

    [Fact]
    public void Fill_WithMapAndModelHavingIndexer_IgnoresIndexer()
    {
        var result = "Hi {Name}".Fill(new ModelWithIndexer(), map => { });

        result.ShouldBe("Hi Ana");
    }

    // Null params array

    [Fact]
    public void Fill_WithNullValuesArray_ThrowsArgumentNullException()
    {
        string[] values = null!;

        Should.Throw<ArgumentNullException>(() => "Hi {0}".Fill(values));
    }
}
