// SmartStrings - String templating helpers for C#
// https://github.com/jonatasolmartins/smart-strings
//
// Copyright (c) 2025 Jonatas Olziris Martins
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

[assembly: InternalsVisibleTo("SmartStrings.Tests")]

namespace SmartStrings
{

    /// <summary>
    /// Provides static access to template filling methods, as an alternative to extension syntax.
    /// </summary>
    public static class TemplateString
    {
         /// <summary>
        /// Fills a template that has a single placeholder name with the value.
        /// </summary>
        /// <remarks>
        /// The template cannot be null.
        /// </remarks>
        /// <param name="template">A template with exactly one placeholder name, or only {0}.</param>
        /// <param name="value">The value to insert into the template.</param>
        /// <returns>The filled string.</returns>
        public static string Fill(string template, string value) =>
            SmartStringExtensions.Fill(template, value);

        /// <summary>
        /// Replaces numeric placeholders such as {0} with the value at that index.
        /// </summary>
        /// <remarks>
        /// The template cannot be null.
        /// </remarks>
        /// <param name="template">The template string containing placeholders.</param>
        /// <param name="values">The values to insert into the placeholders in order.</param>
        /// <returns>The filled string.</returns>
        public static string Fill(string template, params string[] values) =>
            SmartStringExtensions.Fill(template, values);

        /// <summary>
        /// Replaces named placeholders in the template with values from a dictionary.
        /// Supports fallback values in the form <c>{key??fallback}</c>.
        /// </summary>
        /// <remarks>
        /// The template cannot be null.
        /// </remarks>
        /// <param name="template">The template string containing named placeholders.</param>
        /// <param name="values">A dictionary of keys and values to fill the template.</param>
        /// <returns>The filled string with all placeholders replaced.</returns>
        public static string Fill(string template, Dictionary<string, string?> values) =>
            SmartStringExtensions.Fill(template, values);

        /// <summary>
        /// Replaces placeholders in the template with values from a model.
        /// Supports both flat objects (with public properties) and primitive values.
        /// Named placeholders support fallback values in the form <c>{key??fallback}</c>.
        /// </summary>
        /// <remarks>
        /// A single value needs a template with exactly one placeholder name.
        /// The template cannot be null.
        /// </remarks>
        /// <param name="template">The template string containing named or positional placeholders.</param>
        /// <param name="values">A value or object whose data is used to fill the template.</param>
        /// <returns>The filled string with placeholders replaced accordingly.</returns>
        public static string Fill<T>(string template, T values) =>
            SmartStringExtensions.Fill(template, values);

        /// <summary>
        /// Replaces placeholders in the template with values from a model using the specified culture.
        /// Supports both flat objects (with public properties) and primitive values.
        /// Named placeholders support format specifiers in the form <c>{key:format}</c> for IFormattable types,
        /// or fallback values for non-formattable types.
        /// </summary>
        /// <remarks>
        /// A single value needs a template with exactly one placeholder name.
        /// The template cannot be null.
        /// Format specifiers work with DateTime, decimal, int, and other IFormattable types.
        /// </remarks>
        /// <param name="template">The template string containing named or positional placeholders.</param>
        /// <param name="values">A value or object whose data is used to fill the template.</param>
        /// <param name="culture">The culture to use for formatting. If null, uses the thread culture.</param>
        /// <returns>The filled string with placeholders replaced accordingly.</returns>
        public static string Fill<T>(string template, T values, CultureInfo culture) =>
            SmartStringExtensions.Fill(template, values, culture);

        /// <summary>
        /// Fills a template using the flat properties of a model, allowing custom overrides for nested or formatted values.
        /// </summary>
        public static string Fill<T>(string template, T model, Action<TemplateMap<T>> map) =>
            SmartStringExtensions.Fill(template, model, map);

