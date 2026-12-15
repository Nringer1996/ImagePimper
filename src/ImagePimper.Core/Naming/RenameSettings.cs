using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ImagePimper.Core.Naming
{
    public enum CaseMode { Unchanged, Upper, Lower }

    public enum DateSource { ProcessingTime, FileModified, CaptureDate }

    /// <summary>
    /// File name pattern with the tokens [N] (old name), [YMD] (date), [hms] (time) and [C] (counter).
    /// </summary>
    public sealed class RenameSettings
    {
        public string Pattern { get; set; } = "[N]_[C]";
        public int CounterStart { get; set; } = 1;
        public int CounterStep { get; set; } = 1;
        public int CounterDigits { get; set; } = 3;
        public CaseMode Case { get; set; } = CaseMode.Unchanged;
        public DateSource DateSource { get; set; } = DateSource.ProcessingTime;

        private static readonly Regex TokenRegex = new Regex(@"\[(N|YMD|hms|C)\]", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>Builds the new file name without extension.</summary>
        /// <param name="originalName">Old file name without extension.</param>
        /// <param name="timestamp">Date/time for [YMD] and [hms].</param>
        /// <param name="index">Zero based position in the batch (for the counter).</param>
        public string BuildName(string originalName, DateTime timestamp, int index)
        {
            long counter = CounterStart + (long)index * CounterStep;
            string result = TokenRegex.Replace(Pattern ?? string.Empty, m =>
            {
                switch (m.Groups[1].Value.ToUpperInvariant())
                {
                    case "N": return originalName;
                    case "YMD": return timestamp.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                    case "HMS": return timestamp.ToString("HHmmss", CultureInfo.InvariantCulture);
                    case "C":
                        string digits = Math.Abs(counter).ToString(new string('0', Math.Max(1, CounterDigits)), CultureInfo.InvariantCulture);
                        return counter < 0 ? "-" + digits : digits;
                    default: return m.Value;
                }
            });
            result = Sanitize(result);
            if (string.IsNullOrWhiteSpace(result)) result = originalName;
            return ApplyCase(result, Case);
        }

        public static string ApplyCase(string text, CaseMode mode)
        {
            switch (mode)
            {
                case CaseMode.Upper: return text.ToUpperInvariant();
                case CaseMode.Lower: return text.ToLowerInvariant();
                default: return text;
            }
        }

        public static string Sanitize(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            return new string(name.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray()).Trim();
        }
    }
}
