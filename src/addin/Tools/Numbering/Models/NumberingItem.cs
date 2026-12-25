namespace TriviBIM.Addin.Tools.Numbering.Models
{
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
}
