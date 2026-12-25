using Autodesk.Revit.DB;
using TriviBIM.Addin.Tools.Numbering.IServices;
using TriviBIM.Addin.Tools.Numbering.Models;
using TriviBIM.Addin.Tools.Numbering.Utils;
using TriviBIM.Plugin;

namespace TriviBIM.Addin.Tools.Numbering.Targets
{
    internal sealed class RoomTarget : INumberingTarget
    {
        public NumberingTargetInfo Info { get; } = new NumberingTargetInfo("numbering.target.room", hasPosition: true);

        public FilteredElementCollector Filter(FilteredElementCollector collector) =>
            collector.OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType();

        public bool Matches(Element element) => element.IsInCategory(BuiltInCategory.OST_Rooms);

        public bool IsPlaced(Element element) => element.Location != null;

        public string GetName(Element element) =>
            element.get_Parameter(BuiltInParameter.ROOM_NAME)?.AsString() ?? string.Empty;

        public Parameter GetNumberParameter(Element element) => element.get_Parameter(BuiltInParameter.ROOM_NUMBER);

        public long GetGroup(Element element) =>
            RevitCompat.GetIdOrNull(element.get_Parameter(BuiltInParameter.ROOM_PHASE)?.AsElementId()) ?? 0;
    }
}
