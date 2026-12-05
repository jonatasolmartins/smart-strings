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
        private TemplateSegment(string text, string? name, string? format, string? fallback)
        {
            Text = text;
            Name = name;
            Format = format;
            Fallback = fallback;
        }

        /// <summary>The literal text, or the placeholder as written.</summary>
        public string Text { get; }
        public string? Name { get; }
        public string? Format { get; }
        public string? Fallback { get; }

        public static TemplateSegment Literal(string text) => new TemplateSegment(text, null, null, null);

        public static TemplateSegment Placeholder(string text, string name, string? format, string? fallback) =>
            new TemplateSegment(text, name, format, fallback);
    }

    /// <summary>
    /// Reads templates. Braces form a placeholder only when a name is attached to the opening brace:
    /// <c>{name}</c>, <c>{name:format}</c>, <c>{name??fallback}</c> or <c>{name:format??fallback}</c>.
    /// <c>{{name}}</c> writes the text <c>{name}</c>. Other braces are ordinary text.
    /// </summary>
    internal static class TemplateParser
    {
        private static readonly Regex SpacedNameRegex = new Regex(@"\G\{[ \t]+(\w+)[ \t]*\}", RegexOptions.Compiled);
        private static readonly Regex ContentRegex = new Regex(
            @"\A(?<name>\w+)(?::(?<format>.*?))?(?:\?\?(?<fallback>.*))?\z",
            RegexOptions.Compiled | RegexOptions.Singleline);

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
                        // Escaped placeholder: {{name}} is written as {name}.
                        var end = template.IndexOf("}}", i + 2, StringComparison.Ordinal);
                        var content = end < 0 ? null : template.Substring(i + 2, end - i - 2);
                        if (content == null || !IsValidContent(content))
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
        public static string Render(string template, Func<string, object?> lookup, CultureInfo culture)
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
                if (value == null)
                    result.Append(segment.Fallback);
                else if (segment.Format == null)
                    result.Append(value.ToString());
                else if (value is IFormattable formattable)
                    result.Append(formattable.ToString(segment.Format, culture));
                else
                    throw FormatNotSupported(segment.Name, segment.Format);
            }

            return result.ToString();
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
