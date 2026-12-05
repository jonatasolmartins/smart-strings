# SmartStrings v3.0.0-preview.1 Release Notes

**Preview with breaking changes.** Read the [migration guide](https://github.com/jonatasolmartins/smart-strings/blob/v3.0.0-preview.1/MIGRATION-3.0.md) before upgrading: some templates change output without an error.

## Highlights

- New syntax: `??` for fallbacks, `:` always a format, alignment and nested paths.
- Braces are placeholders only when a name is attached, so JSON works without escaping.
- Several strings fill numeric placeholders by index.
- Objects and dictionaries follow the same rules.
- `ISmartFormatter` replaces the global configuration.
- `Encoders.Url`, `Encoders.Html` and custom encoders.

## Known limitations

- A value between literal braces, such as `{Ana}`, cannot be written yet.
- A template can read any public property reachable from the model.

## Install

```bash
dotnet add package SmartStrings --version 3.0.0-preview.1
```
