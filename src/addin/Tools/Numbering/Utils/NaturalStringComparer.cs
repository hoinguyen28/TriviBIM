using System.Collections.Generic;

namespace TriviBIM.Addin.Tools.Numbering.Utils
{
    /// <summary>Compares digit runs by value, so "A-2" comes before "A-10".</summary>
    public sealed class NaturalStringComparer : Comparer<string>
    {
        public static readonly NaturalStringComparer Instance = new NaturalStringComparer();

        public override int Compare(string left, string right)
        {
            left = left ?? string.Empty;
            right = right ?? string.Empty;
            int a = 0, b = 0;
            while (a < left.Length && b < right.Length)
            {
                if (IsDigit(left[a]) && IsDigit(right[b]))
                {
                    var leftDigits = TakeDigits(left, ref a);
                    var rightDigits = TakeDigits(right, ref b);
                    var byLength = leftDigits.Length.CompareTo(rightDigits.Length);
                    if (byLength != 0) return byLength;
                    var byValue = string.CompareOrdinal(leftDigits, rightDigits);
                    if (byValue != 0) return byValue;
                    continue;
                }

                var byChar = char.ToUpperInvariant(left[a]).CompareTo(char.ToUpperInvariant(right[b]));
                if (byChar != 0) return byChar;
                a++;
                b++;
            }
            return (left.Length - a).CompareTo(right.Length - b);
        }

        private static bool IsDigit(char c) => c >= '0' && c <= '9';

        private static string TakeDigits(string text, ref int index)
        {
            var start = index;
            while (index < text.Length && IsDigit(text[index])) index++;
            return text.Substring(start, index - start).TrimStart('0');
        }
    }
}
