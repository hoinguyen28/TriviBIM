using System;
using System.Collections.Generic;
using System.Linq;
using TriviBIM.Addin.Tools.Numbering.Models;

namespace TriviBIM.Addin.Tools.Numbering.Services
{
    public static class NumberingPlanner
    {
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
