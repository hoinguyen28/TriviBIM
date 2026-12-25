using System.Windows;
using TriviBIM.Addin.Tools.Numbering.ViewModels;
using TriviBIM.Plugin.Views;

namespace TriviBIM.Addin.Tools.Numbering.Views
{
    public partial class NumberingView : Window
    {
        public NumberingView(NumberingViewModel viewModel)
        {
            // The shared theme is built in code, so it must be present before the XAML refers to it.
            Resources.MergedDictionaries.Add(HCStyles.Dictionary);
            InitializeComponent();
            HCStyles.KeepSelectionHighlight(PreviewGrid);
            DataContext = viewModel;
            viewModel.Applied += (_, _) => DialogResult = true;
        }
    }
}
