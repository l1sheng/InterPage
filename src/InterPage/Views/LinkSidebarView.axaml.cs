using Avalonia.Controls;
using Avalonia.Interactivity;
using InterPage.Library.Models;
using InterPage.Library.ViewModels;

namespace InterPage.Views;

public partial class LinkSidebarView : UserControl
{
    public LinkSidebarView()
    {
        InitializeComponent();
    }

    private void OnExistingLinkClick(object sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SentenceLinkView link } &&
            DataContext is LinkSidebarViewModel viewModel)
        {
            viewModel.ActivateLink(link);
        }
    }

    private void OnDeleteLinkClick(object sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SentenceLinkView link } &&
            DataContext is LinkSidebarViewModel viewModel)
        {
            _ = viewModel.DeleteLinkAsync(link);
        }
    }
}
