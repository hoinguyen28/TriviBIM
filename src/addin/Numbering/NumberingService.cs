using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using TriviBIM.Plugin;
using TriviBIM.Plugin.Localization;

namespace TriviBIM.Addin.Numbering
{
    internal sealed class NumberingService
    {
        private readonly UIDocument _uiDocument;
        private readonly Document _document;

        public NumberingService(UIDocument uiDocument)
        {
            _uiDocument = uiDocument;
            _document = uiDocument.Document;
        }

        public NumberingTarget? SelectedTarget()
        {
            var selected = _uiDocument.Selection.GetElementIds().Select(_document.GetElement).ToList();
            foreach (NumberingTarget target in Enum.GetValues(typeof(NumberingTarget)))
                if (selected.Any(e => IsTarget(e, target)))
                    return target;
            return null;
        }

        public NumberingSource Load(NumberingTarget target, NumberingScope scope)
        {
            var source = new NumberingSource();
            var inScope = IdsInScope(target, scope);
            var plan = _document.ActiveView as ViewPlan;
            var right = plan?.RightDirection ?? XYZ.BasisX;
            var up = plan?.UpDirection ?? XYZ.BasisY;

            foreach (var element in Collect(new FilteredElementCollector(_document), target))
            {
                var parameter = NumberParameter(element, target);
                var item = new NumberingItem
                {
                    Id = RevitCompat.GetId(element.Id),
                    Name = target == NumberingTarget.Room
                        ? element.get_Parameter(BuiltInParameter.ROOM_NAME)?.AsString() ?? string.Empty
                        : element.Name,
                    Number = parameter?.AsString() ?? string.Empty,
                    Group = GroupOf(element, target)
                };

                if (!inScope.Contains(element.Id) || IsSkipped(element, target, parameter, source))
                {
                    source.Others.Add(item);
                    continue;
                }

                if (target != NumberingTarget.Sheet)
                {
                    var point = PointOf(element);
                    item.X = point.DotProduct(right);
                    item.Y = point.DotProduct(up);
                    item.Elevation = (_document.GetElement(element.LevelId) as Level)?.Elevation ?? 0;
                }
                source.Items.Add(item);
            }
            return source;
        }

        public string Apply(NumberingTarget target, NumberingPlan plan)
        {
            try
            {
                using (var transaction = new Transaction(_document, "TriviBIM: " + L.T("numbering.title")))
                {
                    transaction.Start();
                    // Temporary numbers first, so swapped numbers never collide halfway.
                    foreach (var row in plan.Changes)
                        SetNumber(row, target, "TEMP_" + Guid.NewGuid().ToString("N"));
                    foreach (var row in plan.Changes)
                        SetNumber(row, target, row.NewNumber);
                    var status = transaction.Commit();
                    return status == TransactionStatus.Committed ? null : status.ToString();
                }
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException ex)
            {
                return ex.Message;
            }
            catch (InvalidOperationException ex)
            {
                return ex.Message;
            }
        }

        private void SetNumber(NumberingRow row, NumberingTarget target, string number)
        {
            var element = _document.GetElement(RevitCompat.ToElementId(row.Item.Id));
            if (!NumberParameter(element, target).Set(number))
                throw new InvalidOperationException(row.Name + " (" + row.Item.Id + ")");
        }

        private HashSet<ElementId> IdsInScope(NumberingTarget target, NumberingScope scope)
        {
            if (scope == NumberingScope.Selection)
                return new HashSet<ElementId>(_uiDocument.Selection.GetElementIds());
            if (scope == NumberingScope.Model)
                return new HashSet<ElementId>(Collect(new FilteredElementCollector(_document), target).Select(e => e.Id));

            var viewId = _document.ActiveView.Id;
            return FilteredElementCollector.IsViewValidForElementIteration(_document, viewId)
                ? new HashSet<ElementId>(Collect(new FilteredElementCollector(_document, viewId), target).Select(e => e.Id))
                : new HashSet<ElementId>();
        }

        private static IEnumerable<Element> Collect(FilteredElementCollector collector, NumberingTarget target)
        {
            switch (target)
            {
                case NumberingTarget.Room:
                    return collector.OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType();
                case NumberingTarget.Door:
                    return collector.OfCategory(BuiltInCategory.OST_Doors).OfClass(typeof(FamilyInstance));
                default:
                    return collector.OfClass(typeof(ViewSheet));
            }
        }

        private static bool IsTarget(Element element, NumberingTarget target)
        {
            if (target == NumberingTarget.Sheet) return element is ViewSheet;
            if (element?.Category == null) return false;
            var category = (BuiltInCategory)RevitCompat.GetId(element.Category.Id);
            return target == NumberingTarget.Room
                ? category == BuiltInCategory.OST_Rooms
                : category == BuiltInCategory.OST_Doors && element is FamilyInstance;
        }

        private bool IsSkipped(Element element, NumberingTarget target, Parameter parameter, NumberingSource source)
        {
            if (target == NumberingTarget.Room && element.Location == null)
            {
                source.SkippedUnplaced++;
                return true;
            }
            if (parameter == null || parameter.IsReadOnly)
            {
                source.SkippedReadOnly++;
                return true;
            }
            if (_document.IsWorkshared &&
                WorksharingUtils.GetCheckoutStatus(_document, element.Id) == CheckoutStatus.OwnedByOtherUser)
            {
                source.SkippedOwned++;
                return true;
            }
            return false;
        }

        private static Parameter NumberParameter(Element element, NumberingTarget target)
        {
            switch (target)
            {
                case NumberingTarget.Room: return element.get_Parameter(BuiltInParameter.ROOM_NUMBER);
                case NumberingTarget.Door: return element.get_Parameter(BuiltInParameter.ALL_MODEL_MARK);
                default: return element.get_Parameter(BuiltInParameter.SHEET_NUMBER);
            }
        }

        private static long GroupOf(Element element, NumberingTarget target)
        {
            if (target == NumberingTarget.Room)
                return RevitCompat.GetIdOrNull(element.get_Parameter(BuiltInParameter.ROOM_PHASE)?.AsElementId()) ?? 0;
#if REVIT2025 || REVIT2026 || REVIT2027_OR_GREATER
            if (target == NumberingTarget.Sheet)
                return RevitCompat.GetId(((ViewSheet)element).SheetCollectionId);
#endif
            return 0;
        }

        private static XYZ PointOf(Element element)
        {
            if (element.Location is LocationPoint location) return location.Point;
            var box = element.get_BoundingBox(null);
            return box == null ? XYZ.Zero : (box.Min + box.Max) / 2;
        }
    }
}
