namespace InterPage.Library.ViewModels;

/// <summary>
/// M0 占位页：只验证导航和 ViewLocator，后续替换为真实页面。
/// </summary>
public class GraphViewModel : ViewModelBase
{
    public override string PageTitle => "知识图谱";

    public string Description => "查看章节树、关键词节点和文档之间的关联。";

    public string Milestone => "M4 实现：章节树、关键词节点、共享关键词边、节点跳转。";
}

public class SearchViewModel : ViewModelBase
{
    public override string PageTitle => "搜索";

    public string Description => "搜索文档、正文和知识点。";

    public string Milestone => "M5 实现：文档/全文/知识点搜索。";
}

public class SettingsViewModel : ViewModelBase
{
    public override string PageTitle => "设置";

    public string Description => "配置学习文件夹、缓存和本地数据位置。";

    public string Milestone => "M5 实现：文件夹、缓存、数据位置。";
}
