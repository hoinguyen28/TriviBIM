using Autodesk.Revit.DB;
using TriviBIM.Addin.Tools.Numbering.IServices;
using TriviBIM.Addin.Tools.Numbering.Models;
using TriviBIM.Plugin;

namespace TriviBIM.Addin.Tools.Numbering.Targets
{
    internal sealed class SheetTarget : INumberingTarget
    {
        public NumberingTargetInfo Info { get; } = new NumberingTargetInfo("numbering.target.sheet", hasPosition: false);

        public FilteredElementCollector Filter(FilteredElementCollector collector) => collector.OfClass(typeof(ViewSheet));

        public bool Matches(Element element) => element is ViewSheet;

        public bool IsPlaced(Element element) => true;

        public string GetName(Element element) => element.Name;

        public Parameter GetNumberParameter(Element element) => element.get_Parameter(BuiltInParameter.SHEET_NUMBER);

        public long GetGroup(Element element)
        {
#if REVIT2025 || REVIT2026 || REVIT2027_OR_GREATER
            return RevitCompat.GetId(((ViewSheet)element).SheetCollectionId);
#else
            return 0;
#endif
        }
    }
}
