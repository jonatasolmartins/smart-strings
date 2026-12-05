using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SmartStrings
{
    /// <summary>
    /// A template parsed once and reused. Instances are immutable and safe for concurrent use.
    /// </summary>
    public sealed class SmartTemplate
    {
        private readonly string _template;

        private readonly TemplateSegment[] _placeholders;

        private SmartTemplate(string template)
        {
            _template = template;
            _placeholders = TemplateParser.Parse(template).Where(segment => segment.Name != null).ToArray();

            var names = _placeholders
                .Select(segment => segment.Name!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            Placeholders = Array.AsReadOnly(names);
        }

        /// <summary>
        /// Placeholder names in order of appearance, without repetitions (ignoring case).
        /// </summary>
        public IReadOnlyList<string> Placeholders { get; }

        /// <exception cref="ArgumentNullException">The template is null.</exception>
        /// <exception cref="FormatException">A placeholder is malformed.</exception>
        public static SmartTemplate Parse(string template) =>
            new SmartTemplate(template ?? throw new ArgumentNullException(nameof(template)));

        /// <summary>
        /// Checks that <typeparamref name="T"/> has a property for every placeholder. Values are not checked.
        /// </summary>
        /// <exception cref="MissingPlaceholderValuesException">Some placeholders have no property.</exception>
        /// <exception cref="ArgumentException">The type is a dictionary or a single value.</exception>
        /// <exception cref="FormatException">A format is used on a property that cannot be formatted.</exception>
        public void Validate<T>()
        {
            var type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

            if (IsDictionary(type) || type.IsPrimitive || type == typeof(string) || typeof(IFormattable).IsAssignableFrom(type))
                throw new ArgumentException($"Only object types can be validated, not {type.Name}.", nameof(T));

            // An interface does not list the properties of the interfaces it extends.
            var types = type.IsInterface ? new[] { type }.Concat(type.GetInterfaces()) : new[] { type };

            var properties = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in types.SelectMany(SmartStringExtensions.GetReadableProperties))
            {
                properties[prop.Name] = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
            }

            var missing = Placeholders.Where(name => !properties.ContainsKey(name)).ToList();
            if (missing.Count > 0)
                throw new MissingPlaceholderValuesException(missing);

            foreach (var placeholder in _placeholders.Where(segment => segment.Format != null))
            {
                // Only sealed and value types are certain: a value of another declared type may be formattable.
                var declared = properties[placeholder.Name!];
                if ((declared.IsSealed || declared.IsValueType) && !typeof(IFormattable).IsAssignableFrom(declared))
                    throw TemplateParser.FormatNotSupported(placeholder.Name!, placeholder.Format!);
            }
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
