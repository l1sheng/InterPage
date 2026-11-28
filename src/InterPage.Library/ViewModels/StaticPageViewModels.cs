using System.Collections.Generic;

namespace InterPage.Library.ViewModels;

public class HelpViewModel : ViewModelBase
{
    public override string PageTitle => "帮助";

    public string Description => "InterPage 的使用方式和能力边界。";

    public IReadOnlyList<string> Steps { get; } = new[]
    {
        "在资料库选择学习文件夹，扫描有文本层的 PDF。",
        "打开文档，使用目录、翻页、缩放和页内搜索阅读。",
        "在右侧句子文本层选中句子，建立跨文档关联。",
        "在图谱查看章节、关键词和共享关键词边。",
        "在搜索中按文档、正文或知识点定位内容。"
    };

    public IReadOnlyList<string> Notes { get; } = new[]
    {
        "当前只支持本地 PDF，不联网。",
        "扫描版 PDF 只检测、不做 OCR。",
        "关键词和章节来自规则提取，不做语义模型推断。"
    };
}

public class AboutViewModel : ViewModelBase
{
    public override string PageTitle => "关于";

    public string Description => "页间 InterPage · 本地 PDF 学习知识库";

    public string Version => "1.0.0 · 课程期末项目";

    public IReadOnlyList<string> Stack { get; } = new[]
    {
        ".NET 8 + Avalonia 11",
        "MVVM + Microsoft.Extensions.DependencyInjection",
        "SQLite + Dapper",
        "PdfPig 文本提取 + PDFtoImage 页面渲染",
        "Material.Icons.Avalonia 开源图标"
    };

    public string LicenseNote => "第三方组件授权说明见 THIRD-PARTY-NOTICES.md。";
}
