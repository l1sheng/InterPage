using Avalonia.Controls;
using InterPage.Library.ViewModels;

namespace InterPage.Views;

public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
    }

    private void OnMenuSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox { SelectedItem: InterPage.Library.ViewModels.MenuItem item })
        {
            var main = ServiceLocator.Current.MainViewModel;
            if (main.SelectedMenuItem?.Key == main.CurrentMenuKey)
            {
                return;
            }

            ServiceLocator.Current.MenuNavigationService.NavigateTo(item.Key);
        }
    }
}
