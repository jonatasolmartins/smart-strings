<p align="center">
  <img src="./SmartStrings/logo-readme.png" alt="SmartStrings logo" />
</p>

<p align="center">
  <strong>Named string templates for .NET, filled from objects, dictionaries or values.</strong>
</p>

<p align="center">
  <a href="https://www.nuget.org/packages/SmartStrings"><img src="https://img.shields.io/nuget/v/SmartStrings.svg" alt="NuGet version" /></a>
  <a href="https://www.nuget.org/packages/SmartStrings"><img src="https://img.shields.io/nuget/dt/SmartStrings.svg" alt="NuGet downloads" /></a>
  <a href="https://github.com/jonatasolmartins/smart-strings/actions/workflows/nuget-publish.yml"><img src="https://github.com/jonatasolmartins/smart-strings/actions/workflows/nuget-publish.yml/badge.svg" alt="CI status" /></a>
  <a href="./%20LICENSE.txt"><img src="https://img.shields.io/badge/license-MIT-blue.svg" alt="MIT license" /></a>
</p>

---

Keep text such as URLs, messages and labels out of your code. Put a template in configuration, a database or a constant, and fill it at runtime:

```csharp
using SmartStrings;

var template = "Hello {name}, your {plan:Free} plan renews on {renewal:yyyy-MM-dd}.";

var message = template.Fill(new { name = "Ana", renewal = new DateTime(2026, 1, 15) });
// "Hello Ana, your Free plan renews on 2026-01-15."
```

## Contents

