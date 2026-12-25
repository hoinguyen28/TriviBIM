using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TriviBIM.Addin.Common;
using TriviBIM.Addin.Tools.Numbering.IServices;
using TriviBIM.Addin.Tools.Numbering.Models;
using TriviBIM.Addin.Tools.Numbering.Services;
using TriviBIM.Plugin.Localization;
using TriviBIM.Plugin.Presentation;

namespace TriviBIM.Addin.Tools.Numbering.ViewModels
{
    public sealed class NumberingViewModel : ObservableObject
    {
        private readonly INumberingService _service;
        private readonly List<OptionItem<NumberingScope>> _allScopes;
        private readonly List<OptionItem<NumberingSort>> _allSorts;
        private NumberingSource _source;
        private OptionItem<NumberingTargetInfo> _target;
        private OptionItem<NumberingScope> _scope;
        private OptionItem<NumberingSort> _sort;
        private string _rowTolerance = "1000";
        private string _prefix = string.Empty;
        private string _start = "1";
        private string _step = "1";
        private string _digits = "3";
        private string _suffix = string.Empty;

        public NumberingViewModel(INumberingService service)
        {
            _service = service;
            Targets = service.Targets
                .Select(t => new OptionItem<NumberingTargetInfo>(t, L.T(t.LabelKey)))
                .ToList();
            _allScopes = new List<OptionItem<NumberingScope>>
            {
                new OptionItem<NumberingScope>(NumberingScope.Selection, L.T("numbering.scope.selection")),
                new OptionItem<NumberingScope>(NumberingScope.ActiveView, L.T("numbering.scope.view")),
                new OptionItem<NumberingScope>(NumberingScope.Model, L.T("numbering.scope.model"))
            };
            _allSorts = new List<OptionItem<NumberingSort>>
            {
                new OptionItem<NumberingSort>(NumberingSort.Position, L.T("numbering.order.position")),
                new OptionItem<NumberingSort>(NumberingSort.CurrentNumber, L.T("numbering.order.current"))
            };
            ApplyCommand = new RelayCommand(Apply, () => Plan != null && Plan.CanApply);

            var selected = service.FindSelectedTarget();
            var defaultScope = selected == null ? NumberingScope.ActiveView : NumberingScope.Selection;
            _target = Targets.FirstOrDefault(t => t.Value == selected) ?? Targets[0];
            _scope = _allScopes.First(s => s.Value == defaultScope);
            _sort = _allSorts[0];
            RestrictOptions();
            Reload();
        }

        /// <summary>Raised after the numbers are written.</summary>
        public event EventHandler Applied;

        public RelayCommand ApplyCommand { get; }
        public IReadOnlyList<OptionItem<NumberingTargetInfo>> Targets { get; }
        public IReadOnlyList<OptionItem<NumberingScope>> Scopes { get; private set; }
        public IReadOnlyList<OptionItem<NumberingSort>> Sorts { get; private set; }
        public NumberingPlan Plan { get; private set; }
        public IReadOnlyList<NumberingRow> Rows => Plan?.Rows ?? Array.Empty<NumberingRow>();
        public string Status { get; private set; }
        public bool HasProblem { get; private set; }
        public string SkippedText { get; private set; }
        public bool UsesPosition => _sort.Value == NumberingSort.Position;

        // A ComboBox pushes null while its item list is replaced; null is never a user choice here.
        public OptionItem<NumberingTargetInfo> Target
        {
            get => _target;
            set
            {
                if (value == null || !SetProperty(ref _target, value)) return;
                RestrictOptions();
                // Choice before list: a ComboBox keeps its selection only if the new list contains it.
                OnPropertyChanged(nameof(Scope));
                OnPropertyChanged(nameof(Scopes));
                OnPropertyChanged(nameof(Sort));
                OnPropertyChanged(nameof(Sorts));
                OnPropertyChanged(nameof(UsesPosition));
                Reload();
            }
        }

        public OptionItem<NumberingScope> Scope
        {
            get => _scope;
            set
            {
                if (value != null && SetProperty(ref _scope, value)) Reload();
            }
        }

