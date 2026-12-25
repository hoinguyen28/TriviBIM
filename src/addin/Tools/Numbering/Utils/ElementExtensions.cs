using Autodesk.Revit.DB;
using TriviBIM.Plugin;

namespace TriviBIM.Addin.Tools.Numbering.Utils
{
    internal static class ElementExtensions
    {
        public static bool IsInCategory(this Element element, BuiltInCategory category) =>
            element?.Category != null && RevitCompat.GetId(element.Category.Id) == (long)category;

        public static XYZ GetPoint(this Element element)
        {
            if (element.Location is LocationPoint location) return location.Point;
            var box = element.get_BoundingBox(null);
            return box == null ? XYZ.Zero : (box.Min + box.Max) / 2;
        }
    }
}
