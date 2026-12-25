using System.Collections.Generic;
using System.Linq;
using TriviBIM.Addin.Tools.Numbering.IServices;
using TriviBIM.Addin.Tools.Numbering.Models;
using TriviBIM.Addin.Tools.Numbering.Services;
using TriviBIM.Addin.Tools.Numbering.ViewModels;
using Xunit;

namespace TriviBIM.Tests.Addin
{
    public sealed class NumberingTests
    {
        private static NumberingItem Item(long id, string number = "", double x = 0, double y = 0, double elevation = 0, long group = 0) =>
            new NumberingItem { Id = id, Name = "E" + id, Number = number, X = x, Y = y, Elevation = elevation, Group = group };

        private static NumberingRule Rule(int start = 1, int step = 1, int digits = 3) => new NumberingRule("A-", start, step, digits, "x");

        private static long[] Ids(IEnumerable<NumberingItem> items) => items.Select(i => i.Id).ToArray();

        [Fact]
        public void Rule_formats_prefix_padding_step_and_suffix()
        {
            Assert.Equal("A-005x", Rule(5, 10).Format(0));
            Assert.Equal("A-025x", Rule(5, 10).Format(2));
            Assert.Equal("A-1000x", Rule(999).Format(1));
        }

        [Theory]
        [InlineData("-1", "1", "3")]
        [InlineData("1", "0", "3")]
        [InlineData("1", "1", "0")]
        [InlineData("1", "1", "10")]
        [InlineData("1.5", "1", "3")]
        [InlineData("", "1", "3")]
        public void Rule_rejects_unusable_numbers(string start, string step, string digits) =>
            Assert.Null(NumberingRule.TryCreate("", start, step, digits, ""));

        [Fact]
        public void Position_reads_rows_left_to_right_then_down_within_tolerance()
        {
            var items = new[] { Item(1, x: 0, y: 0), Item(2, x: 10, y: 10.5), Item(3, x: 0, y: 10), Item(4, x: 5, y: 0.4) };
            Assert.Equal(new long[] { 3, 2, 1, 4 }, Ids(NumberingSorter.Sort(items, NumberingSort.Position, 1)));
        }

        [Fact]
        public void Position_does_not_chain_a_slanted_run_into_one_row()
        {
            var items = new[] { Item(1, x: 2, y: 2), Item(2, x: 1, y: 1.2), Item(3, x: 0, y: 0.4) };
            Assert.Equal(new long[] { 2, 1, 3 }, Ids(NumberingSorter.Sort(items, NumberingSort.Position, 1)));
        }

        [Fact]
        public void Position_finishes_a_level_before_the_next()
        {
            var items = new[] { Item(1, y: 100, elevation: 10), Item(2, y: 0, elevation: 0) };
            Assert.Equal(new long[] { 2, 1 }, Ids(NumberingSorter.Sort(items, NumberingSort.Position, 1)));
        }

        [Fact]
        public void Current_number_order_is_natural_with_blanks_last()
        {
            var items = new[] { Item(1, "A10"), Item(2, ""), Item(3, "A2"), Item(4, "a1") };
            Assert.Equal(new long[] { 4, 3, 1, 2 }, Ids(NumberingSorter.Sort(items, NumberingSort.CurrentNumber, 0)));
        }

        [Fact]
        public void Swapping_numbers_inside_the_scope_is_not_a_conflict()
        {
            var plan = NumberingPlanner.Create(new[] { Item(1, "A-002x"), Item(2, "A-001x") }, Rule(), new NumberingItem[0]);
            Assert.True(plan.CanApply);
            Assert.Equal(2, plan.Changes.Count);
        }

        [Fact]
        public void Number_used_outside_the_scope_blocks_apply_ignoring_case()
        {
            var plan = NumberingPlanner.Create(new[] { Item(1), Item(2) }, Rule(), new[] { Item(9, "a-002X") });
            Assert.False(plan.CanApply);
            Assert.False(plan.Rows[0].Conflict);
            Assert.True(plan.Rows[1].Conflict);
        }

