using Autodesk.Revit.DB;
using TriviBIM.Addin.Tools.Numbering.IServices;
using TriviBIM.Addin.Tools.Numbering.Models;
using TriviBIM.Addin.Tools.Numbering.Utils;

namespace TriviBIM.Addin.Tools.Numbering.Targets
{
    internal sealed class DoorTarget : INumberingTarget
    {
        public NumberingTargetInfo Info { get; } = new NumberingTargetInfo("numbering.target.door", hasPosition: true);

        public FilteredElementCollector Filter(FilteredElementCollector collector) =>
            collector.OfCategory(BuiltInCategory.OST_Doors).OfClass(typeof(FamilyInstance));

        public bool Matches(Element element) =>
            element is FamilyInstance && element.IsInCategory(BuiltInCategory.OST_Doors);

        public bool IsPlaced(Element element) => true;

        public string GetName(Element element) => element.Name;

        public Parameter GetNumberParameter(Element element) => element.get_Parameter(BuiltInParameter.ALL_MODEL_MARK);

        public long GetGroup(Element element) => 0;
    }
}
