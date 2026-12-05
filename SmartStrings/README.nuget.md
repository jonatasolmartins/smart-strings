# SmartStrings

**Named string templates for .NET, filled from objects, dictionaries or values.**

Keep text such as URLs, messages and labels out of your code. Put a template in configuration, a database or a constant, and fill it at runtime:

```csharp
using SmartStrings;

var template = "Hello {name}, your {plan:Free} plan renews on {renewal:yyyy-MM-dd}.";

var message = template.Fill(new { name = "Ana", renewal = new DateTime(2026, 1, 15) });
// "Hello Ana, your Free plan renews on 2026-01-15."
```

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

`TemplateString.Fill` offers the same overloads as static methods.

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

## Behavior to know about

- A placeholder with no value and no fallback becomes an empty string, so a misspelled name does not raise an error.
- A format on a missing value is treated as a fallback: `{price:C2}` without a price yields `C2`.
- Braces cannot be escaped.
- Named placeholders accept letters, digits and underscores. Nested paths such as `{User.Name}` are not supported; use `map`.

## Compatibility

| Target | Includes |
|---|---|
| `netstandard2.0` (.NET Framework 4.6.1+, .NET Core 2.0+) | templating |
| `net8.0` and later | templating and dependency injection |

## Source and license

[github.com/jonatasolmartins/smart-strings](https://github.com/jonatasolmartins/smart-strings) · MIT