        /// <summary>Static form of the <c>map</c> overload with a culture.</summary>
        public static string Fill<T>(string template, T model, Action<TemplateMap<T>> map, CultureInfo? culture) =>
            SmartStringExtensions.Fill(template, model, map, culture);

        public static string Fill<T>(string template, T values, TemplateEncoder encoder) =>
            SmartStringExtensions.Fill(template, values, encoder);

        public static string Fill<T>(string template, T values, CultureInfo? culture, TemplateEncoder encoder) =>
            SmartStringExtensions.Fill(template, values, culture, encoder);

        public static string FillStrict<T>(string template, T values, TemplateEncoder encoder) =>
            SmartStringExtensions.FillStrict(template, values, encoder);

        public static string FillStrict<T>(string template, T values, CultureInfo? culture, TemplateEncoder encoder) =>
            SmartStringExtensions.FillStrict(template, values, culture, encoder);

        public static bool TryFill<T>(string template, T values, TemplateEncoder encoder, out string? result, out IReadOnlyList<string> missing) =>
            SmartStringExtensions.TryFill(template, values, encoder, out result, out missing);

        public static bool TryFill<T>(string template, T values, CultureInfo? culture, TemplateEncoder encoder, out string? result, out IReadOnlyList<string> missing) =>
            SmartStringExtensions.TryFill(template, values, culture, encoder, out result, out missing);

        /// <summary>Static form of the <c>FillStrict</c> extension method.</summary>
        public static string FillStrict<T>(string template, T values, CultureInfo? culture = null) =>
            SmartStringExtensions.FillStrict(template, values, culture);

        /// <summary>Static form of the <c>TryFill</c> extension method.</summary>
        public static bool TryFill<T>(string template, T values, out string? result, out IReadOnlyList<string> missing) =>
            SmartStringExtensions.TryFill(template, values, out result, out missing);

        /// <summary>Static form of the <c>TryFill</c> extension method with a culture.</summary>
        public static bool TryFill<T>(string template, T values, CultureInfo? culture, out string? result, out IReadOnlyList<string> missing) =>
            SmartStringExtensions.TryFill(template, values, culture, out result, out missing);
    }
    /// <summary>
    /// Provides extension methods for filling string templates with values.
    /// </summary>
    public static class SmartStringExtensions
    {
        /// <summary>
        /// The given culture, or the thread culture.
        /// </summary>
        private static CultureInfo ResolveCulture(CultureInfo? culture) => culture ?? CultureInfo.CurrentCulture;

        /// <summary>
        /// Fills a template that has a single placeholder name with the value.
        /// </summary>
        /// <remarks>
        /// The template cannot be null.
        /// </remarks>
        /// <param name="template">A template with exactly one placeholder name, or only {0}.</param>
        /// <param name="value">The value to insert into the template.</param>
        /// <returns>The filled string.</returns>
        public static string Fill(this string template, string value)
        {
            return FillSingle(Parse(template), value, null, null);
        }

        /// <summary>
        /// Replaces numeric placeholders such as {0} with the value at that index.
        /// </summary>
        /// <remarks>
        /// The template cannot be null.
        /// </remarks>
        /// <param name="template">The template string containing placeholders.</param>
        /// <param name="values">The values to insert into the placeholders in order.</param>
        /// <returns>The filled string.</returns>
        public static string Fill(this string template, params string[] values)
        {
            if (template is null) throw new ArgumentNullException(nameof(template));
            if (values is null) throw new ArgumentNullException(nameof(values));

            var segments = TemplateParser.Parse(template);
            var indexes = new HashSet<int>();
            foreach (var name in PlaceholderNames(segments))
            {
                if (!int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out var index) || index >= values.Length)
                    throw new ArgumentException(
                        $"With {values.Length} values, placeholders must be numbers from 0 to {values.Length - 1}, but found '{name}'.",
                        nameof(template));

                indexes.Add(index);
            }

            if (indexes.Count != values.Length)
                throw new ArgumentException(
                    $"{values.Length} values were given, but the template uses {indexes.Count} of them.", nameof(values));

