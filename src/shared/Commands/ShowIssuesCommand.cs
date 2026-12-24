using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace TriviBIM.Plugin.Commands
{
    [Transaction(TransactionMode.Manual)]
    public sealed class ShowIssuesCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            if (App.Instance == null) return Result.Failed;
            App.Instance.ShowIssues();
            return Result.Succeeded;
        }
    }
}
