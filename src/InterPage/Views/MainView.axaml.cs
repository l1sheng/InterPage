using System;
using Avalonia.Controls;
using Avalonia.Threading;
using InterPage.Library.Services;
using InterPage.Library.ViewModels;

namespace InterPage.Views;

public partial class MainView : UserControl
{
    private DispatcherTimer _toastTimer;
    private DispatcherTimer _toastFadeTimer;

    public MainView()
    {
        InitializeComponent();
        ServiceLocator.Current.AlertService.AlertRaised += OnAlertRaised;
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

    private void OnAlertRaised(object sender, AlertMessage message)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => OnAlertRaised(sender, message));
            return;
        }

        ToastText.Text = message.Text;
        ToastHost.IsVisible = true;
        ToastHost.Opacity = 1;

        _toastTimer?.Stop();
        _toastFadeTimer?.Stop();
        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.2) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            ToastHost.Opacity = 0;
            _toastFadeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _toastFadeTimer.Tick += (_, _) =>
            {
                _toastFadeTimer.Stop();
                ToastHost.IsVisible = false;
            };
            _toastFadeTimer.Start();
        };
        _toastTimer.Start();
    }
}