        public OptionItem<NumberingSort> Sort
        {
            get => _sort;
            set
            {
                if (value == null || !SetProperty(ref _sort, value)) return;
                OnPropertyChanged(nameof(UsesPosition));
                RefreshPlan();
            }
        }

        public string RowTolerance { get => _rowTolerance; set => SetInput(ref _rowTolerance, value, nameof(RowTolerance)); }
        public string Prefix { get => _prefix; set => SetInput(ref _prefix, value, nameof(Prefix)); }
        public string Start { get => _start; set => SetInput(ref _start, value, nameof(Start)); }
        public string Step { get => _step; set => SetInput(ref _step, value, nameof(Step)); }
        public string Digits { get => _digits; set => SetInput(ref _digits, value, nameof(Digits)); }
        public string Suffix { get => _suffix; set => SetInput(ref _suffix, value, nameof(Suffix)); }

        private void SetInput(ref string field, string value, string name)
        {
            if (SetProperty(ref field, value, name)) RefreshPlan();
        }

        private void RestrictOptions()
        {
            var hasPosition = _target.Value.HasPosition;
            Scopes = _allScopes.Where(s => hasPosition || s.Value != NumberingScope.ActiveView).ToList();
            Sorts = _allSorts.Where(s => hasPosition || s.Value != NumberingSort.Position).ToList();
            if (!Scopes.Contains(_scope)) _scope = Scopes.Last();
            if (!Sorts.Contains(_sort)) _sort = Sorts[0];
        }

        private void Reload()
        {
            _source = _service.Load(_target.Value, _scope.Value);
            SkippedText = _source.Skipped == 0
                ? string.Empty
                : L.T("numbering.skipped", ("unplaced", _source.SkippedUnplaced),
                    ("readOnly", _source.SkippedReadOnly), ("owned", _source.SkippedOwned));
            OnPropertyChanged(nameof(SkippedText));
            RefreshPlan();
        }

        private void RefreshPlan()
        {
            Plan = CreatePlan();
            OnPropertyChanged(nameof(Plan));
            OnPropertyChanged(nameof(Rows));
            ApplyCommand.RaiseCanExecuteChanged();
            ShowStatus(DescribePlan(), Plan == null || Plan.ConflictCount > 0);
        }

        /// <summary>Returns null while an input is not usable.</summary>
        private NumberingPlan CreatePlan()
        {
            var rule = NumberingRule.TryCreate(Prefix, Start, Step, Digits, Suffix);
            var toleranceIsValid = double.TryParse(RowTolerance?.Trim(), NumberStyles.None,
                CultureInfo.InvariantCulture, out var toleranceMm);
            if (rule == null || (UsesPosition && !toleranceIsValid)) return null;

            var ordered = NumberingSorter.Sort(_source.Items, _sort.Value, toleranceMm.MmToFoot());
            return NumberingPlanner.Create(ordered, rule, _source.Others);
        }

        private string DescribePlan()
        {
            if (Plan == null) return L.T("numbering.status.invalid");
            if (Plan.Rows.Count == 0) return L.T("numbering.status.empty");
            if (Plan.ConflictCount > 0) return L.T("numbering.status.conflict", ("count", Plan.ConflictCount));
            if (Plan.Changes.Count == 0) return L.T("numbering.status.same");
            return L.T("numbering.status.ready", ("count", Plan.Changes.Count),
                ("unchanged", Plan.Rows.Count - Plan.Changes.Count));
        }

        private void ShowStatus(string text, bool isProblem)
        {
            Status = text;
            HasProblem = isProblem;
            OnPropertyChanged(nameof(Status));
            OnPropertyChanged(nameof(HasProblem));
        }

        private void Apply()
        {
            if (_service.TryApply(_target.Value, Plan, out var error))
                Applied?.Invoke(this, EventArgs.Empty);
            else
                ShowStatus(L.T("numbering.failed", ("error", error)), true);
        }
    }
}
