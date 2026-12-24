using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using TriviBIM.Plugin.Views.Settings;

namespace TriviBIM.Plugin.Commands
{
    [Transaction(TransactionMode.Manual)]
    public sealed class ShowSettingsLanguageCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            if (App.Instance == null) return Result.Failed;
            App.Instance.ShowOrFocusSettingsWindow(SettingsTab.General);
            App.Instance.FocusSettingsLanguage();
            return Result.Succeeded;
        }
    }
}
