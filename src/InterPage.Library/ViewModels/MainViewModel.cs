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

    public MainViewModel()
    {
        GoBackCommand = new RelayCommand(GoBack, () => CanGoBack);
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
                OnPropertyChanged(nameof(PageTitle));
            }
        }
    }

    public MenuItem SelectedMenuItem
    {
        get => _selectedMenuItem;
        set => SetProperty(ref _selectedMenuItem, value);
    }

    public bool CanGoBack => ContentStack.Count > 1;

    public override string PageTitle => CurrentContent?.PageTitle ?? "页间";

    public IRelayCommand GoBackCommand { get; }

    public void SetMenuAndContent(string menuKey, ViewModelBase content)
    {
        SelectedMenuItem = MenuItem.Items.FirstOrDefault(x => x.Key == menuKey);
        ContentStack.Clear();
        ContentStack.Add(content);
        CurrentContent = content;
    }

    public void PushContent(ViewModelBase content)
    {
        ContentStack.Add(content);
        CurrentContent = content;
    }

    public void GoBack()
    {
        if (!CanGoBack)
        {
            return;
        }

        ContentStack.RemoveAt(ContentStack.Count - 1);
        CurrentContent = ContentStack[^1];
    }
}
