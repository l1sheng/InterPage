using Avalonia.Input;
using Avalonia.Controls;
using InterPage.Library.Models;
using InterPage.Library.ViewModels;

namespace InterPage.Views;

public partial class DocumentView : UserControl
{
    public DocumentView()
    {
        InitializeComponent();
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is DocumentViewModel viewModel)
        {
            viewModel.SearchCommand.Execute(null);
        }
    }

    private void OnLinkClick(object sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SentenceLinkView link } &&
            DataContext is DocumentViewModel viewModel)
        {
            viewModel.OpenLinkCommand.Execute(link);
        }
    }
}
