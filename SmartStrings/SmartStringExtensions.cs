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
using System.Text.RegularExpressions;

[assembly: InternalsVisibleTo("SmartStrings.Tests")]

namespace SmartStrings
{

    /// <summary>
    /// Provides static access to template filling methods, as an alternative to extension syntax.
    /// </summary>
    public static class TemplateString
    {
         /// <summary>
        /// Replaces the first placeholder in the string with the provided value.
        /// </summary>
        /// <remarks>
        /// Returns the original template if it is null or empty.
        /// </remarks>
        /// <param name="template">The template string containing a single placeholder.</param>
        /// <param name="value">The value to insert into the template.</param>
        /// <returns>The filled string.</returns>
        public static string Fill(string template, string value) =>
            SmartStringExtensions.Fill(template, value);

        /// <summary>
        /// Replaces placeholders in the string with the corresponding values in the order provided.
        /// </summary>
        /// <remarks>
        /// Returns the original template if it is null or empty.
        /// </remarks>
        /// <param name="template">The template string containing placeholders.</param>
        /// <param name="values">The values to insert into the placeholders in order.</param>
        /// <returns>The filled string.</returns>
        public static string Fill(string template, params string[] values) =>
            SmartStringExtensions.Fill(template, values);

        /// <summary>
        /// Replaces named placeholders in the template with values from a dictionary.
        /// Supports fallback values in the form <c>{key:fallback}</c>.
        /// </summary>
        /// <remarks>
        /// Returns the original template if it is null or empty.
        /// </remarks>
        /// <param name="template">The template string containing named placeholders.</param>
        /// <param name="values">A dictionary of keys and values to fill the template.</param>
        /// <returns>The filled string with all placeholders replaced.</returns>
        public static string Fill(string template, Dictionary<string, string?> values) =>
            SmartStringExtensions.Fill(template, values);

        /// <summary>
        /// Replaces placeholders in the template with values from a model.
        /// Supports both flat objects (with public properties) and primitive values.
        /// Named placeholders support fallback values in the form <c>{key:fallback}</c>.
        /// </summary>
        /// <remarks>
        /// If the model is a primitive or string, replaces the first placeholder only.
        /// If the template is null or empty, it is returned as is.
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
        /// If the model is a primitive or string, replaces the first placeholder only.
        /// If the template is null or empty, it is returned as is.
        /// Format specifiers work with DateTime, decimal, int, and other IFormattable types.
        /// </remarks>
        /// <param name="template">The template string containing named or positional placeholders.</param>
        /// <param name="values">A value or object whose data is used to fill the template.</param>
        /// <param name="culture">The culture to use for formatting. If null, uses configured culture or Thread.CurrentCulture.</param>
        /// <returns>The filled string with placeholders replaced accordingly.</returns>
        public static string Fill<T>(string template, T values, CultureInfo culture) =>
            SmartStringExtensions.Fill(template, values, culture);

        /// <summary>
        /// Fills a template using the flat properties of a model, allowing custom overrides for nested or formatted values.
        /// </summary>
        public static string Fill<T>(string template, T model, Action<TemplateMap<T>> map) =>
            SmartStringExtensions.Fill(template, model, map);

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
        internal static readonly Regex NamedPlaceholderRegex = new Regex(@"\{(\w+)(?::([^}]*))?\}", RegexOptions.Compiled);
        private static readonly Regex GenericPlaceholderRegex = new Regex(@"\{[^{}]+\}", RegexOptions.Compiled);

        /// <summary>
        /// Global configuration options for SmartStrings.
        /// </summary>
        internal static SmartStringsOptions GlobalOptions { get; private set; } = new SmartStringsOptions();

        /// <summary>
        /// Configures global defaults for SmartStrings. Used internally by DI extensions.
        /// </summary>
        /// <param name="options">The options to apply globally.</param>
        internal static void ConfigureDefaults(SmartStringsOptions options)
        {
            GlobalOptions = options ?? new SmartStringsOptions();
        }

