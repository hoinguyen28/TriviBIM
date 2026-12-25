using System.Windows.Interop;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using TriviBIM.Addin.Tools.Numbering.Services;
using TriviBIM.Addin.Tools.Numbering.ViewModels;
using TriviBIM.Addin.Tools.Numbering.Views;

namespace TriviBIM.Addin.Tools.Numbering
{
    [Transaction(TransactionMode.Manual)]
    public sealed class NumberingCmd : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            var application = commandData.Application;
            var viewModel = new NumberingViewModel(new NumberingService(application.ActiveUIDocument));
            var view = new NumberingView(viewModel);
            new WindowInteropHelper(view).Owner = application.MainWindowHandle;
            return view.ShowDialog() == true ? Result.Succeeded : Result.Cancelled;
        }
    }
}
