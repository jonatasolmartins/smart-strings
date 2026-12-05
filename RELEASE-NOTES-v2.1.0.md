# SmartStrings v2.1.0 Release Notes

Adds strict filling and reusable templates. `Fill` keeps its behavior.

## New

- `FillStrict` and `TryFill` report placeholders that cannot be satisfied, for objects and dictionaries. Both accept a culture, and both are also available on `TemplateString`.
- `SmartTemplate` parses a template once, lists its placeholders and validates them against a type at startup.

## Limitations

### `Validate<T>`

- It checks the type you pass as `T`. `Fill` reads the runtime type, so a derived instance may have properties that `Validate<T>` reports as missing.
- It confirms that a property exists, not that it will have a value or that a format is valid.
- It does not accept dictionaries or single values, because there are no properties to check.

### Placeholder names

Only letters, digits and underscores are recognized. Text such as `{user-id}`, `{User.Name}` or `{ name }` stays in the output, and neither strict filling nor `Validate<T>` reports it.
