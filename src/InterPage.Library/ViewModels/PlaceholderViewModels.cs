namespace InterPage.Library.ViewModels;

/// <summary>
/// M0 占位页：只验证导航和 ViewLocator，后续替换为真实页面。
/// </summary>
public class LibraryViewModel : ViewModelBase
{
    public override string PageTitle => "资料库";

    public string Description => "扫描本地文件夹中的 PDF，建立资料库。";

    public string Milestone => "M1 实现：文件夹扫描、PDF 列表、文本提取、扫描版检测。";
}

public class DocumentViewModel : ViewModelBase
{
    private string _filePath;

    public override string PageTitle => "文档";

    public string Description => "阅读 PDF，查看目录，选中句子并建立锚点。";

    public string Milestone => "M2/M3 实现：页面渲染、文本层、句子锚点、跳转高亮。";

    public string FilePath
    {
        get => _filePath;
        private set => SetProperty(ref _filePath, value);
    }

    public override void SetParameter(object parameter)
    {
        FilePath = parameter as string;
    }
}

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
