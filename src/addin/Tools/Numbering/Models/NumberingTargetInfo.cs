namespace TriviBIM.Addin.Tools.Numbering.Models
{
    public sealed class NumberingTargetInfo
    {
        public NumberingTargetInfo(string labelKey, bool hasPosition)
        {
            LabelKey = labelKey;
            HasPosition = hasPosition;
        }

        public string LabelKey { get; }

        /// <summary>False for elements outside the model space: no order by position, not visible in a view.</summary>
        public bool HasPosition { get; }
    }
}
