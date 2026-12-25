using System;
using System.Windows.Markup;
using TriviBIM.Plugin.Localization;

namespace TriviBIM.Addin.Common
{
    /// <summary>Translated text in XAML: <c>{common:Loc numbering.title}</c>.</summary>
    [MarkupExtensionReturnType(typeof(string))]
    public sealed class LocExtension : MarkupExtension
    {
        public LocExtension(string key) => Key = key;

        [ConstructorArgument("key")]
        public string Key { get; set; }

        public override object ProvideValue(IServiceProvider serviceProvider) => L.T(Key);
    }
}
