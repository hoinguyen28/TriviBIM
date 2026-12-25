using System.Collections.Generic;

namespace TriviBIM.Addin.Numbering
{
    public enum NumberingTarget { Room, Door, Sheet }

    public enum NumberingScope { Selection, ActiveView, Model }

    public enum NumberingSort { Position, CurrentNumber }

    public sealed class NumberingItem
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Number { get; set; } = string.Empty;

        /// <summary>Numbers must be unique only within one group: a room's phase or a sheet's collection.</summary>
        public long Group { get; set; }

        public double Elevation { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
    }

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