            return TemplateParser.Render(
                segments, name => values[int.Parse(name, CultureInfo.InvariantCulture)], ResolveCulture(null));
        }

        /// <summary>
        /// Fills a template that has a single placeholder name with one value.
        /// </summary>
        private static string FillSingle(List<TemplateSegment> segments, object? value, CultureInfo? culture, TemplateEncoder? encoder)
        {
            var names = new HashSet<string>(PlaceholderNames(segments), StringComparer.OrdinalIgnoreCase);
            var name = names.Count == 1 ? System.Linq.Enumerable.First(names) : null;
            var isOtherIndex = name != null && int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out var index) && index != 0;

            if (name == null || isOtherIndex)
                throw new ArgumentException(
                    "A single value needs a template with exactly one placeholder name, or only {0}.", "template");

            return TemplateParser.Render(segments, _ => value, ResolveCulture(culture), encoder);
        }

        private static IEnumerable<string> PlaceholderNames(List<TemplateSegment> segments)
        {
            foreach (var segment in segments)
            {
                if (segment.Name != null) yield return segment.Name;
            }
        }

        /// <summary>
        /// Replaces named placeholders in the template with values from a dictionary.
        /// Supports fallback values in the form <c>{key??fallback}</c>.
        /// </summary>
        /// <remarks>
        /// The template cannot be null.
        /// </remarks>
        /// <param name="template">The template string containing named placeholders.</param>
        /// <param name="values">A dictionary of keys and values to fill the template.</param>
        /// <returns>The filled string with all placeholders replaced.</returns>
        public static string Fill(this string template, Dictionary<string, string?> values)
        {
            if (template is null) throw new ArgumentNullException(nameof(template));

            return FillWithObjects(Parse(template), PathLookup(EntrySource(AsDictionaryEntries(values)!)));
        }

        /// <summary>
        /// Replaces placeholders in the template with values from a model.
        /// Supports both flat objects (with public properties) and primitive values.
        /// Named placeholders support format specifiers in the form <c>{key:format}</c> for IFormattable types,
        /// or fallback values for non-formattable types.
        /// </summary>
        /// <remarks>
        /// A single value needs a template with exactly one placeholder name.
        /// The template cannot be null.
        /// Format specifiers work with DateTime, decimal, int, and other IFormattable types.
        /// </remarks>
        /// <param name="template">The template string containing named or positional placeholders.</param>
        /// <param name="values">A value or object whose data is used to fill the template.</param>
        /// <returns>The filled string with placeholders replaced accordingly.</returns>
        public static string Fill<T>(this string template, T values)
        {
            return Fill(template, values, (CultureInfo?)null);
        }

        /// <summary>
        /// Replaces placeholders in the template with values from a model using the specified culture.
        /// Supports both flat objects (with public properties) and primitive values.
        /// Named placeholders support format specifiers in the form <c>{key:format}</c> for IFormattable types,
        /// or fallback values for non-formattable types.
        /// </summary>
        /// <remarks>
        /// A single value needs a template with exactly one placeholder name.
        /// The template cannot be null.
        /// Format specifiers work with DateTime, decimal, int, and other IFormattable types.
        /// </remarks>
        /// <param name="template">The template string containing named or positional placeholders.</param>
        /// <param name="values">A value or object whose data is used to fill the template.</param>
        /// <param name="culture">The culture to use for formatting. If null, uses the thread culture.</param>
        /// <returns>The filled string with placeholders replaced accordingly.</returns>
        public static string Fill<T>(this string template, T values, CultureInfo? culture) =>
            FillCore(Parse(template), values, culture, null);

        internal static string FillCore<T>(List<TemplateSegment> segments, T values, CultureInfo? culture, TemplateEncoder? encoder)
        {
            if (values is null)
                return FillWithObjects(segments, _ => null, culture, encoder);

            // Dictionaries are looked up by key; they must be checked before reading properties.
            var entries = AsDictionaryEntries(values);
            if (entries != null)
                return FillWithObjects(segments, PathLookup(EntrySource(entries)), culture, encoder);

            // The runtime type is used so that a model declared as object (or a base type) is read correctly.
            var type = values.GetType();

            if (type.IsPrimitive || values is string || values is IFormattable)
            {
                return FillSingle(segments, values, culture, encoder);
            }

            return FillWithObjects(segments, PathLookup(PropertySource(values)), culture, encoder);
        }

        /// <summary>
        /// Returns whether a dictionary contains a key, and its value, or null if the value is not a dictionary.
        /// The exact key wins; otherwise keys are compared ignoring case, and more than one match is an error.
        /// </summary>
        internal static Func<string, (bool Known, object? Value)>? AsDictionaryEntries(object values)
        {
            return values switch
            {
                IDictionary<string, object?> d => Entries(key => d.TryGetValue(key, out var v) ? (true, v) : (false, null), () => d.Keys),
                IReadOnlyDictionary<string, object?> d => Entries(key => d.TryGetValue(key, out var v) ? (true, v) : (false, null), () => d.Keys),
                IDictionary<string, string?> d => Entries(key => d.TryGetValue(key, out var v) ? (true, (object?)v) : (false, null), () => d.Keys),
                IReadOnlyDictionary<string, string?> d => Entries(key => d.TryGetValue(key, out var v) ? (true, (object?)v) : (false, null), () => d.Keys),
                IDictionary d => Entries(key => d.Contains(key) ? (true, d[key]) : (false, null), () => d.Keys),
                _ => null
            };
        }

        private static Func<string, (bool Known, object? Value)> Entries(
            Func<string, (bool Known, object? Value)> exact, Func<IEnumerable> keys)
        {
            return key =>
            {
                var found = exact(key);
                if (found.Known) return found;

                string? match = null;
                foreach (var candidate in keys())
                {
                    if (!(candidate is string text) || !string.Equals(text, key, StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (match != null)
                        throw new ArgumentException($"The key '{key}' is ambiguous: '{match}' and '{text}' differ only in case.");

                    match = text;
                }

                return match == null ? found : exact(match);
            };
        }

        /// <summary>
        /// Public instance properties that can be read without arguments (indexers are skipped).
        /// </summary>
        internal static IEnumerable<PropertyInfo> GetReadableProperties(Type type)
        {
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (prop.CanRead && prop.GetIndexParameters().Length == 0)
                    yield return prop;
            }
        }


        /// <summary>
        /// Fills a template from an object or dictionary, failing when a placeholder cannot be satisfied.
        /// </summary>
        /// <exception cref="ArgumentNullException">The template is null.</exception>
        /// <exception cref="MissingPlaceholderValuesException">One or more placeholders have no value.</exception>
        /// <exception cref="ArgumentException">The value is a single value rather than an object or dictionary.</exception>
        public static string FillStrict<T>(this string template, T values, CultureInfo? culture = null) =>
            FillStrictCore(Parse(template), values, culture, null);

        internal static string FillStrictCore<T>(List<TemplateSegment> segments, T values, CultureInfo? culture, TemplateEncoder? encoder)
        {
            var missing = ResolveStrict(segments, values, out var resolved);
            if (missing.Count > 0)
                throw new MissingPlaceholderValuesException(missing);

            return FillWithObjects(segments, key => resolved.TryGetValue(key, out var value) ? value : null, culture, encoder);
        }

        /// <summary>
        /// Same rules as <see cref="FillStrict{T}(string, T, CultureInfo?)"/>, reporting the missing placeholders instead of throwing.
        /// </summary>
        public static bool TryFill<T>(this string template, T values, out string? result, out IReadOnlyList<string> missing) =>
            template.TryFill(values, (CultureInfo?)null, out result, out missing);

        /// <summary>
        /// Same as <see cref="TryFill{T}(string, T, out string?, out IReadOnlyList{string})"/>, formatting with
        /// the given culture. A null culture uses the configured or thread culture.
        /// </summary>
        public static bool TryFill<T>(this string template, T values, CultureInfo? culture, out string? result, out IReadOnlyList<string> missing) =>
            TryFillCore(Parse(template), values, culture, null, out result, out missing);

        internal static bool TryFillCore<T>(
            List<TemplateSegment> segments, T values, CultureInfo? culture, TemplateEncoder? encoder,
            out string? result, out IReadOnlyList<string> missing)
        {
            missing = ResolveStrict(segments, values, out var resolved);
            result = missing.Count == 0
                ? FillWithObjects(segments, key => resolved.TryGetValue(key, out var value) ? value : null, culture, encoder)
                : null;

            return result != null;
        }

        /// <summary>
        /// Reads the value of every placeholder and returns the names of those that cannot be satisfied.
        /// A placeholder is missing when the model has no such key, or when its value is null and
        /// the placeholder has no <c>??</c> fallback.
        /// </summary>
        private static List<string> ResolveStrict<T>(List<TemplateSegment> segments, T values, out Dictionary<string, object?> resolved)
        {
            var source = AsStrictSource(values);
            var found = new Dictionary<string, object?>(StringComparer.Ordinal);
            var missing = new List<string>();

            foreach (var segment in segments)
            {
                var key = segment.Name;
                if (key == null) continue;

                var (known, value) = PathResolver.Resolve(key, source);

                if (known && value != null)
                    found[key] = value;
                else if ((!known || segment.Fallback == null) && !missing.Contains(key))
                    missing.Add(key);
            }

            resolved = found;
            return missing;
        }

        /// <summary>
        /// The root source for strict filling.
        /// </summary>
        private static Func<string, (bool Known, object? Value, Type? Declared)> AsStrictSource(object? values)
        {
            if (values is null)
                return _ => (false, null, null);

            var entries = AsDictionaryEntries(values);
            if (entries != null)
                return EntrySource(entries);

            var type = values.GetType();
            if (type.IsPrimitive || values is string || values is IFormattable)
                throw new ArgumentException("Strict filling requires an object or a dictionary, not a single value.", nameof(values));

            return PropertySource(values);
        }

        private static Func<string, (bool Known, object? Value, Type? Declared)> PropertySource(object model)
        {
            var properties = PathResolver.GetProperties(model.GetType());

            return key => properties.TryGetValue(key, out var property)
                ? (true, property.GetValue(model), property.PropertyType)
                : (false, (object?)null, (Type?)null);
        }

        private static Func<string, (bool Known, object? Value, Type? Declared)> EntrySource(
            Func<string, (bool Known, object? Value)> entries)
        {
            return key =>
            {
                var (known, value) = entries(key);
                return (known, value, null);
            };
        }

        private static Func<string, object?> PathLookup(Func<string, (bool Known, object? Value, Type? Declared)> source) =>
            key => PathResolver.Resolve(key, source).Value;

        /// <summary>
        /// Fills a template using the flat properties of a model, allowing custom overrides for nested or formatted values.
        /// </summary>
        public static string Fill<T>(this string template, T model, Action<TemplateMap<T>> map) =>
            template.Fill(model, map, null);

        /// <summary>
        /// Same as the <c>map</c> overload, formatting with the given culture.
        /// </summary>
        public static string Fill<T>(this string template, T model, Action<TemplateMap<T>> map, CultureInfo? culture)
        {
            if (template is null) throw new ArgumentNullException(nameof(template));

            var baseDict = SmartStringExtensions.ExtractValues(model);

            var binder = new TemplateMap<T>(model);
            map?.Invoke(binder);

            foreach (var kv in binder.GetValues())
            {
                baseDict[kv.Key] = kv.Value;
            }

            // Values stay as objects until here so that format specifiers can be applied.
            // Empty strings count as missing, so the fallback is used.
            var properties = PathResolver.GetProperties(typeof(T));

            return FillWithObjects(Parse(template), PathLookup(key =>
            {
                if (!baseDict.TryGetValue(key, out var value))
                    return (false, null, null);

                var declared = properties.TryGetValue(key, out var property) ? property.PropertyType : null;
                return (true, value, declared);
            }), culture);
        }

        public static string Fill<T>(this string template, T values, TemplateEncoder encoder) =>
            FillCore(Parse(template), values, null, encoder ?? throw new ArgumentNullException(nameof(encoder)));

        public static string Fill<T>(this string template, T values, CultureInfo? culture, TemplateEncoder encoder) =>
            FillCore(Parse(template), values, culture, encoder ?? throw new ArgumentNullException(nameof(encoder)));

        public static string FillStrict<T>(this string template, T values, TemplateEncoder encoder) =>
            FillStrictCore(Parse(template), values, null, encoder ?? throw new ArgumentNullException(nameof(encoder)));

        public static string FillStrict<T>(this string template, T values, CultureInfo? culture, TemplateEncoder encoder) =>
            FillStrictCore(Parse(template), values, culture, encoder ?? throw new ArgumentNullException(nameof(encoder)));

        public static bool TryFill<T>(this string template, T values, TemplateEncoder encoder, out string? result, out IReadOnlyList<string> missing) =>
            TryFillCore(Parse(template), values, null, encoder ?? throw new ArgumentNullException(nameof(encoder)), out result, out missing);

        public static bool TryFill<T>(this string template, T values, CultureInfo? culture, TemplateEncoder encoder, out string? result, out IReadOnlyList<string> missing) =>
            TryFillCore(Parse(template), values, culture, encoder ?? throw new ArgumentNullException(nameof(encoder)), out result, out missing);

        /// <summary>
        /// Extracts public instance property values from the model into a dictionary.
        /// </summary>
        private static Dictionary<string, object?> ExtractValues<T>(T model)
        {
            var result = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            if (model == null) return result;

            foreach (var prop in GetReadableProperties(typeof(T)))
            {
                result[prop.Name] = prop.GetValue(model);
            }

            return result;
        }

        /// <summary>
        /// Replaces named placeholders in the template with values returned by a key lookup.
        /// Formats use <c>{key:format}</c> and fallbacks <c>{key??fallback}</c>.
        /// </summary>
        private static string FillWithObjects(
            List<TemplateSegment> segments, Func<string, object?> lookup, CultureInfo? culture = null, TemplateEncoder? encoder = null) =>
            TemplateParser.Render(segments, lookup, ResolveCulture(culture), encoder);

        private static List<TemplateSegment> Parse(string template) =>
            TemplateParser.Parse(template ?? throw new ArgumentNullException(nameof(template)));
    }

    /// <summary>
    /// Enables manual binding of values from a complex object to string placeholders.
    /// </summary>
    /// <typeparam name="T">The source object type.</typeparam>
    public class TemplateMap<T>
    {
        private readonly Dictionary<string, object?> _values = new();

        /// <summary>
        /// The original source object passed to Fill.
        /// </summary>
        public T Source { get; }

        public TemplateMap(T source)
        {
            Source = source;
        }

        /// Binds a value to a placeholder key.
        /// If the resolved value is null or empty, and the template has a fallback (e.g., {KEY:Fallback}),
        /// the fallback will be used instead.
        /// <example>
        /// map.Bind("USERNAME", r => r.User?.FullName);
        /// </example>
        public void Bind(string key, Func<T, object?> resolver)
        {
            _values[key] = resolver(Source);
        }

        /// <summary>
        /// Binds or overrides a placeholder value manually.
        /// </summary>
        public string? this[string key]
        {
            get => _values.TryGetValue(key, out var val) ? val?.ToString() : null;
            set => _values[key] = value;
        }

        internal Dictionary<string, object?> GetValues() => _values;
    }
}