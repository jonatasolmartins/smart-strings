using System;
using System.Collections.Generic;

namespace SmartStrings
{
    /// <summary>
    /// Thrown by strict filling when one or more placeholders have no value.
    /// </summary>
    public class MissingPlaceholderValuesException : Exception
    {
        public MissingPlaceholderValuesException(IReadOnlyList<string> missingKeys)
            : base("No value for placeholder(s): " + string.Join(", ", missingKeys))
        {
            MissingKeys = missingKeys;
        }

        /// <summary>
        /// The placeholder names without a value, in order of appearance and without repetitions.
        /// </summary>
        public IReadOnlyList<string> MissingKeys { get; }
    }
}
