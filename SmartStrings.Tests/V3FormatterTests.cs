using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using System.Globalization;

namespace SmartStrings.Tests;

/// <summary>
/// 3.0 configuration: culture belongs to an ISmartFormatter instance, with no global state.
/// </summary>
public class V3FormatterTests
{
    private static readonly CultureInfo Brazil = new("pt-BR");
    private static readonly CultureInfo France = new("fr-FR");

    private static T WithThreadCulture<T>(string name, Func<T> action)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(name);
        try
        {
            return action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static ISmartFormatter Resolve(Action<IServiceCollection> register)
    {
        var services = new ServiceCollection();
        register(services);
        return services.BuildServiceProvider().GetRequiredService<ISmartFormatter>();
    }

    private static IConfigurationSection Section(string culture) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["SmartStrings:DefaultCulture"] = culture })
            .Build()
            .GetSection("SmartStrings");

    // Formatter without dependency injection

    [Fact]
    public void Formatter_WithCulture_IgnoresThreadCulture()
    {
        var formatter = new SmartFormatter(Brazil);

        var result = WithThreadCulture("en-US", () => formatter.Fill("{price:N2}", new { price = 29.5m }));

        result.ShouldBe("29,50");
    }

    [Fact]
    public void Formatter_WithoutCulture_UsesThreadCultureOfEachCall()
    {
        var formatter = new SmartFormatter();
        var values = new { price = 29.5m };

        WithThreadCulture("pt-BR", () => formatter.Fill("{price:N2}", values)).ShouldBe("29,50");
        WithThreadCulture("en-US", () => formatter.Fill("{price:N2}", values)).ShouldBe("29.50");
    }

    [Fact]
    public void Formatter_AppliesCultureToValuesWithoutFormat()
    {
        var formatter = new SmartFormatter(Brazil);

        var result = WithThreadCulture("en-US", () => formatter.Fill("{price}", new { price = 29.5m }));

        result.ShouldBe("29,5");
    }

    [Fact]
    public void Formatter_WithSingleValueAndDictionary_UsesCulture()
    {
        var formatter = new SmartFormatter(Brazil);

        formatter.Fill("{n:N2}", 5.5m).ShouldBe("5,50");
        formatter.Fill("{n:N2}", new Dictionary<string, object?> { ["n"] = 5.5m }).ShouldBe("5,50");
    }

    [Fact]
    public void Formatter_FillStrict_UsesCultureAndReportsMissing()
    {
        var formatter = new SmartFormatter(Brazil);

        formatter.FillStrict("{price:N2}", new { price = 29.5m }).ShouldBe("29,50");
        Should.Throw<MissingPlaceholderValuesException>(() => formatter.FillStrict("{other}", new { }));
    }

    [Fact]
    public void Formatter_TryFill_UsesCultureAndReportsMissing()
    {
        var formatter = new SmartFormatter(Brazil);

        formatter.TryFill("{price:N2}", new { price = 29.5m }, out var result, out _).ShouldBeTrue();
        result.ShouldBe("29,50");

        formatter.TryFill("{other}", new { }, out result, out var missing).ShouldBeFalse();
        result.ShouldBeNull();
        missing.ShouldBe(new[] { "other" });
    }

    // Dependency injection

    [Fact]
    public void AddSmartFormatter_RegistersSingletonWithConfiguredCulture()
    {
        var services = new ServiceCollection();
        services.AddSmartFormatter(options => options.DefaultCulture = Brazil);
        var provider = services.BuildServiceProvider();

        var formatter = provider.GetRequiredService<ISmartFormatter>();

        formatter.ShouldBeSameAs(provider.GetRequiredService<ISmartFormatter>());
        formatter.Fill("{n:N2}", 5.5m).ShouldBe("5,50");
    }

    [Fact]
    public void AddSmartFormatter_WithoutConfiguration_UsesThreadCulture()
    {
        var formatter = Resolve(services => services.AddSmartFormatter());

        WithThreadCulture("fr-FR", () => formatter.Fill("{n:N2}", 5.5m)).ShouldBe("5,50");
        WithThreadCulture("en-US", () => formatter.Fill("{n:N2}", 5.5m)).ShouldBe("5.50");
    }

    [Fact]
    public void AddSmartFormatter_WithConfigurationSection_ReadsDefaultCulture()
    {
        var formatter = Resolve(services => services.AddSmartFormatter(Section("pt-BR")));

        WithThreadCulture("en-US", () => formatter.Fill("{n:N2}", 5.5m)).ShouldBe("5,50");
    }

    [Fact]
    public void AddSmartFormatter_WithInvalidCulture_ThrowsOnRegistration()
    {
        var services = new ServiceCollection();

        var exception = Should.Throw<Exception>(() => services.AddSmartFormatter(Section("not a culture!!")));

        exception.ShouldNotBeOfType<NotImplementedException>();
    }

    [Fact]
    public void AddSmartFormatter_CalledTwice_KeepsTheFirstConfiguration()
    {
        var formatter = Resolve(services => services
            .AddSmartFormatter(options => options.DefaultCulture = Brazil)
            .AddSmartFormatter(options => options.DefaultCulture = new CultureInfo("en-US")));

        formatter.Fill("{n:N2}", 5.5m).ShouldBe("5,50");
    }

    // No global state

    [Fact]
    public void RegisteringAFormatter_DoesNotChangeExtensionMethods()
    {
        Resolve(services => services.AddSmartFormatter(options => options.DefaultCulture = Brazil));

        var result = WithThreadCulture("en-US", () => "{n:N2}".Fill(5.5m));

        result.ShouldBe("5.50");
    }

    [Fact]
    public void GlobalConfigurationApi_IsRemoved()
    {
        var assembly = typeof(SmartTemplate).Assembly;

        assembly.GetType("SmartStrings.SmartStringsOptions").ShouldBeNull();
        assembly.GetType("SmartStrings.ServiceCollectionExtensions")!
            .GetMethods()
            .ShouldNotContain(method => method.Name == "AddSmartStrings");
    }

    // map overload

    [Fact]
    public void Fill_WithMapAndCulture_AppliesIt()
    {
        var result = "{price:N2}".Fill(new { price = 29.5m }, map => { }, France);

        result.ShouldBe("29,50");
    }
}
