using Avalonia.Controls;
using InterPage.Library.Models;
using InterPage.Library.ViewModels;

namespace InterPage.Views;

public partial class LibraryView : UserControl
{
    public LibraryView()
    {
        InitializeComponent();
    }

    private void OnDocumentClick(object sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Control { DataContext: DocumentRecord document } &&
            DataContext is LibraryViewModel viewModel)
        {
            viewModel.OpenDocumentCommand.Execute(document);
        }
    }
}