- [Installation](#installation)
- [Filling templates](#filling-templates)
- [Fallbacks and formats](#fallbacks-and-formats)
- [Culture](#culture)
- [Strict filling](#strict-filling)
- [Reusable templates](#reusable-templates)
- [API](#api)
- [Behavior to know about](#behavior-to-know-about)
- [Compatibility](#compatibility)

## Installation

```bash
dotnet add package SmartStrings
```

[nuget.org](https://www.nuget.org/packages/SmartStrings) is the primary feed. The package is also published to GitHub Packages, which requires a personal access token (classic) with `read:packages`, even though the package is public. See [GitHub's NuGet registry documentation](https://docs.github.com/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry).

## Filling templates

### From an object

Placeholders match public properties, ignoring case.

```csharp
"Welcome {name}, your ID is {id}.".Fill(new { Name = "Lucas", Id = 12345 });
// "Welcome Lucas, your ID is 12345."
```

### From a dictionary

```csharp
"Hi {name}, you're on the {plan} plan.".Fill(new Dictionary<string, string?>
{
    ["name"] = "Carla",
    ["plan"] = "Standard"
});
// "Hi Carla, you're on the Standard plan."
```

Key matching follows the dictionary's own comparer.

### From values

A single value replaces the first placeholder. Several strings replace placeholders in order of appearance.

```csharp
"Welcome, {user}!".Fill("Alice");
// "Welcome, Alice!"

"Hello {name}, your {plan} plan is active.".Fill("Joe", "Gold");
// "Hello Joe, your Gold plan is active."
```

### From nested models

Use `map` to bind placeholders to nested or computed values. Top-level properties are still matched automatically.

```csharp
var card = new Card { User = new User { Name = "Brian", Company = "SmartCo" } };

"Welcome {NAME} from {COMPANY}".Fill(card, map =>
{
    map.Bind("NAME", c => c.User.Name);
    map.Bind("COMPANY", c => c.User.Company);
});
// "Welcome Brian from SmartCo"
```

### Without extension syntax

`TemplateString` offers `Fill`, `FillStrict` and `TryFill` as static methods.

```csharp
TemplateString.Fill("Hello {name}", new { name = "Joana" });
```

## Fallbacks and formats

The text after `:` depends on the value:

| Placeholder | Value | Result |
|---|---|---|
| `{name:Guest}` | missing or `null` | `Guest` |
| `{name:Guest}` | `"Ana"` | `Ana` |
| `{date:yyyy-MM-dd}` | a `DateTime` | the formatted date |
| `{count:N0}` | `1234567` | `1,234,567` (in `en-US`) |

For numbers, dates and other `IFormattable` values it is a [.NET format string](https://learn.microsoft.com/dotnet/standard/base-types/formatting-types). Otherwise it is a fallback.

### URLs from configuration

Values are inserted as they are, so encode anything that comes from user input.

```csharp
var template = "https://api.company.com/v{version}/orders?date={date:yyyy-MM-dd}&q={query}";

template.Fill(new
{
    version = 2,
    date = new DateTime(2025, 12, 17),
    query = Uri.EscapeDataString("books & games")
});
// "https://api.company.com/v2/orders?date=2025-12-17&q=books%20%26%20games"
```

## Culture

Formats use the thread's current culture unless you choose another one.

```csharp
"{price:C2}".Fill(new { price = 29.99m }, new CultureInfo("en-US")); // "$29.99"
"{price:C2}".Fill(new { price = 29.99m }, new CultureInfo("pt-BR")); // "R$ 29,99"
```

### Dependency injection (.NET 8+)

```csharp
builder.Services.AddSmartStrings("en-US");

// or from configuration
builder.Services.AddSmartStrings(builder.Configuration.GetSection("SmartStrings"));
```

```json
{
  "SmartStrings": {
    "DefaultCulture": "en-US",
    "InheritThreadCulture": true
  }
}
```

The culture is resolved in this order: the one passed to `Fill`, then `DefaultCulture`, then the thread culture (or the invariant culture when `InheritThreadCulture` is `false`). These settings are global to the process.

## Strict filling

`Fill` is tolerant: a placeholder without a value becomes empty. `FillStrict` throws instead, listing every problem at once.

```csharp
try
{
    "Hi {name}, order {ordr}".FillStrict(new { name = "Ana", order = 7 });
}
catch (MissingPlaceholderValuesException ex)
{
    // ex.MissingKeys: "ordr"
}
```

`TryFill` reports the same problems without an exception, and also accepts a culture:

```csharp
if (!"Total: {total:C2}".TryFill(new { }, new CultureInfo("en-US"), out var result, out var missing))
{
    // result is null, missing contains "total"
}
```

Strict filling works with objects and dictionaries:

| Situation | Result |
|---|---|
| The model or dictionary has no such key | error, even with a fallback |
| The value is `null` and there is a fallback | the fallback is used |
| The value is `null` and there is no fallback | error |
| A `null` `IFormattable` property, such as `{price:C2}` | error, because the text is a format |

## Reusable templates

`SmartTemplate` parses a template once. `Validate<T>` catches a misspelled placeholder at startup, before the template is used.

```csharp
var orders = SmartTemplate.Parse("/users/{userId}/orders?date={date:yyyy-MM-dd}");

orders.Placeholders;             // "userId", "date"
orders.Validate<OrderRequest>(); // throws if OrderRequest lacks one of them

var url = orders.FillStrict(new OrderRequest { UserId = 7, Date = new DateTime(2026, 1, 15) });
// "/users/7/orders?date=2026-01-15"
```

`Validate<T>` checks that the properties exist on `T`, not that they will have values or that formats are valid. A derived instance may have properties that `Validate<T>` does not see.

## API

```csharp
string Fill(this string template, string value);
string Fill(this string template, params string[] values);
string Fill(this string template, Dictionary<string, string?> values);
string Fill<T>(this string template, T values);
string Fill<T>(this string template, T values, CultureInfo? culture);
string Fill<T>(this string template, T model, Action<TemplateMap<T>> map);

string FillStrict<T>(this string template, T values, CultureInfo? culture = null);
bool TryFill<T>(this string template, T values, out string? result, out IReadOnlyList<string> missing);
bool TryFill<T>(this string template, T values, CultureInfo? culture, out string? result, out IReadOnlyList<string> missing);

SmartTemplate SmartTemplate.Parse(string template); // Placeholders, Validate<T>, Fill, FillStrict, TryFill

IServiceCollection AddSmartStrings(this IServiceCollection services, Action<SmartStringsOptions>? configure = null);
IServiceCollection AddSmartStrings(this IServiceCollection services, string cultureName);
IServiceCollection AddSmartStrings(this IServiceCollection services, CultureInfo culture);
IServiceCollection AddSmartStrings(this IServiceCollection services, IConfigurationSection section);
IServiceCollection AddSmartStrings(this IServiceCollection services, IConfigurationSection section, Action<SmartStringsOptions> configure);
```

## Behavior to know about

- With `Fill`, a placeholder with no value and no fallback becomes an empty string. Use `FillStrict` to get an error instead.
- A format on a missing value is treated as a fallback: `{price:C2}` without a price yields `C2`.
- Braces cannot be escaped.
- Named placeholders accept letters, digits and underscores. Other text, such as `{user-id}` or `{ name }`, stays in the output, and strict filling does not report it. Nested paths such as `{User.Name}` are not supported; use `map`.

## Compatibility

| Target | Includes |
|---|---|
| `netstandard2.0` (.NET Framework 4.6.1+, .NET Core 2.0+) | templating |
| `net8.0` and later | templating and dependency injection |

## Contributing

Ideas, bug reports and pull requests are welcome. See the [contributing guide](./CONTRIBUTING.md).

## Support

If SmartStrings saves you time, consider starring the repository or sharing it.

☕ [Buy Me a Coffee with ₿] -> erodingbowl94@walletofsatoshi.com or bc1q4sv5sgp4k6tdtrcrhk9nldq5d4ja3rhvr5rluu

## License

[MIT](./%20LICENSE.txt) © 2025 Jonatas Olziris Martins
