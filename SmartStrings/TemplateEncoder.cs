using System;
using System.Net;

namespace SmartStrings
{
    /// <summary>
    /// Encodes placeholder values for the place where the text will be used.
    /// Template text and fallbacks are not encoded.
    /// </summary>
    public sealed class TemplateEncoder
    {
        private readonly Func<string, string> _encode;

        public TemplateEncoder(Func<string, string> encode)
        {
            _encode = encode ?? throw new ArgumentNullException(nameof(encode));
        }

        public string Encode(string value) => _encode(value);
    }

    /// <summary>
    /// Built-in encoders.
    /// </summary>
    public static class Encoders
    {
        /// <summary>For one URL component, such as a query value or a path segment.</summary>
        public static TemplateEncoder Url { get; } = new TemplateEncoder(Uri.EscapeDataString);

        /// <summary>For HTML text and quoted attribute values.</summary>
        public static TemplateEncoder Html { get; } = new TemplateEncoder(value => WebUtility.HtmlEncode(value));
    }
}
