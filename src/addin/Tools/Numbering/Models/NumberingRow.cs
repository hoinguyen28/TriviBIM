using System;

namespace TriviBIM.Addin.Tools.Numbering.Models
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
}
