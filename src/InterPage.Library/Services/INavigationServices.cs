namespace InterPage.Library.Services;

public static class RootNavigationConstant
{
    public const string Main = "Main";
}

public static class MenuNavigationConstant
{
    public const string Library = "Library";
    public const string Document = "Document";
    public const string Graph = "Graph";
    public const string Search = "Search";
    public const string Statistics = "Statistics";
    public const string Settings = "Settings";
    public const string Help = "Help";
    public const string About = "About";
}

public static class ContentNavigationConstant
{
    public const string Document = "Document";
    public const string Graph = "Graph";
    public const string LinkEditor = "LinkEditor";
}

public interface IRootNavigationService
{
    void NavigateTo(string pageKey);
}

public interface IMenuNavigationService
{
    void NavigateTo(string pageKey);
}

public interface IContentNavigationService
{
    void NavigateTo(string pageKey, object parameter = null);

    void GoBack();
}
