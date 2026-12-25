using Autodesk.Revit.DB;
using TriviBIM.Addin.Tools.Numbering.Models;

namespace TriviBIM.Addin.Tools.Numbering.IServices
{
    /// <summary>
    /// Everything that differs between kinds of numbered elements. A new kind is a new implementation
    /// listed in <see cref="Targets.NumberingTargets"/>.
    /// </summary>
    internal interface INumberingTarget
    {
        NumberingTargetInfo Info { get; }
        FilteredElementCollector Filter(FilteredElementCollector collector);
        bool Matches(Element element);
        bool IsPlaced(Element element);
        string GetName(Element element);
        Parameter GetNumberParameter(Element element);

        /// <summary>Numbers must be unique only within one group.</summary>
        long GetGroup(Element element);
    }
}
