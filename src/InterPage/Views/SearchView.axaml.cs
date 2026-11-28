using Avalonia.Controls;
using Avalonia.Input;
using InterPage.Library.Models;
using InterPage.Library.ViewModels;

namespace InterPage.Views;

public partial class SearchView : UserControl
{
    public SearchView()
    {
        InitializeComponent();
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is SearchViewModel viewModel)
        {
            viewModel.SearchCommand.Execute(null);
        }
    }

    private void OnResultClick(object sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SearchResultItem result } &&
            DataContext is SearchViewModel viewModel)
        {
            viewModel.OpenResultCommand.Execute(result);
        }
    }
}
