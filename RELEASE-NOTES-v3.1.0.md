# SmartStrings v3.1.0 Release Notes

## Check your templates before upgrading

**`{{{name}}}` changed meaning, with no error.** In 3.0.0 it wrote the text `{{name}}`; it now writes the value between braces, such as `{Ana}`, as C# does. To keep writing the text `{{name}}`, use `{{{{name}}}}`.

Only runs of three or more braces attached to a name are affected. `{name}`, `{{name}}` and JSON blocks are unchanged.

## Highlights

- Write values between literal braces: `{{{name}}}` gives `{Ana}`, and `{{{{name}}}}` gives `{{name}}`.
- Unbalanced runs, such as `{{{name}}`, throw `FormatException`.
- `SmartTemplate` now parses its template once, as documented. In a benchmark with three placeholders, filling went from about 1.7 µs and 4.2 KB to 0.46 µs and 1.2 KB.
- `FillStrict`, `TryFill` and single-value filling on strings parse the template once instead of twice.
- The READMEs show how to escape text inside JSON with a custom encoder.

## Also note

- When both the template and the arguments are invalid, the `FormatException` for the template is now thrown first.

## Install

```bash
dotnet add package SmartStrings --version 3.1.0
```
