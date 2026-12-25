using System.Collections.Generic;
using System.Linq;

namespace TriviBIM.Addin.Tools.Numbering.Models
{
    public sealed class NumberingPlan
    {
        public NumberingPlan(IReadOnlyList<NumberingRow> rows)
        {
            Rows = rows;
            Changes = rows.Where(r => r.Changed).ToList();
            ConflictCount = rows.Count(r => r.Conflict);
        }

        public IReadOnlyList<NumberingRow> Rows { get; }
        public IReadOnlyList<NumberingRow> Changes { get; }
        public int ConflictCount { get; }
        public bool CanApply => Changes.Count > 0 && ConflictCount == 0;
    }
}
