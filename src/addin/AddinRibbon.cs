using Autodesk.Revit.UI;
using TriviBIM.Addin.Tools.Numbering;
using TriviBIM.Plugin.Localization;
using TriviBIM.Plugin.Views;

namespace TriviBIM.Addin
{
    /// <summary>Buttons for tools a Revit user runs directly, separate from the MCP gateway buttons.</summary>
    internal static class AddinRibbon
    {
        private static PushButton _numbering;

        public static void Create(RibbonPanel panel)
        {
            var command = typeof(NumberingCmd);
            _numbering = panel.AddItem(new PushButtonData("AddinNumbering", L.T("ribbon.numbering.text"),
                command.Assembly.Location, command.FullName)
            {
                LargeImage = ReportAssets.Bitmap(ReportAssets.Numbering, 32),
                Image = ReportAssets.Bitmap(ReportAssets.Numbering, 16),
                ToolTip = L.T("ribbon.numbering.tooltip")
            }) as PushButton;
        }

        public static void RefreshText()
        {
            _numbering.ItemText = L.T("ribbon.numbering.text");
            _numbering.ToolTip = L.T("ribbon.numbering.tooltip");
        }
    }
}
