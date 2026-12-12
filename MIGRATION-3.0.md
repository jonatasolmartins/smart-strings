# Migrating from SmartStrings 2.x to 3.0

Review your templates, including those in configuration files and databases. The compiler cannot see them.

## 1. Changes in output with no error

Check these first.

| 2.x template or code | 2.x result | 3.0 result | What to do |
|---|---|---|---|
| `{name:Guest}`, value `null` or missing | `Guest` | empty | write `{name??Guest}` |
| `{price:C2}`, value missing | `C2` | empty | add `??` if you need a text |
| `"{n}, {n}".Fill("a")` | `a, {n}` | `a, a` | |
| `.Fill(model)` after `AddSmartStrings("pt-BR")` | configured culture | **thread culture** | use `ISmartFormatter`, or pass the culture |
| `"{1} {0}".Fill("a", "b")` | `a b` | `b a` | numbers are now indexes |
| `{total:N2}`.Fill(5.5m) | `5,5` in pt-BR | `5,50` | remove the format if unwanted |
| `{price}` with a culture passed to `Fill` | thread culture | passed culture | |
| Dictionary key `Name`, template `{name}` | empty, or the fallback (with the default comparer) | the value | rename the key if it should not match |
| `""` in a dictionary or `map`, with a fallback | fallback | `""` | pass `null` to get the fallback |
| `{{name}}` | `{Ana}` | `{name}` | to keep `{Ana}`, write `{{{name}}}` (3.1.0 and later) |
| `{{{name}}}` | `{{Ana}}` | `{Ana}` (3.1.0 and later) | write `{{{{{name}}}}}` to keep `{{Ana}}` |
| `InheritThreadCulture: false` in `appsettings.json` | invariant culture | ignored | set `DefaultCulture` |

## 2. Errors at run time

| Case | Exception | What to do |
|---|---|---|
| `{name:Guest}` when `name` is a `string` with a value | `FormatException` | write `{name??Guest}` |
| `{user-id}`, `{name`, `{ name }` | `FormatException` | fix the placeholder |
| An invalid format | `FormatException` | fix the format |
| Several strings with named placeholders, or a different count | `ArgumentException` | use `{0}`, `{1}`, or pass an object |
| One value with two placeholder names, or none | `ArgumentException` | pass an object |
| Dictionary keys that differ only in case, with no exact match | `ArgumentException` | remove the duplicate |
| A `null` template | `ArgumentNullException` | check before filling |

**Tip:** `SmartTemplate.Parse(template).Validate<TModel>()` finds malformed placeholders, unknown names and formats on `string` properties. Run it over your templates. It does not find `{name:Guest}` on numbers or dates.

## 3. Compile errors

| 2.x | 3.0 |
|---|---|
| `services.AddSmartStrings("pt-BR")` | `services.AddSmartFormatter(o => o.DefaultCulture = new CultureInfo("pt-BR"))` |
| `services.AddSmartStrings(section)` | `services.AddSmartFormatter(section)` |
| `services.AddSmartStrings(section, configure)` | bind the section inside `AddSmartFormatter(configure)` |
| `SmartStringsOptions` | `SmartFormatterOptions` (`DefaultCulture` only) |
| `Fill(model, null)`, `TryFill(model, null, ...)` | omit the `null`, or `(CultureInfo?)null` |

Replacing the registration is not enough: `.Fill()` calls keep compiling but no longer use the configured culture. Inject `ISmartFormatter` where that culture matters.
