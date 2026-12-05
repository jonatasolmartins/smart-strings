using System.Collections.Generic;
using System.Globalization;

namespace SmartStrings
{
    /// <summary>
    /// Fills templates with a configured culture.
    /// </summary>
    public interface ISmartFormatter
    {
        string Fill<T>(string template, T values);

        string FillStrict<T>(string template, T values);

        bool TryFill<T>(string template, T values, out string? result, out IReadOnlyList<string> missing);

        string Fill<T>(string template, T values, TemplateEncoder encoder);

        string FillStrict<T>(string template, T values, TemplateEncoder encoder);

        bool TryFill<T>(string template, T values, TemplateEncoder encoder, out string? result, out IReadOnlyList<string> missing);
    }

    /// <summary>
    /// Immutable <see cref="ISmartFormatter"/>. Without a culture, the thread culture of each call is used.
    /// </summary>
    public sealed class SmartFormatter : ISmartFormatter
    {
        private readonly CultureInfo? _culture;

        public SmartFormatter(CultureInfo? culture = null)
        {
            _culture = culture;
        }

        public string Fill<T>(string template, T values) => SmartStringExtensions.Fill<T>(template, values, _culture);

        public string FillStrict<T>(string template, T values) => template.FillStrict(values, _culture);

        public bool TryFill<T>(string template, T values, out string? result, out IReadOnlyList<string> missing) =>
            template.TryFill(values, _culture, out result, out missing);

        public string Fill<T>(string template, T values, TemplateEncoder encoder) =>
            template.Fill(values, _culture, encoder);

        public string FillStrict<T>(string template, T values, TemplateEncoder encoder) =>
            template.FillStrict(values, _culture, encoder);

        public bool TryFill<T>(string template, T values, TemplateEncoder encoder, out string? result, out IReadOnlyList<string> missing) =>
            template.TryFill(values, _culture, encoder, out result, out missing);
    }

    /// <summary>
    /// Settings for the formatter registered in dependency injection.
    /// </summary>
    public class SmartFormatterOptions
    {
        public CultureInfo? DefaultCulture { get; set; }
    }
}
