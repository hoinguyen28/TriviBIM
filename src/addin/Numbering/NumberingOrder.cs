using System;
using System.Collections.Generic;
using System.Linq;

namespace TriviBIM.Addin.Numbering
{
    public static class NumberingOrder
    {
        public static List<NumberingItem> Sort(IEnumerable<NumberingItem> items, NumberingSort sort, double rowTolerance) =>
            sort == NumberingSort.Position ? ByPosition(items, rowTolerance) : ByNumber(items);

        private static List<NumberingItem> ByPosition(IEnumerable<NumberingItem> items, double rowTolerance)
        {
            var result = new List<NumberingItem>();
            foreach (var level in items.GroupBy(i => Math.Round(i.Elevation, 6)).OrderBy(g => g.Key))
            {
                var row = new List<NumberingItem>();
                foreach (var item in level.OrderByDescending(i => i.Y).ThenBy(i => i.X).ThenBy(i => i.Id))
                {
                    // Measured from the row's top item: chaining neighbours would merge a slanted run into one row.
                    if (row.Count > 0 && row[0].Y - item.Y > rowTolerance)
                    {
                        result.AddRange(LeftToRight(row));
                        row.Clear();
                    }
                    row.Add(item);
                }
                result.AddRange(LeftToRight(row));
            }
            return result;
        }

        private static IEnumerable<NumberingItem> LeftToRight(IEnumerable<NumberingItem> row) =>
            row.OrderBy(i => i.X).ThenByDescending(i => i.Y).ThenBy(i => i.Id).ToList();

        private static List<NumberingItem> ByNumber(IEnumerable<NumberingItem> items) =>
            items.OrderBy(i => string.IsNullOrEmpty(i.Number))
                .ThenBy(i => i.Number, Comparer<string>.Create(CompareNatural))
                .ThenBy(i => i.Id)
                .ToList();

        public static int CompareNatural(string left, string right)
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
