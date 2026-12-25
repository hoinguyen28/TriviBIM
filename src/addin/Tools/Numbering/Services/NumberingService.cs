using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using TriviBIM.Addin.Tools.Numbering.IServices;
using TriviBIM.Addin.Tools.Numbering.Models;
using TriviBIM.Addin.Tools.Numbering.Targets;
using TriviBIM.Addin.Tools.Numbering.Utils;
using TriviBIM.Plugin;
using TriviBIM.Plugin.Localization;

namespace TriviBIM.Addin.Tools.Numbering.Services
{
    internal sealed class NumberingService : INumberingService
    {
        private readonly UIDocument _uiDocument;
        private readonly Document _document;

        public NumberingService(UIDocument uiDocument)
        {
            _uiDocument = uiDocument;
            _document = uiDocument.Document;
        }

        public IReadOnlyList<NumberingTargetInfo> Targets { get; } = NumberingTargets.All.Select(t => t.Info).ToList();

        public NumberingTargetInfo FindSelectedTarget()
        {
            var selected = _uiDocument.Selection.GetElementIds().Select(_document.GetElement).ToList();
            return NumberingTargets.All.FirstOrDefault(target => selected.Any(target.Matches))?.Info;
        }

        public NumberingSource Load(NumberingTargetInfo info, NumberingScope scope)
        {
            var target = Resolve(info);
            var source = new NumberingSource();
            var idsInScope = GetIdsInScope(target, scope);

            foreach (var element in target.Filter(new FilteredElementCollector(_document)))
            {
                var item = CreateItem(element, target);
                if (idsInScope.Contains(element.Id) && CanRenumber(element, target, source))
                    source.Items.Add(item);
                else
                    source.Others.Add(item);
            }
            return source;
        }

        public bool TryApply(NumberingTargetInfo info, NumberingPlan plan, out string error)
        {
            try
            {
                var status = Write(Resolve(info), plan.Changes);
                error = status == TransactionStatus.Committed ? null : status.ToString();
            }
            catch (Exception ex) when (ex is Autodesk.Revit.Exceptions.ApplicationException || ex is InvalidOperationException)
            {
                error = ex.Message;
            }
            return error == null;
        }

        private TransactionStatus Write(INumberingTarget target, IReadOnlyList<NumberingRow> changes)
        {
            using (var transaction = new Transaction(_document, "TriviBIM: " + L.T("numbering.title")))
            {
                transaction.Start();
                // Temporary numbers first, so swapped numbers never collide halfway.
                foreach (var row in changes)
                    SetNumber(target, row, "TEMP_" + Guid.NewGuid().ToString("N"));
                foreach (var row in changes)
                    SetNumber(target, row, row.NewNumber);
                return transaction.Commit();
            }
        }

        private void SetNumber(INumberingTarget target, NumberingRow row, string number)
        {
            var element = _document.GetElement(RevitCompat.ToElementId(row.Item.Id));
            if (!target.GetNumberParameter(element).Set(number))
                throw new InvalidOperationException(row.Name + " (" + row.Item.Id + ")");
        }

        private NumberingItem CreateItem(Element element, INumberingTarget target)
        {
            var item = new NumberingItem
            {
                Id = RevitCompat.GetId(element.Id),
                Name = target.GetName(element),
                Number = target.GetNumberParameter(element)?.AsString() ?? string.Empty,
                Group = target.GetGroup(element)
            };
            if (!target.Info.HasPosition || !target.IsPlaced(element)) return item;

            // Rows follow the active plan, which may be rotated to true north.
            var plan = _document.ActiveView as ViewPlan;
            var point = element.GetPoint();
            item.X = point.DotProduct(plan?.RightDirection ?? XYZ.BasisX);
            item.Y = point.DotProduct(plan?.UpDirection ?? XYZ.BasisY);
            item.Elevation = (_document.GetElement(element.LevelId) as Level)?.Elevation ?? 0;
            return item;
        }

        private HashSet<ElementId> GetIdsInScope(INumberingTarget target, NumberingScope scope)
        {
            if (scope == NumberingScope.Selection)
                return new HashSet<ElementId>(_uiDocument.Selection.GetElementIds());
            if (scope == NumberingScope.Model)
                return new HashSet<ElementId>(target.Filter(new FilteredElementCollector(_document)).ToElementIds());

            var viewId = _document.ActiveView.Id;
            return FilteredElementCollector.IsViewValidForElementIteration(_document, viewId)
                ? new HashSet<ElementId>(target.Filter(new FilteredElementCollector(_document, viewId)).ToElementIds())
                : new HashSet<ElementId>();
        }

        private bool CanRenumber(Element element, INumberingTarget target, NumberingSource source)
        {
            if (!target.IsPlaced(element))
            {
                source.SkippedUnplaced++;
                return false;
            }
            var parameter = target.GetNumberParameter(element);
            if (parameter == null || parameter.IsReadOnly)
            {
                source.SkippedReadOnly++;
                return false;
            }
            if (_document.IsWorkshared &&
                WorksharingUtils.GetCheckoutStatus(_document, element.Id) == CheckoutStatus.OwnedByOtherUser)
            {
                source.SkippedOwned++;
                return false;
            }
            return true;
        }

        private static INumberingTarget Resolve(NumberingTargetInfo info) => NumberingTargets.All.Single(t => t.Info == info);
    }
}
