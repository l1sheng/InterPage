using InterPage.Library.Services;
using InterPage.Library.ViewModels;
using Xunit;

namespace InterPage.UnitTest;

public class MainViewModelTests
{
    [Fact]
    public void SetMenuAndContent_ShouldSelectMenuAndClearBackStack()
    {
        var main = new MainViewModel();
        var library = TestFactory.CreateLibraryViewModel();
        var settings = TestFactory.CreateSettingsViewModel();

        main.SetMenuAndContent(MenuNavigationConstant.Library, library);
        main.PushContent(settings);
        main.GoBack();

        Assert.Equal("Library", main.SelectedMenuItem.Key);
        Assert.Same(library, main.CurrentContent);
        Assert.False(main.CanGoBack);
    }

    [Fact]
    public void PushContent_ShouldAllowGoBack()
    {
        var main = new MainViewModel();
        var library = TestFactory.CreateLibraryViewModel();
        var document = TestFactory.CreateDocumentViewModel();

        main.SetMenuAndContent(MenuNavigationConstant.Library, library);
        Assert.False(main.IsSidebarCollapsed);

        main.PushContent(document);

        Assert.True(main.CanGoBack);
        Assert.True(main.GoBackCommand.CanExecute(null));
        Assert.Same(document, main.CurrentContent);
        Assert.True(main.IsSidebarCollapsed);

        main.GoBack();

        Assert.Same(library, main.CurrentContent);
        Assert.False(main.CanGoBack);
        Assert.False(main.GoBackCommand.CanExecute(null));
        Assert.False(main.IsSidebarCollapsed);

        main.ToggleSidebarCommand.Execute(null);
        Assert.True(main.IsSidebarCollapsed);
    }
}
