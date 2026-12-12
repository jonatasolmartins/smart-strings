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

var template = "Hello {user.name}, your {plan??Free} plan renews on {renewal:yyyy-MM-dd}.";

var message = template.Fill(new { user = new { name = "Ana" }, renewal = new DateTime(2026, 1, 15) });
// "Hello Ana, your Free plan renews on 2026-01-15."
```

> This describes **3.0**, which has breaking changes. Upgrading from 2.x? Read the [migration guide](./MIGRATION-3.0.md).

## Installation

```bash
dotnet add package SmartStrings
```

## Template syntax

| Syntax | Meaning |
|---|---|
| `{name}` | a value |
| `{user.name}` | a nested property or dictionary key |
| `{name??Guest}` | fallback when the value is missing or `null` |
| `{total:C2}` | [.NET format string](https://learn.microsoft.com/dotnet/standard/base-types/formatting-types) |
| `{name,-10}` | alignment, as in C# (up to 9999) |
| `{total,8:C2??-}` | all together |
| `{{name}}` | the text `{name}` |
| `{{user-id}}` | the text `{user-id}` |
| `{{{name}}}` | the value between braces, such as `{Ana}` |
| `{{{{name}}}}` | the text `{{name}}` |

A placeholder exists only when a name is attached to `{`. Other braces are ordinary text, so JSON needs no escaping:

```csharp
"""{"user": "{name}"}""".Fill(new { name = "Ana" });
// {"user": "Ana"}
```

Malformed placeholders, such as `{user-id}`, `{name` or `{ name }`, throw `FormatException`. To keep one as text, double the braces: `{{user-id}}`. The content is not validated, but it cannot contain braces or line breaks. As in C#, each pair of braces writes one brace, and an odd one opens a placeholder.

## Filling

```csharp
// Objects and dictionaries: names ignore case
"Hi {name}".Fill(new { Name = "Ana" });
"Hi {name}".Fill(new Dictionary<string, string?> { ["Name"] = "Ana" });

// A single value: the template has one placeholder name
"Welcome, {user}!".Fill("Alice");

// Several strings: numeric placeholders, by index
"{1}, your plan is {0}".Fill("Gold", "Joe");   // "Joe, your plan is Gold"

// Computed values
"{total}".Fill(order, map => map.Bind("total", o => o.Price * o.Quantity));
```

`TemplateString` offers the same operations as static methods.

## Strict filling

`Fill` turns a value that is missing into the fallback or an empty string. `FillStrict` throws instead, listing every problem:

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

| Situation | Result |
|---|---|
| The model or dictionary has no such name | error, even with a fallback |
| The value is `null` and there is a fallback | the fallback is used |
| The value is `null` and there is no fallback | error |

`TryFill` returns `false` and the missing names instead of throwing. A malformed template or an invalid format still throws `FormatException`.

## Reusable templates

`SmartTemplate` parses a template once. `Validate<T>` catches mistakes at startup.

```csharp
var orders = SmartTemplate.Parse("/users/{userId}/orders?date={date:yyyy-MM-dd}");

orders.Placeholders;             // "userId", "date"
orders.Validate<OrderRequest>(); // unknown names, or formats on values that cannot be formatted

var url = orders.FillStrict(new OrderRequest { UserId = 7, Date = new DateTime(2026, 1, 15) });
// "/users/7/orders?date=2026-01-15"
```

`Validate<T>` checks the declared type: it cannot tell whether values will be present or formats are valid, and does not see members of derived types.

## Culture

Extension methods and `SmartTemplate` use the culture you pass, or the thread culture.

```csharp
"{price:C2}".Fill(new { price = 29.99m }, new CultureInfo("en-US")); // "$29.99"
```

For one configured culture, use `ISmartFormatter`:

```csharp
var formatter = new SmartFormatter(new CultureInfo("pt-BR"));

// or with dependency injection (.NET 8+); the first registration wins
builder.Services.AddSmartFormatter(options => options.DefaultCulture = new CultureInfo("pt-BR"));
builder.Services.AddSmartFormatter(builder.Configuration.GetSection("SmartStrings"));
```

```json
{
  "SmartStrings": {
    "DefaultCulture": "pt-BR"
  }
}
```

Only `ISmartFormatter` uses the configured culture. Without one, it uses the thread culture of each call.

## Encoding

Encoders apply to values only, never to the template text or fallbacks.

```csharp
"https://api.com/search?q={query}".Fill(new { query = "books & games" }, Encoders.Url);
// "https://api.com/search?q=books%20%26%20games"

"<p>Hi {name}</p>".Fill(new { name = "<b>" }, Encoders.Html);
// "<p>Hi &lt;b&gt;</p>"

var custom = new TemplateEncoder(value => value.Replace("'", "''"));
```

- `Encoders.Url` encodes **one component**. Do not use it on a value that is a whole URL.
- In URLs with numbers or dates, pass `CultureInfo.InvariantCulture` or use fixed formats.
- `Encoders.Html` is for text and quoted attributes. It does not make values safe inside `<script>`, CSS or `href`.

### JSON

There is no JSON encoder, but .NET's string escaping (built into .NET Core 3.0 and later) works as a custom one:

```csharp
using System.Text.Encodings.Web;

var json = new TemplateEncoder(JavaScriptEncoder.Default.Encode);

"""{"name": "{name}"}""".Fill(new { name = "Ana \"A\"" }, json);
// {"name": "Ana \u0022A\u0022"}   (\u0022 is a quote in JSON)
```

Put every value filled this way **between quotes**: it escapes text and nothing else. To build JSON with numbers, booleans, lists or objects from your types, use `System.Text.Json`.

## Behavior to know about

- A template can read **any public property** reachable from the model, such as `{user.passwordHash}`. If end users edit templates, pass an object made for the template, not your entity.
- Text where a word is attached to a brace, such as `a{color:red}`, is a placeholder. Write `a{{color:red}}`.
- A fallback or format cannot contain braces.
- Passing a literal `null` as the culture is ambiguous: omit it or write `(CultureInfo?)null`.

## Compatibility

| Target | Includes |
|---|---|
| `netstandard2.0` (.NET Framework 4.6.1+, .NET Core 2.0+) | templating and `SmartFormatter` |
| `net8.0` and later | the above and dependency injection |

## Contributing

Ideas, bug reports and pull requests are welcome. See the [contributing guide](./CONTRIBUTING.md).

## Support

If SmartStrings saves you time, consider starring the repository or sharing it.

☕ [Buy Me a Coffee with ₿] -> erodingbowl94@walletofsatoshi.com or bc1q4sv5sgp4k6tdtrcrhk9nldq5d4ja3rhvr5rluu

## License

[MIT](./%20LICENSE.txt) © 2025 Jonatas Olziris Martins
