using System;
using System.Collections.Generic;
using System.Linq;

namespace TriviBIM.Addin.Numbering
{
    public sealed class NumberingRow
    {
        public NumberingRow(NumberingItem item, string newNumber, bool conflict)
        {
            Item = item;
            NewNumber = newNumber;
            Conflict = conflict;
        }

        public NumberingItem Item { get; }
        public string Name => Item.Name;
        public string OldNumber => Item.Number;
        public string NewNumber { get; }
        public bool Conflict { get; }
        public bool Changed => !string.Equals(OldNumber, NewNumber, StringComparison.Ordinal);
    }

    public sealed class NumberingPlan
    {
        private NumberingPlan(List<NumberingRow> rows)
        {
            Rows = rows;
            Changes = rows.Where(r => r.Changed).ToList();
            ConflictCount = rows.Count(r => r.Conflict);
        }

        public IReadOnlyList<NumberingRow> Rows { get; }
        public IReadOnlyList<NumberingRow> Changes { get; }
        public int ConflictCount { get; }
        public bool CanApply => Changes.Count > 0 && ConflictCount == 0;

        /// <summary>A rule never repeats a number, so only elements that keep their number can conflict.</summary>
        public static NumberingPlan Create(IEnumerable<NumberingItem> ordered, NumberingRule rule, IEnumerable<NumberingItem> others)
        {
            var taken = new HashSet<string>(others.Select(o => Key(o.Group, o.Number)), StringComparer.OrdinalIgnoreCase);
            return new NumberingPlan(ordered.Select((item, index) =>
            {
                var number = rule.Format(index);
                return new NumberingRow(item, number, taken.Contains(Key(item.Group, number)));
            }).ToList());
        }

        private static string Key(long group, string number) => group + "|" + number;
    }
}
