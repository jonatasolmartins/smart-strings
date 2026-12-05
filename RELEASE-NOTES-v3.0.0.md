# SmartStrings v3.0.0 Release Notes

**This release has breaking changes.** Read the [migration guide](https://github.com/jonatasolmartins/smart-strings/blob/v3.0.0/MIGRATION-3.0.md) before upgrading from 2.x: some templates change output without an error.

## Highlights

- New syntax: `??` for fallbacks, `:` always a format, alignment and nested paths.
- Braces are placeholders only when a name is attached, so JSON works without escaping.
- `{{...}}` writes its content as text.
- Several strings fill numeric placeholders by index.
- Objects and dictionaries follow the same rules, ignoring case.
- `ISmartFormatter` replaces the global configuration.
- `Encoders.Url`, `Encoders.Html` and custom encoders.

## Changes since 3.0.0-preview.1

- `{{...}}` no longer validates its content, so `{{user-id}}` writes `{user-id}`.
- The migration guide notes that dictionary keys now ignore case.

## Known limitations

- A value between literal braces, such as `{Ana}`, cannot be written yet.
- A template can read any public property reachable from the model.

## Install

```bash
dotnet add package SmartStrings --version 3.0.0
```
