using System.Collections.Generic;

namespace TriviBIM.Addin.Tools.Numbering.Models
{
    public sealed class NumberingSource
    {
        public List<NumberingItem> Items { get; } = new List<NumberingItem>();

        /// <summary>Elements of the same kind that keep their number.</summary>
        public List<NumberingItem> Others { get; } = new List<NumberingItem>();

        public int SkippedUnplaced { get; set; }
        public int SkippedReadOnly { get; set; }
        public int SkippedOwned { get; set; }
        public int Skipped => SkippedUnplaced + SkippedReadOnly + SkippedOwned;
    }
}
