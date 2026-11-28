using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using InterPage.Library.Services;
using InterPage.Library.ViewModels;

namespace InterPage.Services;

public class RootNavigationService : IRootNavigationService
{
    public void NavigateTo(string pageKey)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            return;
        }

        if (desktop.MainWindow?.DataContext is not MainWindowViewModel mainWindow)
        {
            return;
        }

        mainWindow.Content = mainWindow.Main;
    }
}
