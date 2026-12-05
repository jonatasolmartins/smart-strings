using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace SmartStrings
{
    /// <summary>
    /// Follows placeholder paths such as <c>User.Name</c> through properties and dictionaries.
    /// </summary>
    internal static class PathResolver
    {
        /// <summary>
        /// Resolves a path against a root source. A root key equal to the whole path wins.
        /// When a value in the path is null, the declared type still tells whether the rest of the path exists.
        /// </summary>
        public static (bool Known, object? Value) Resolve(
            string path, Func<string, (bool Known, object? Value, Type? Declared)> root)
        {
            var whole = root(path);
            if (whole.Known || path.IndexOf('.') < 0)
                return (whole.Known, whole.Value);

            var parts = path.Split('.');
            var (known, value, declared) = root(parts[0]);

            for (var i = 1; known && i < parts.Length; i++)
            {
                if (value == null)
                    return (declared == null || TryGetDeclaredType(declared, parts.Skip(i), out _), null);

                var entries = SmartStringExtensions.AsDictionaryEntries(value);
                if (entries != null)
                {
                    (known, value) = entries(parts[i]);
                    declared = null;
                }
                else if (GetProperties(value.GetType()).TryGetValue(parts[i], out var property))
                {
                    declared = property.PropertyType;
                    value = property.GetValue(value);
                }
                else
                {
                    return (false, null);
                }
            }

            return (known, value);
        }

        /// <summary>
        /// Whether the path exists on the type. <paramref name="declared"/> is the type at the end of the path,
        /// or null when it passes through <c>object</c> or a dictionary, whose members are only known at run time.
        /// </summary>
        public static bool TryGetDeclaredType(Type type, IEnumerable<string> parts, out Type? declared)
        {
            declared = null;

            foreach (var part in parts)
            {
                type = Nullable.GetUnderlyingType(type) ?? type;
                if (type == typeof(object) || IsDictionary(type)) return true;
                if (!GetProperties(type).TryGetValue(part, out var property)) return false;
                type = property.PropertyType;
            }

            declared = Nullable.GetUnderlyingType(type) ?? type;
            return true;
        }

        /// <summary>
        /// Readable properties by name, ignoring case.
        /// </summary>
        public static Dictionary<string, PropertyInfo> GetProperties(Type type)
        {
            // An interface does not list the properties of the interfaces it extends.
            var types = type.IsInterface ? new[] { type }.Concat(type.GetInterfaces()) : new[] { type };

            var properties = new Dictionary<string, PropertyInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in types.SelectMany(SmartStringExtensions.GetReadableProperties))
            {
                properties[property.Name] = property;
            }

            return properties;
        }

        public static bool IsDictionary(Type type) =>
            typeof(IDictionary).IsAssignableFrom(type) ||
            new[] { type }.Concat(type.GetInterfaces()).Any(candidate =>
                candidate.IsGenericType &&
                (candidate.GetGenericTypeDefinition() == typeof(IDictionary<,>) ||
                 candidate.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>)));
    }
}
