using System;
using InterPage.Library.Services;
using InterPage.Library.ViewModels;

namespace InterPage.Services;

public class MenuNavigationService : IMenuNavigationService
{
    public void NavigateTo(string pageKey)
    {
        var locator = ServiceLocator.Current;

        ViewModelBase viewModel = pageKey switch
        {
            MenuNavigationConstant.Library => locator.LibraryViewModel,
            MenuNavigationConstant.Document => locator.DocumentViewModel,
            MenuNavigationConstant.Graph => locator.GraphViewModel,
            MenuNavigationConstant.Search => locator.SearchViewModel,
            MenuNavigationConstant.Statistics => locator.StatisticsViewModel,
            MenuNavigationConstant.Settings => locator.SettingsViewModel,
            MenuNavigationConstant.Help => locator.HelpViewModel,
            MenuNavigationConstant.About => locator.AboutViewModel,
            _ => throw new ArgumentException($"未知菜单：{pageKey}")
        };

        locator.MainViewModel.SetMenuAndContent(pageKey, viewModel);

        if (pageKey == MenuNavigationConstant.Library)
        {
            locator.LibraryViewModel.Activate();
        }
        else if (pageKey == MenuNavigationConstant.Graph)
        {
            locator.GraphViewModel.Activate();
        }
        else if (pageKey == MenuNavigationConstant.Statistics)
        {
            locator.StatisticsViewModel.Activate();
        }
    }
}
