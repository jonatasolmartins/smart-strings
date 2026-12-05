using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace SmartStrings
{
    /// <summary>
    /// A template parsed once and reused. Instances are immutable and safe for concurrent use.
    /// </summary>
    public sealed class SmartTemplate
    {
        private readonly string _template;

        private SmartTemplate(string template)
        {
            _template = template;

            var names = SmartStringExtensions.NamedPlaceholderRegex.Matches(template)
                .Cast<Match>()
                .Select(match => match.Groups[1].Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            Placeholders = Array.AsReadOnly(names);
        }

        /// <summary>
        /// Placeholder names in order of appearance, without repetitions (ignoring case).
        /// </summary>
        public IReadOnlyList<string> Placeholders { get; }

        /// <exception cref="ArgumentNullException">The template is null.</exception>
        public static SmartTemplate Parse(string template) =>
            new SmartTemplate(template ?? throw new ArgumentNullException(nameof(template)));

        /// <summary>
        /// Checks that <typeparamref name="T"/> has a property for every placeholder. Values are not checked.
        /// </summary>
        /// <exception cref="MissingPlaceholderValuesException">Some placeholders have no property.</exception>
        /// <exception cref="ArgumentException">The type is a dictionary or a single value.</exception>
        public void Validate<T>()
        {
            var type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

            if (IsDictionary(type) || type.IsPrimitive || type == typeof(string) || typeof(IFormattable).IsAssignableFrom(type))
                throw new ArgumentException($"Only object types can be validated, not {type.Name}.", nameof(T));

            // An interface does not list the properties of the interfaces it extends.
            var types = type.IsInterface ? new[] { type }.Concat(type.GetInterfaces()) : new[] { type };

            var properties = new HashSet<string>(
                types.SelectMany(SmartStringExtensions.GetReadableProperties).Select(prop => prop.Name),
                StringComparer.OrdinalIgnoreCase);

            var missing = Placeholders.Where(name => !properties.Contains(name)).ToList();
            if (missing.Count > 0)
                throw new MissingPlaceholderValuesException(missing);
        }

        /// <summary>Same rules as the <c>Fill</c> extension method.</summary>
        public string Fill<T>(T values, CultureInfo? culture = null) =>
            SmartStringExtensions.Fill<T>(_template, values, culture);

        /// <summary>Same rules as the <c>FillStrict</c> extension method.</summary>
        public string FillStrict<T>(T values, CultureInfo? culture = null) =>
            _template.FillStrict(values, culture);

        /// <summary>Same rules as the <c>TryFill</c> extension method.</summary>
        public bool TryFill<T>(T values, out string? result, out IReadOnlyList<string> missing) =>
            _template.TryFill(values, out result, out missing);

        /// <summary>Same rules as the <c>TryFill</c> extension method with a culture.</summary>
        public bool TryFill<T>(T values, CultureInfo? culture, out string? result, out IReadOnlyList<string> missing) =>
            _template.TryFill(values, culture, out result, out missing);

        private static bool IsDictionary(Type type) =>
            typeof(IDictionary).IsAssignableFrom(type) ||
            new[] { type }.Concat(type.GetInterfaces()).Any(candidate =>
                candidate.IsGenericType &&
                (candidate.GetGenericTypeDefinition() == typeof(IDictionary<,>) ||
                 candidate.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>)));
    }
}
