namespace TriviBIM.Addin.Common
{
    /// <summary>One choice of a list, with the text the user sees.</summary>
    public sealed class OptionItem<T>
    {
        public OptionItem(T value, string label)
        {
            Value = value;
            Label = label;
        }

        public T Value { get; }
        public string Label { get; }
    }
}
