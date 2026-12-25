using System.Globalization;

namespace TriviBIM.Addin.Tools.Numbering.Models
{
    public sealed class NumberingRule
    {
        public NumberingRule(string prefix, int start, int step, int digits, string suffix)
        {
            Prefix = prefix ?? string.Empty;
            Start = start;
            Step = step;
            Digits = digits;
            Suffix = suffix ?? string.Empty;
        }

        public string Prefix { get; }
        public int Start { get; }
        public int Step { get; }
        public int Digits { get; }
        public string Suffix { get; }

        public string Format(int index) =>
            Prefix + (Start + (long)index * Step).ToString("D" + Digits, CultureInfo.InvariantCulture) + Suffix;

        /// <summary>Returns null when a field is not a usable whole number.</summary>
        public static NumberingRule TryCreate(string prefix, string start, string step, string digits, string suffix)
        {
            if (!TryParse(start, 0, int.MaxValue, out var startValue) ||
                !TryParse(step, 1, int.MaxValue, out var stepValue) ||
                !TryParse(digits, 1, 9, out var digitsValue))
                return null;
            return new NumberingRule(prefix?.Trim(), startValue, stepValue, digitsValue, suffix?.Trim());
        }

        private static bool TryParse(string text, int min, int max, out int value) =>
            int.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value) &&
            value >= min && value <= max;
    }
}
