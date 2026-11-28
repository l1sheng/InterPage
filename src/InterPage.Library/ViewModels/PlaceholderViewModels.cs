namespace InterPage.Library.ViewModels;

public class SearchViewModel : ViewModelBase
{
    private string _searchText = string.Empty;

    public override string PageTitle => "搜索";

    public string Description => "搜索文档、正文和知识点。";

    public string Milestone => "M5 实现：文档/全文/知识点搜索。";

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public override void SetParameter(object parameter)
    {
        if (parameter is string keyword)
        {
            SearchText = keyword;
        }
    }
}

public class SettingsViewModel : ViewModelBase
{
    public override string PageTitle => "设置";

    public string Description => "配置学习文件夹、缓存和本地数据位置。";

    public string Milestone => "M5 实现：文件夹、缓存、数据位置。";
}
