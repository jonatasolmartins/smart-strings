# SmartStrings v2.1.0 Release Notes

Adds strict filling and reusable templates. `Fill` keeps its behavior.

## New

- `FillStrict` and `TryFill` report placeholders that cannot be satisfied, for objects and dictionaries. Both accept a culture, and both are also available on `TemplateString`.
- `SmartTemplate` parses a template once, lists its placeholders and validates them against a type at startup.

## Examples

### Strict filling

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

### Reusable templates

`SmartTemplate` parses a template once. `Validate<T>` catches a misspelled placeholder at startup, before the template is used.

```csharp
var orders = SmartTemplate.Parse("/users/{userId}/orders?date={date:yyyy-MM-dd}");

orders.Placeholders;             // "userId", "date"
orders.Validate<OrderRequest>(); // throws if OrderRequest lacks one of them

var url = orders.FillStrict(new OrderRequest { UserId = 7, Date = new DateTime(2026, 1, 15) });
// "/users/7/orders?date=2026-01-15"
```

`Validate<T>` checks that the properties exist on `T`, not that they will have values or that formats are valid. A derived instance may have properties that `Validate<T>` does not see.

## Limitations

### `Validate<T>`

- It checks the type you pass as `T`. `Fill` reads the runtime type, so a derived instance may have properties that `Validate<T>` reports as missing.
- It confirms that a property exists, not that it will have a value or that a format is valid.
- It does not accept dictionaries or single values, because there are no properties to check.

### Placeholder names

Only letters, digits and underscores are recognized. Text such as `{user-id}`, `{User.Name}` or `{ name }` stays in the output, and neither strict filling nor `Validate<T>` reports it.

## Upgrade

```bash
dotnet add package SmartStrings --version 2.1.0
```
