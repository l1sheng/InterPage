using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using InterPage.Library.Services;

namespace InterPage.Library.ViewModels;

public class MainViewModel : ViewModelBase
{
    private ViewModelBase _currentContent;
    private MenuItem _selectedMenuItem;
    private bool _isSidebarCollapsed;

    public MainViewModel()
    {
        GoBackCommand = new RelayCommand(GoBack, () => CanGoBack);
        ToggleSidebarCommand = new RelayCommand(() => IsSidebarCollapsed = !IsSidebarCollapsed);
    }

    public IReadOnlyList<MenuItem> MenuItems => MenuItem.Items;

    public ObservableCollection<ViewModelBase> ContentStack { get; } = new();

    public ViewModelBase CurrentContent
    {
        get => _currentContent;
        private set
        {
            if (SetProperty(ref _currentContent, value))
            {
                OnPropertyChanged(nameof(CanGoBack));
                (GoBackCommand as RelayCommand)?.NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(PageTitle));
                OnPropertyChanged(nameof(CurrentMenuKey));
                ApplySidebarForContent(value);
            }
        }
    }

    public MenuItem SelectedMenuItem
    {
        get => _selectedMenuItem;
        set => SetProperty(ref _selectedMenuItem, value);
    }

    public bool CanGoBack => ContentStack.Count > 1;

    public bool IsSidebarCollapsed
    {
        get => _isSidebarCollapsed;
        private set
        {
            if (SetProperty(ref _isSidebarCollapsed, value))
            {
                OnPropertyChanged(nameof(IsSidebarExpanded));
                OnPropertyChanged(nameof(SidebarWidth));
            }
        }
    }

    public bool IsSidebarExpanded => !IsSidebarCollapsed;

    public double SidebarWidth => IsSidebarCollapsed ? 72 : 220;

    public string CurrentMenuKey => CurrentContent switch
    {
        LibraryViewModel => MenuNavigationConstant.Library,
        DocumentViewModel => MenuNavigationConstant.Document,
        GraphViewModel => MenuNavigationConstant.Graph,
        SearchViewModel => MenuNavigationConstant.Search,
        StatisticsViewModel => MenuNavigationConstant.Statistics,
        SettingsViewModel => MenuNavigationConstant.Settings,
        _ => null
    };

    public override string PageTitle => CurrentContent?.PageTitle ?? "页间";

    public IRelayCommand GoBackCommand { get; }

    public IRelayCommand ToggleSidebarCommand { get; }

    public void SetMenuAndContent(string menuKey, ViewModelBase content)
    {
        ContentStack.Clear();
        ContentStack.Add(content);
        CurrentContent = content;
        SelectedMenuItem = MenuItem.Items.FirstOrDefault(x => x.Key == menuKey);
    }

    public void PushContent(ViewModelBase content)
    {
        ContentStack.Add(content);
        CurrentContent = content;
        SyncMenuToContent();
    }

    public void SyncMenuToContent()
    {
        var menuKey = CurrentMenuKey;
        if (menuKey is null || SelectedMenuItem?.Key == menuKey)
        {
            return;
        }

        SelectedMenuItem = MenuItem.Items.FirstOrDefault(x => x.Key == menuKey);
    }

    public void GoBack()
    {
        if (!CanGoBack)
        {
            return;
        }

        ContentStack.RemoveAt(ContentStack.Count - 1);
        CurrentContent = ContentStack[^1];
        SyncMenuToContent();
    }

    private void ApplySidebarForContent(ViewModelBase content)
    {
        if (content is DocumentViewModel)
        {
            IsSidebarCollapsed = true;
        }
        else if (content is LibraryViewModel)
        {
            IsSidebarCollapsed = false;
        }
    }
}