        /// <summary>
        /// Resolves the culture to use for formatting based on configuration and parameters.
        /// </summary>
        /// <param name="explicitCulture">Explicitly provided culture (highest priority).</param>
        /// <returns>The culture to use for formatting.</returns>
        private static CultureInfo ResolveCulture(CultureInfo? explicitCulture)
        {
            // Priority: explicit > configured > Thread.CurrentCulture > InvariantCulture
            if (explicitCulture != null)
                return explicitCulture;

            if (GlobalOptions.DefaultCulture != null)
                return GlobalOptions.DefaultCulture;

            if (GlobalOptions.InheritThreadCulture)
                return CultureInfo.CurrentCulture;

            return CultureInfo.InvariantCulture;
        }

        /// <summary>
        /// Replaces the first placeholder in the string with the provided value.
        /// </summary>
        /// <remarks>
        /// Returns the original template if it is null or empty.
        /// </remarks>
        /// <param name="template">The template string containing a single placeholder.</param>
        /// <param name="value">The value to insert into the template.</param>
        /// <returns>The filled string.</returns>
        public static string Fill(this string template, string value)
        {
            if (string.IsNullOrEmpty(template)) return template;

            // A MatchEvaluator inserts the value literally; a replacement string would interpret '$' sequences.
            return GenericPlaceholderRegex.Replace(template, _ => value ?? string.Empty, 1);
        }

        /// <summary>
        /// Replaces placeholders in the string with the corresponding values in the order provided.
        /// </summary>
        /// <remarks>
        /// Returns the original template if it is null or empty.
        /// </remarks>
        /// <param name="template">The template string containing placeholders.</param>
        /// <param name="values">The values to insert into the placeholders in order.</param>
        /// <returns>The filled string.</returns>
        public static string Fill(this string template, params string[] values)
        {
            if (string.IsNullOrEmpty(template)) return template;
            if (values is null) throw new ArgumentNullException(nameof(values));

            int i = 0;
            return GenericPlaceholderRegex.Replace(template, _ =>
            {
                if (i < values.Length)
                    return values[i++];
                return _?.Value ?? string.Empty;
            });
        }

        /// <summary>
        /// Replaces named placeholders in the template with values from a dictionary.
        /// Supports fallback values in the form <c>{key:fallback}</c>.
        /// </summary>
        /// <remarks>
        /// Returns the original template if it is null or empty.
        /// </remarks>
        /// <param name="template">The template string containing named placeholders.</param>
        /// <param name="values">A dictionary of keys and values to fill the template.</param>
        /// <returns>The filled string with all placeholders replaced.</returns>
        public static string Fill(this string template, Dictionary<string, string?> values)
        {
            if (string.IsNullOrEmpty(template)) return template;

            return NamedPlaceholderRegex.Replace(template, match =>
            {
                var key = match.Groups[1].Value;
                var fallback = match.Groups[2].Success ? match.Groups[2].Value : string.Empty;

                return values.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value)
                    ? value
                    : fallback;
            });
        }

        /// <summary>
        /// Replaces placeholders in the template with values from a model.
        /// Supports both flat objects (with public properties) and primitive values.
        /// Named placeholders support format specifiers in the form <c>{key:format}</c> for IFormattable types,
        /// or fallback values for non-formattable types.
        /// </summary>
        /// <remarks>
        /// If the model is a primitive or string, replaces the first placeholder only.
        /// If the template is null or empty, it is returned as is.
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
        /// If the model is a primitive or string, replaces the first placeholder only.
        /// If the template is null or empty, it is returned as is.
        /// Format specifiers work with DateTime, decimal, int, and other IFormattable types.
        /// </remarks>
        /// <param name="template">The template string containing named or positional placeholders.</param>
        /// <param name="values">A value or object whose data is used to fill the template.</param>
        /// <param name="culture">The culture to use for formatting. If null, uses configured culture or Thread.CurrentCulture.</param>
        /// <returns>The filled string with placeholders replaced accordingly.</returns>
        public static string Fill<T>(this string template, T values, CultureInfo? culture)
        {

            if (string.IsNullOrEmpty(template)) return template;

            if (values is null)
                return template.FillWithObjects(_ => null, culture);

            // Dictionaries are looked up by key; they must be checked before reading properties.
            var lookup = AsDictionaryLookup(values);
            if (lookup != null)
                return template.FillWithObjects(lookup, culture);

            // The runtime type is used so that a model declared as object (or a base type) is read correctly.
            var type = values.GetType();

            if (type.IsPrimitive || values is string || values is IFormattable)
            {
                var text = values is IFormattable formattable
                    ? formattable.ToString(null, ResolveCulture(culture))
                    : values.ToString();

                return template.Fill(text ?? string.Empty);
            }

            var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in GetReadableProperties(type))
            {
                dict[prop.Name] = prop.GetValue(values);
            }

