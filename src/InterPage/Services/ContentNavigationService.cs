using System;
using InterPage.Library.Services;
using InterPage.Library.ViewModels;

namespace InterPage.Services;

public class ContentNavigationService : IContentNavigationService
{
    public void NavigateTo(string pageKey, object parameter = null)
    {
        var locator = ServiceLocator.Current;

        ViewModelBase viewModel = pageKey switch
        {
            ContentNavigationConstant.Document => locator.DocumentViewModel,
            ContentNavigationConstant.Graph => locator.GraphViewModel,
            ContentNavigationConstant.LinkEditor => locator.LinkEditorViewModel,
            _ => throw new ArgumentException($"未知内容页：{pageKey}")
        };

        if (parameter is not null)
        {
            viewModel.SetParameter(parameter);
        }

        locator.MainViewModel.PushContent(viewModel);
    }

    public void GoBack()
    {
        var main = ServiceLocator.Current.MainViewModel;
        main.GoBack();

        if (main.CurrentContent is DocumentViewModel document)
        {
            _ = document.RefreshLinksAsync();
        }
    }
}
