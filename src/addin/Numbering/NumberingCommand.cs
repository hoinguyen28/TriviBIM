using System.Windows.Interop;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace TriviBIM.Addin.Numbering
{
    [Transaction(TransactionMode.Manual)]
    public sealed class NumberingCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            var service = new NumberingService(commandData.Application.ActiveUIDocument);
            var selected = service.SelectedTarget();
            NumberingViewModel viewModel = null;
            viewModel = new NumberingViewModel(
                selected ?? NumberingTarget.Room,
                selected == null ? NumberingScope.ActiveView : NumberingScope.Selection,
                service.Load,
                plan => service.Apply(viewModel.Target.Value, plan));

            var window = new NumberingWindow(viewModel);
            new WindowInteropHelper(window).Owner = commandData.Application.MainWindowHandle;
            return window.ShowDialog() == true ? Result.Succeeded : Result.Cancelled;
        }
    }
}
