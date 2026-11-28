using Avalonia.Controls;
using Avalonia.Input;
using InterPage.Library.ViewModels;

namespace InterPage.Views;

public partial class LinkEditorView : UserControl
{
    public LinkEditorView()
    {
        InitializeComponent();
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is LinkEditorViewModel viewModel)
        {
            viewModel.SearchCommand.Execute(null);
        }
    }
}
