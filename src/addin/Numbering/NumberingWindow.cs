using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using TriviBIM.Plugin.Localization;
using TriviBIM.Plugin.Views;

namespace TriviBIM.Addin.Numbering
{
    internal sealed class NumberingWindow : Window
    {
        private static readonly Brush ProblemBrush = new SolidColorBrush(Color.FromRgb(0xB9, 0x1C, 0x1C));
        private static readonly Brush ConflictBackground = new SolidColorBrush(Color.FromRgb(0xFE, 0xE2, 0xE2));

        public NumberingWindow(NumberingViewModel viewModel)
        {
            Title = L.T("numbering.title");
            Width = 720;
            Height = 640;
            MinWidth = 560;
            MinHeight = 480;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            Resources.MergedDictionaries.Add(HCStyles.Dictionary);
            SetResourceReference(BackgroundProperty, "BimBackground");
            DataContext = viewModel;
            viewModel.Applied += (sender, args) => DialogResult = true;

            var root = new Grid { Margin = new Thickness(16) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition());
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Place(root, Settings(), 0);
            Place(root, Preview(), 1);
            Place(root, Messages(), 2);
            Place(root, Buttons(viewModel), 3);
            Content = root;
        }

        private static UIElement Settings()
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var choices = new Grid();
            var numbers = new Grid();
            AddField(choices, "numbering.target", Combo(nameof(NumberingViewModel.Targets), nameof(NumberingViewModel.Target)));
            AddField(choices, "numbering.scope", Combo(nameof(NumberingViewModel.Scopes), nameof(NumberingViewModel.Scope)));
            AddField(choices, "numbering.order", Combo(nameof(NumberingViewModel.Sorts), nameof(NumberingViewModel.Sort)), 2);
            var tolerance = Text(nameof(NumberingViewModel.RowTolerance));
            tolerance.SetBinding(IsEnabledProperty, new Binding(nameof(NumberingViewModel.UsesPosition)));
            AddField(choices, "numbering.rowTolerance", tolerance);
            AddField(numbers, "numbering.prefix", Text(nameof(NumberingViewModel.Prefix)));
            AddField(numbers, "numbering.start", Text(nameof(NumberingViewModel.Start)));
            AddField(numbers, "numbering.step", Text(nameof(NumberingViewModel.Step)));
            AddField(numbers, "numbering.digits", Text(nameof(NumberingViewModel.Digits)));
            AddField(numbers, "numbering.suffix", Text(nameof(NumberingViewModel.Suffix)));
            panel.Children.Add(choices);
            panel.Children.Add(numbers);
            return panel;
        }

        private static UIElement Preview()
        {
            var grid = new DataGrid
            {
                AutoGenerateColumns = false,
                IsReadOnly = true,
                CanUserAddRows = false,
                CanUserSortColumns = false,
                HeadersVisibility = DataGridHeadersVisibility.Column,
                GridLinesVisibility = DataGridGridLinesVisibility.Horizontal
            };
            grid.SetResourceReference(DataGrid.HorizontalGridLinesBrushProperty, "BimBorder");
            grid.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(NumberingViewModel.Rows)));
            grid.Columns.Add(Column("numbering.column.name", nameof(NumberingRow.Name), 2));
            grid.Columns.Add(Column("numbering.column.old", nameof(NumberingRow.OldNumber), 1));
            grid.Columns.Add(Column("numbering.column.new", nameof(NumberingRow.NewNumber), 1));

            var conflict = new DataTrigger { Binding = new Binding(nameof(NumberingRow.Conflict)), Value = true };
            conflict.Setters.Add(new Setter(BackgroundProperty, ConflictBackground));
            var style = new Style(typeof(DataGridRow));
            style.Triggers.Add(conflict);
            grid.RowStyle = style;
            HCStyles.KeepSelectionHighlight(grid);
            return grid;
        }

        private static UIElement Messages()
        {
            var panel = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
            status.SetBinding(TextBlock.TextProperty, new Binding(nameof(NumberingViewModel.Status)));
            var problem = new DataTrigger { Binding = new Binding(nameof(NumberingViewModel.HasProblem)), Value = true };
            problem.Setters.Add(new Setter(TextBlock.ForegroundProperty, ProblemBrush));
            var style = new Style(typeof(TextBlock));
            style.Triggers.Add(problem);
            status.Style = style;
            var skipped = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
            skipped.SetBinding(TextBlock.TextProperty, new Binding(nameof(NumberingViewModel.SkippedText)));
            panel.Children.Add(status);
            panel.Children.Add(skipped);
            return panel;
        }

        private static UIElement Buttons(NumberingViewModel viewModel)
        {
            var panel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 12, 0, 0)
            };
            var apply = new Button { Content = L.T("numbering.apply"), Command = viewModel.ApplyCommand, MinWidth = 96 };
            apply.SetResourceReference(StyleProperty, HCStyles.PrimaryButtonKey);
            panel.Children.Add(apply);
            panel.Children.Add(new Button
            {
                Content = L.T("numbering.cancel"),
                IsCancel = true,
                MinWidth = 96,
                Margin = new Thickness(8, 0, 0, 0)
            });
            return panel;
        }

        private static void AddField(Grid grid, string labelKey, FrameworkElement input, double width = 1)
        {
            var field = new StackPanel { Margin = new Thickness(0, 0, 10, 8) };
            field.Children.Add(new TextBlock
            {
                Text = L.T(labelKey),
                Margin = new Thickness(0, 0, 0, 4),
                TextTrimming = TextTrimming.CharacterEllipsis,
                ToolTip = L.T(labelKey)
            });
            field.Children.Add(input);
            Grid.SetColumn(field, grid.ColumnDefinitions.Count);
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width, GridUnitType.Star) });
            grid.Children.Add(field);
        }

        private static ComboBox Combo(string items, string selected)
        {
            var combo = new ComboBox { DisplayMemberPath = "Label", MinHeight = 28 };
            combo.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(items));
            combo.SetBinding(System.Windows.Controls.Primitives.Selector.SelectedItemProperty,
                new Binding(selected) { Mode = BindingMode.TwoWay });
            return combo;
        }

        private static TextBox Text(string path)
        {
            var box = new TextBox { MinHeight = 28, VerticalContentAlignment = VerticalAlignment.Center };
            box.SetBinding(TextBox.TextProperty,
                new Binding(path) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            return box;
        }

        private static DataGridTextColumn Column(string headerKey, string path, double width) => new DataGridTextColumn
        {
            Header = L.T(headerKey),
            Binding = new Binding(path) { Mode = BindingMode.OneWay },
            Width = new DataGridLength(width, DataGridLengthUnitType.Star)
        };

        private static void Place(Grid root, UIElement element, int row)
        {
            Grid.SetRow(element, row);
            root.Children.Add(element);
        }
    }
}