            return template.FillWithObjects(key => dict.TryGetValue(key, out var value) ? value : null, culture);
        }

        /// <summary>
        /// Returns a key lookup when the value is a dictionary, or null otherwise.
        /// </summary>
        private static Func<string, object?>? AsDictionaryLookup(object values)
        {
            var entries = AsDictionaryEntries(values);
            if (entries == null) return null;

            return key => entries(key).Value;
        }

        /// <summary>
        /// Returns whether a dictionary contains a key, and its value, or null if the value is not a dictionary.
        /// The dictionary's own key comparer is preserved, and empty strings count as missing values,
        /// matching the <c>Dictionary&lt;string, string?&gt;</c> overload.
        /// </summary>
        private static Func<string, (bool Known, object? Value)>? AsDictionaryEntries(object values)
        {
            Func<string, (bool Known, object? Value)>? entries = values switch
            {
                IDictionary<string, object?> d => key => d.TryGetValue(key, out var v) ? (true, v) : (false, null),
                IReadOnlyDictionary<string, object?> d => key => d.TryGetValue(key, out var v) ? (true, v) : (false, null),
                IDictionary<string, string?> d => key => d.TryGetValue(key, out var v) ? (true, (object?)v) : (false, null),
                IReadOnlyDictionary<string, string?> d => key => d.TryGetValue(key, out var v) ? (true, (object?)v) : (false, null),
                IDictionary d => key => d.Contains(key) ? (true, d[key]) : (false, null),
                _ => null
            };

            if (entries == null) return null;

            return key =>
            {
                var (known, value) = entries(key);
                return (known, value is string text && text.Length == 0 ? null : value);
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
        public static string FillStrict<T>(this string template, T values, CultureInfo? culture = null)
        {
            var missing = ResolveStrict(template, values, out var resolved);
            if (missing.Count > 0)
                throw new MissingPlaceholderValuesException(missing);

            return template.FillWithObjects(key => resolved.TryGetValue(key, out var value) ? value : null, culture);
        }

        /// <summary>
        /// Same rules as <see cref="FillStrict{T}"/>, reporting the missing placeholders instead of throwing.
        /// </summary>
        public static bool TryFill<T>(this string template, T values, out string? result, out IReadOnlyList<string> missing) =>
            template.TryFill(values, null, out result, out missing);

        /// <summary>
        /// Same as <see cref="TryFill{T}(string, T, out string?, out IReadOnlyList{string})"/>, formatting with
        /// the given culture. A null culture uses the configured or thread culture.
        /// </summary>
        public static bool TryFill<T>(this string template, T values, CultureInfo? culture, out string? result, out IReadOnlyList<string> missing)
        {
            missing = ResolveStrict(template, values, out var resolved);
            result = missing.Count == 0
                ? template.FillWithObjects(key => resolved.TryGetValue(key, out var value) ? value : null, culture)
                : null;

            return result != null;
        }

        /// <summary>
        /// Reads the value of every placeholder and returns the names of those that cannot be satisfied.
        /// A placeholder is missing when the model has no such key, or when its value is null and
        /// there is no fallback (text after ':' on an IFormattable property is a format, not a fallback).
        /// </summary>
        private static List<string> ResolveStrict<T>(string template, T values, out Dictionary<string, object?> resolved)
        {
            if (template is null) throw new ArgumentNullException(nameof(template));

            var source = AsStrictSource(values);
            var found = new Dictionary<string, object?>(StringComparer.Ordinal);
            var missing = new List<string>();

            foreach (Match match in NamedPlaceholderRegex.Matches(template))
            {
                var key = match.Groups[1].Value;
                var (known, value, formattableType) = source(key);
                var hasFallback = match.Groups[2].Success && !formattableType;

                if (known && value != null)
                    found[key] = value;
                else if ((!known || !hasFallback) && !missing.Contains(key))
                    missing.Add(key);
            }

            resolved = found;
            return missing;
        }

        /// <summary>
        /// Describes how a model answers for a key: whether it exists, its value,
        /// and whether the property is declared with an IFormattable type.
        /// </summary>
        private static Func<string, (bool Known, object? Value, bool FormattableType)> AsStrictSource(object? values)
        {
            if (values is null)
                return _ => (false, null, false);

            var entries = AsDictionaryEntries(values);
            if (entries != null)
            {
                return key =>
                {
                    var (known, value) = entries(key);
                    return (known, value, false);
                };
            }

            var type = values.GetType();
            if (type.IsPrimitive || values is string || values is IFormattable)
                throw new ArgumentException("Strict filling requires an object or a dictionary, not a single value.", nameof(values));

            var properties = new Dictionary<string, PropertyInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in GetReadableProperties(type))
            {
                properties[prop.Name] = prop;
            }

            return key =>
            {
                if (!properties.TryGetValue(key, out var prop))
                    return (false, null, false);

                var declared = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                return (true, prop.GetValue(values), typeof(IFormattable).IsAssignableFrom(declared));
            };
        }

        /// <summary>
        /// Fills a template using the flat properties of a model, allowing custom overrides for nested or formatted values.
        /// </summary>
        public static string Fill<T>(this string template, T model, Action<TemplateMap<T>> map)
        {
            if (string.IsNullOrEmpty(template)) return string.Empty;

            var baseDict = SmartStringExtensions.ExtractValues(model);

            var binder = new TemplateMap<T>(model);
            map?.Invoke(binder);

            foreach (var kv in binder.GetValues())
            {
                baseDict[kv.Key] = kv.Value;
            }

            // Values stay as objects until here so that format specifiers can be applied.
            // Empty strings count as missing, so the fallback is used.
            return template.FillWithObjects(
                key => baseDict.TryGetValue(key, out var value) && !(value is string text && text.Length == 0)
                    ? value
                    : null);
        }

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
        /// Supports format specifiers for IFormattable types (DateTime, decimal, etc.) in the form <c>{key:format}</c>.
        /// For non-formattable types, the colon value is used as a fallback.
        /// </summary>
        private static string FillWithObjects(this string template, Func<string, object?> lookup, CultureInfo? culture = null)
        {
            if (string.IsNullOrEmpty(template)) return template;

            var resolvedCulture = ResolveCulture(culture);

            return NamedPlaceholderRegex.Replace(template, match =>
            {
                var key = match.Groups[1].Value;
                var formatOrFallback = match.Groups[2].Success ? match.Groups[2].Value : string.Empty;

                var value = lookup(key);
                if (value != null)
                {
                    // Check if value implements IFormattable and has a format/fallback specified
                    if (value is IFormattable formattable && !string.IsNullOrEmpty(formatOrFallback))
                    {
                        try
                        {
                            // Try to apply format - if it fails, treat as fallback
                            return formattable.ToString(formatOrFallback, resolvedCulture);
                        }
                        catch
                        {
                            // Format string was invalid, use as fallback instead
                            return formatOrFallback;
                        }
                    }
                    return value.ToString() ?? string.Empty;
                }

                // Key not found or value is null, use fallback
                return formatOrFallback;
            });
        }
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