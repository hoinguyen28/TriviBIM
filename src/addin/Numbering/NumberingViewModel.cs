using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TriviBIM.Plugin.Localization;
using TriviBIM.Plugin.Presentation;

namespace TriviBIM.Addin.Numbering
{
    public sealed class NumberingOption<T>
    {
        public NumberingOption(T value, string label) { Value = value; Label = label; }
        public T Value { get; }
        public string Label { get; }
    }

    public sealed class NumberingViewModel : ObservableObject
    {
        private const double MillimetresPerFoot = 304.8;

        private readonly Func<NumberingTarget, NumberingScope, NumberingSource> _load;
        private readonly Func<NumberingPlan, string> _apply;
        private readonly List<NumberingOption<NumberingScope>> _allScopes;
        private readonly List<NumberingOption<NumberingSort>> _allSorts;
        private NumberingOption<NumberingTarget> _target;
        private NumberingOption<NumberingScope> _scope;
        private NumberingOption<NumberingSort> _sort;
        private NumberingSource _source;
        private string _rowTolerance = "1000";
        private string _prefix = string.Empty;
        private string _start = "1";
        private string _step = "1";
        private string _digits = "3";
        private string _suffix = string.Empty;

        /// <param name="apply">Writes the plan; returns null on success or the reason nothing was changed.</param>
        public NumberingViewModel(NumberingTarget target, NumberingScope scope,
            Func<NumberingTarget, NumberingScope, NumberingSource> load, Func<NumberingPlan, string> apply)
        {
            _load = load;
            _apply = apply;
            Targets = new List<NumberingOption<NumberingTarget>>
            {
                new NumberingOption<NumberingTarget>(NumberingTarget.Room, L.T("numbering.target.room")),
                new NumberingOption<NumberingTarget>(NumberingTarget.Door, L.T("numbering.target.door")),
                new NumberingOption<NumberingTarget>(NumberingTarget.Sheet, L.T("numbering.target.sheet"))
            };
            _allScopes = new List<NumberingOption<NumberingScope>>
            {
                new NumberingOption<NumberingScope>(NumberingScope.Selection, L.T("numbering.scope.selection")),
                new NumberingOption<NumberingScope>(NumberingScope.ActiveView, L.T("numbering.scope.view")),
                new NumberingOption<NumberingScope>(NumberingScope.Model, L.T("numbering.scope.model"))
            };
            _allSorts = new List<NumberingOption<NumberingSort>>
            {
                new NumberingOption<NumberingSort>(NumberingSort.Position, L.T("numbering.order.position")),
                new NumberingOption<NumberingSort>(NumberingSort.CurrentNumber, L.T("numbering.order.current"))
            };
            ApplyCommand = new RelayCommand(Apply, () => Plan != null && Plan.CanApply);

            _target = Targets.First(t => t.Value == target);
            _scope = _allScopes.First(s => s.Value == scope);
            _sort = _allSorts[0];
            RestrictOptions();
            Reload();
        }

        public event EventHandler Applied;

        public RelayCommand ApplyCommand { get; }
        public IReadOnlyList<NumberingOption<NumberingTarget>> Targets { get; }
        public IReadOnlyList<NumberingOption<NumberingScope>> Scopes { get; private set; }
        public IReadOnlyList<NumberingOption<NumberingSort>> Sorts { get; private set; }
        public NumberingPlan Plan { get; private set; }
        public IReadOnlyList<NumberingRow> Rows => Plan?.Rows ?? new List<NumberingRow>();
        public string Status { get; private set; }
        public bool HasProblem { get; private set; }
        public string SkippedText { get; private set; }
        public bool UsesPosition => _sort.Value == NumberingSort.Position;

        // A ComboBox pushes null while its item list is replaced; null is never a user choice here.
        public NumberingOption<NumberingTarget> Target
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

        public NumberingOption<NumberingScope> Scope
        {
            get => _scope;
            set { if (value != null && SetProperty(ref _scope, value)) Reload(); }
        }

        public NumberingOption<NumberingSort> Sort
        {
            get => _sort;
            set
            {
                if (value == null || !SetProperty(ref _sort, value)) return;
                OnPropertyChanged(nameof(UsesPosition));
                Rebuild();
            }
        }

        public string RowTolerance { get => _rowTolerance; set { if (SetProperty(ref _rowTolerance, value)) Rebuild(); } }
        public string Prefix { get => _prefix; set { if (SetProperty(ref _prefix, value)) Rebuild(); } }
        public string Start { get => _start; set { if (SetProperty(ref _start, value)) Rebuild(); } }
        public string Step { get => _step; set { if (SetProperty(ref _step, value)) Rebuild(); } }
        public string Digits { get => _digits; set { if (SetProperty(ref _digits, value)) Rebuild(); } }
        public string Suffix { get => _suffix; set { if (SetProperty(ref _suffix, value)) Rebuild(); } }

        private void RestrictOptions()
        {
            // Sheets have no position in the model and are not elements of a view.
            var sheets = _target.Value == NumberingTarget.Sheet;
            Scopes = _allScopes.Where(s => !sheets || s.Value != NumberingScope.ActiveView).ToList();
            Sorts = _allSorts.Where(s => !sheets || s.Value != NumberingSort.Position).ToList();
            if (!Scopes.Contains(_scope)) _scope = Scopes.Last();
            if (!Sorts.Contains(_sort)) _sort = Sorts[0];
        }

        private void Reload()
        {
            _source = _load(_target.Value, _scope.Value);
            SkippedText = _source.Skipped == 0 ? string.Empty : L.T("numbering.skipped",
                ("unplaced", _source.SkippedUnplaced), ("readOnly", _source.SkippedReadOnly), ("owned", _source.SkippedOwned));
            OnPropertyChanged(nameof(SkippedText));
            Rebuild();
        }

        private void Rebuild()
        {
            var rule = NumberingRule.TryCreate(Prefix, Start, Step, Digits, Suffix);
            var toleranceOk = double.TryParse(RowTolerance?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var tolerance);
            if (rule == null || (UsesPosition && !toleranceOk))
            {
                Show(null, L.T("numbering.status.invalid"), true);
                return;
            }

            var ordered = NumberingOrder.Sort(_source.Items, _sort.Value, tolerance / MillimetresPerFoot);
            var plan = NumberingPlan.Create(ordered, rule, _source.Others);
            if (plan.Rows.Count == 0)
                Show(plan, L.T("numbering.status.empty"), false);
            else if (plan.ConflictCount > 0)
                Show(plan, L.T("numbering.status.conflict", ("count", plan.ConflictCount)), true);
            else if (plan.Changes.Count == 0)
                Show(plan, L.T("numbering.status.same"), false);
            else
                Show(plan, L.T("numbering.status.ready", ("count", plan.Changes.Count),
                    ("unchanged", plan.Rows.Count - plan.Changes.Count)), false);
        }

        private void Show(NumberingPlan plan, string status, bool problem)
        {
            Plan = plan;
            Status = status;
            HasProblem = problem;
            OnPropertyChanged(nameof(Plan));
            OnPropertyChanged(nameof(Rows));
            OnPropertyChanged(nameof(Status));
            OnPropertyChanged(nameof(HasProblem));
            ApplyCommand.RaiseCanExecuteChanged();
        }

        private void Apply()
        {
            var error = _apply(Plan);
            if (error == null)
                Applied?.Invoke(this, EventArgs.Empty);
            else
                Show(Plan, L.T("numbering.failed", ("error", error)), true);
        }
    }
}