        [Fact]
        public void Same_number_in_another_phase_or_collection_is_allowed()
        {
            var plan = NumberingPlanner.Create(new[] { Item(1, group: 5) }, Rule(), new[] { Item(9, "A-001x", group: 6) });
            Assert.True(plan.CanApply);
        }

        [Fact]
        public void Matching_numbers_leave_nothing_to_apply() =>
            Assert.False(NumberingPlanner.Create(new[] { Item(1, "A-001x") }, Rule(), new NumberingItem[0]).CanApply);

        private static readonly NumberingTargetInfo Room = new NumberingTargetInfo("numbering.target.room", true);
        private static readonly NumberingTargetInfo Sheet = new NumberingTargetInfo("numbering.target.sheet", false);

        private sealed class FakeService : INumberingService
        {
            public NumberingTargetInfo Selected { get; set; }
            public string Error { get; set; }
            public IReadOnlyList<NumberingTargetInfo> Targets { get; } = new[] { Room, Sheet };

            public NumberingTargetInfo FindSelectedTarget() => Selected;

            public NumberingSource Load(NumberingTargetInfo target, NumberingScope scope)
            {
                var source = new NumberingSource();
                source.Items.Add(Item(1, "9"));
                return source;
            }

            public bool TryApply(NumberingTargetInfo target, NumberingPlan plan, out string error)
            {
                error = Error;
                return error == null;
            }
        }

        private static NumberingViewModel ViewModel() => new NumberingViewModel(new FakeService());

        [Fact]
        public void Opens_on_the_selected_elements()
        {
            var vm = new NumberingViewModel(new FakeService { Selected = Sheet });
            Assert.Same(Sheet, vm.Target.Value);
            Assert.Equal(NumberingScope.Selection, vm.Scope.Value);
            Assert.Equal(NumberingSort.CurrentNumber, vm.Sort.Value);
        }

        [Fact]
        public void Sheets_drop_the_view_scope_and_position_order()
        {
            var vm = ViewModel();
            vm.Target = vm.Targets.Single(t => t.Value == Sheet);
            Assert.Equal(NumberingScope.Model, vm.Scope.Value);
            Assert.Equal(NumberingSort.CurrentNumber, vm.Sort.Value);
            Assert.DoesNotContain(vm.Scopes, s => s.Value == NumberingScope.ActiveView);
            Assert.False(vm.UsesPosition);
        }

        [Fact]
        public void Null_pushed_by_a_combo_box_keeps_the_choice()
        {
            var vm = ViewModel();
            vm.Scope = null;
            vm.Target = null;
            vm.Sort = null;
            Assert.Equal(NumberingScope.ActiveView, vm.Scope.Value);
            Assert.Same(Room, vm.Target.Value);
            Assert.Equal(NumberingSort.Position, vm.Sort.Value);
        }

        [Fact]
        public void Invalid_input_disables_apply_until_corrected()
        {
            var vm = ViewModel();
            Assert.True(vm.ApplyCommand.CanExecute(null));
            vm.Start = "x";
            Assert.False(vm.ApplyCommand.CanExecute(null));
            Assert.True(vm.HasProblem);
            vm.Start = "7";
            Assert.Equal("007", vm.Rows.Single().NewNumber);
            Assert.True(vm.ApplyCommand.CanExecute(null));
        }

        [Fact]
        public void Window_closes_only_after_a_successful_write()
        {
            var service = new FakeService { Error = "busy" };
            var vm = new NumberingViewModel(service);
            var applied = 0;
            vm.Applied += (s, e) => applied++;
            vm.ApplyCommand.Execute(null);
            Assert.Equal(0, applied);
            Assert.True(vm.HasProblem);
            service.Error = null;
            vm.ApplyCommand.Execute(null);
            Assert.Equal(1, applied);
        }
    }
}
