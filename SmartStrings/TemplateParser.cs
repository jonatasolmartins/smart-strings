using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SmartStrings
{
    /// <summary>
    /// A piece of a parsed template: literal text, or a placeholder when <see cref="Name"/> is set.
    /// </summary>
    internal sealed class TemplateSegment
    {
        private TemplateSegment(string text, string? name, int alignment, string? format, string? fallback)
        {
            Text = text;
            Name = name;
            Alignment = alignment;
            Format = format;
            Fallback = fallback;
        }

        /// <summary>The literal text, or the placeholder as written.</summary>
        public string Text { get; }
        public string? Name { get; }

        /// <summary>Minimum width, as in C#: positive aligns right, negative aligns left.</summary>
        public int Alignment { get; }
        public string? Format { get; }
        public string? Fallback { get; }

        public static TemplateSegment Literal(string text) => new TemplateSegment(text, null, 0, null, null);

        public static TemplateSegment Placeholder(string text, string name, int alignment, string? format, string? fallback) =>
            new TemplateSegment(text, name, alignment, format, fallback);
    }

    /// <summary>
    /// Reads templates. Braces form a placeholder only when a name is attached to the opening brace:
    /// <c>{name,alignment:format??fallback}</c>, where only the name is required and may be a path such as
    /// <c>User.Name</c>.
    /// <c>{{name}}</c> writes the text <c>{name}</c>, whatever follows the name. Other braces are ordinary text.
    /// </summary>
    internal static class TemplateParser
    {
        // Templates may come from outside the code; this keeps padding from creating huge strings.
        private const int MaxAlignment = 9999;

        private static readonly Regex SpacedNameRegex = new Regex(@"\G\{[ \t]+(\w+)[ \t]*\}", RegexOptions.Compiled);
        private static readonly Regex ContentRegex = new Regex(
            @"\A(?<name>\w+(?:\.\w+)*)(?:[ \t]*,[ \t]*(?<alignment>-?\d+))?(?::(?<format>.*?))?(?:\?\?(?<fallback>.*))?\z",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly char[] BracesAndLineBreaks = { '{', '}', '\r', '\n' };

        /// <exception cref="FormatException">A placeholder is malformed.</exception>
        public static List<TemplateSegment> Parse(string template)
        {
            var segments = new List<TemplateSegment>();
            var literal = new StringBuilder();
            var i = 0;

            void Flush()
            {
                if (literal.Length == 0) return;
                segments.Add(TemplateSegment.Literal(literal.ToString()));
                literal.Clear();
            }

            while (i < template.Length)
            {
                if (template[i] != '{')
                {
                    literal.Append(template[i++]);
                }
                else if (IsAt(template, i + 1, '{'))
                {
                    if (IsNameAt(template, i + 2))
                    {
                        // Escaped text: {{name}} is written as {name}. The content is not validated.
                        var end = template.IndexOf("}}", i + 2, StringComparison.Ordinal);
                        var content = end < 0 ? null : template.Substring(i + 2, end - i - 2);
                        if (content == null || content.IndexOfAny(BracesAndLineBreaks) >= 0)
                            throw Malformed(template, i);

                        literal.Append('{').Append(content).Append('}');
                        i = end + 2;
                    }
                    else
                    {
                        // Keep "{{" together so that "{{ name }}" stays as written.
                        var length = IsAt(template, i + 2, '{') ? 1 : 2;
                        literal.Append('{', length);
                        i += length;
                    }
                }
                else if (IsNameAt(template, i + 1))
                {
                    var end = template.IndexOf('}', i + 1);
                    var content = end < 0 ? null : template.Substring(i + 1, end - i - 1);
                    if (content == null || !IsValidContent(content))
                        throw Malformed(template, i);

                    var match = ContentRegex.Match(content);
                    var format = match.Groups["format"];
                    var fallback = match.Groups["fallback"];

                    Flush();
                    segments.Add(TemplateSegment.Placeholder(
                        template.Substring(i, end - i + 1),
                        match.Groups["name"].Value,
                        ReadAlignment(match.Groups["alignment"]),
                        format.Success && format.Length > 0 ? format.Value : null,
                        fallback.Success ? fallback.Value : null));
                    i = end + 1;
                }
                else
                {
                    var spaced = SpacedNameRegex.Match(template, i);
                    if (spaced.Success)
                        throw new FormatException(
                            $"Spaces are not allowed around a placeholder name: use {{{spaced.Groups[1].Value}}} instead of {spaced.Value}.");

                    literal.Append(template[i++]);
                }
            }

            Flush();
            return segments;
        }

        /// <summary>
        /// Writes the segments, taking each placeholder value from the lookup.
        /// </summary>
        public static string Render(
            string template, Func<string, object?> lookup, CultureInfo culture, TemplateEncoder? encoder = null)
        {
            var result = new StringBuilder();

            foreach (var segment in Parse(template))
            {
                if (segment.Name == null)
                {
                    result.Append(segment.Text);
                    continue;
                }

                var value = lookup(segment.Name);
                var text = ValueText(segment, value, culture);

                // Only values are encoded: the fallback is part of the template.
                if (value != null && encoder != null)
                    text = encoder.Encode(text);

                result.Append(segment.Alignment < 0 ? text.PadRight(-segment.Alignment) : text.PadLeft(segment.Alignment));
            }

            return result.ToString();
        }

        private static int ReadAlignment(Group group)
        {
            if (!group.Success) return 0;

            if (int.TryParse(group.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var alignment) &&
                alignment >= -MaxAlignment && alignment <= MaxAlignment)
                return alignment;

            throw new FormatException($"Alignment {group.Value} is out of range: use -{MaxAlignment} to {MaxAlignment}.");
        }

        private static string ValueText(TemplateSegment segment, object? value, CultureInfo culture)
        {
            if (value == null) return segment.Fallback ?? string.Empty;
            // The culture applies to every formattable value, with or without a format.
            if (value is IFormattable formattable) return formattable.ToString(segment.Format, culture);
            if (segment.Format == null) return value.ToString() ?? string.Empty;

            throw FormatNotSupported(segment.Name!, segment.Format);
        }

        public static FormatException FormatNotSupported(string name, string format) =>
            new FormatException(
                $"Placeholder '{name}' has the format '{format}', but its value cannot be formatted. " +
                $"For a fallback, use {{{name}??{format}}}.");

        private static bool IsAt(string text, int index, char expected) => index < text.Length && text[index] == expected;

        private static bool IsNameAt(string text, int index) =>
            index < text.Length && (char.IsLetterOrDigit(text[index]) || text[index] == '_');

        private static bool IsValidContent(string content) => content.IndexOf('{') < 0 && ContentRegex.IsMatch(content);

        private static FormatException Malformed(string template, int index) =>
            new FormatException(
                $"Malformed placeholder at position {index}: '{template.Substring(index, Math.Min(20, template.Length - index))}'.");
    }
}
