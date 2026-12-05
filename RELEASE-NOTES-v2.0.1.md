# SmartStrings v2.0.1 Release Notes

Bug fix release. No public signatures changed, but **some fixes change the output of code that ran without errors in 2.0.0**. Read "Behavior changes" before upgrading.

## Fixes

- Single values containing `$` (such as `a$0b` or `US$$5`) are now inserted literally.
- `Fill` accepts dictionaries other than `Dictionary<string, string?>` (for example `Dictionary<string, object>`, `IDictionary`, `IReadOnlyDictionary`, `SortedDictionary`) instead of throwing `TargetParameterCountException`.
- A model declared as `object` or as a base type now has its runtime properties read.
- Single `Guid`, `DateTime`, enum and nullable values now replace the placeholder instead of leaving it empty.
- Models with indexers no longer throw `TargetParameterCountException`.
- The `map` overload now applies format specifiers such as `{date:yyyy-MM-dd}` and `{price:C2}`.
- A `null` values array now throws `ArgumentNullException` instead of `NullReferenceException`.

## Behavior changes

### Text after `:` in the `map` overload

For numbers, dates and other `IFormattable` values, the text after `:` is now read as a format, as the other object overloads already did.

```csharp
// count = 5
"{count:none}".Fill(model, map => { });
// 2.0.0: "5"
// 2.0.1: "none"
```

Check templates used with `map` that put fallback text on a number or date.

### Other changes

- With `map`, formats use the configured culture, or the thread culture.
- Single `IFormattable` values (including `decimal`, `double` and `int`) use the culture passed to `Fill`, or the configured one. Before, it was ignored.
- A model that implements `IFormattable` is treated as a single value, not as an object with properties.
- A model that implements a dictionary interface is looked up by key, not by property.
- A derived model passed through a base type variable now also exposes the derived properties.
- A `null` values array throws even when the template has no placeholders. Before, the template was returned unchanged.

## Upgrade

```bash
dotnet add package SmartStrings --version 2.0.1
```
