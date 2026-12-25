using System;
using System.Collections.Generic;
using System.Linq;
using TriviBIM.Addin.Tools.Numbering.Models;
using TriviBIM.Addin.Tools.Numbering.Utils;

namespace TriviBIM.Addin.Tools.Numbering.Services
{
    public static class NumberingSorter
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
                .ThenBy(i => i.Number, NaturalStringComparer.Instance)
                .ThenBy(i => i.Id)
                .ToList();
    }
}
