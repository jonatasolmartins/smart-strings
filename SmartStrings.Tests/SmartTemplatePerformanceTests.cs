using Shouldly;
using System.Globalization;

namespace SmartStrings.Tests;

/// <summary>
/// A SmartTemplate is read once, so filling it allocates much less than filling the same string.
/// Allocations are counted instead of time, which varies between machines.
/// </summary>
public class SmartTemplatePerformanceTests
{
    private const string Text = "Hello {name}, order {id} totals {total:N2} on {date:yyyy-MM-dd}. {note??-}";

    private static readonly object Model = new { name = "Ana", id = 42, total = 1234.5m, date = new DateTime(2026, 1, 15) };
    private static readonly SmartTemplate Template = SmartTemplate.Parse(Text);
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    [Fact]
    public void Fill_OnParsedTemplate_DoesNotParseAgain()
    {
        var fromString = AllocatedBytes(() => Text.Fill(Model, Culture));
        var fromTemplate = AllocatedBytes(() => Template.Fill(Model, Culture));

        fromTemplate.ShouldBeLessThan(fromString / 2);
    }

    [Fact]
    public void FillStrict_OnParsedTemplate_DoesNotParseAgain()
    {
        var fromString = AllocatedBytes(() => Text.FillStrict(new { name = "Ana", id = 42, total = 1m, date = DateTime.MinValue, note = "x" }, Culture));
        var fromTemplate = AllocatedBytes(() => Template.FillStrict(new { name = "Ana", id = 42, total = 1m, date = DateTime.MinValue, note = "x" }, Culture));

        fromTemplate.ShouldBeLessThan(fromString / 2);
    }

    private static long AllocatedBytes(Func<string> fill)
    {
        // The first calls pay for one-time initialization.
        for (var i = 0; i < 100; i++) fill();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++) fill();

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
