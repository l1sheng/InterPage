using System.Collections.Generic;

namespace InterPage.Library.ViewModels;

public class MenuItem
{
    public string Key { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Icon { get; init; } = string.Empty;

    public static IReadOnlyList<MenuItem> Items { get; } = new List<MenuItem>
    {
        new() { Key = "Library", Name = "资料库", Icon = "Bookshelf" },
        new() { Key = "Document", Name = "文档", Icon = "FileDocumentOutline" },
        new() { Key = "Graph", Name = "图谱", Icon = "GraphBox" },
        new() { Key = "Search", Name = "搜索", Icon = "Magnify" },
        new() { Key = "Statistics", Name = "统计", Icon = "ChartBar" },
        new() { Key = "Settings", Name = "设置", Icon = "Cog" },
        new() { Key = "Help", Name = "帮助", Icon = "HelpCircle" },
        new() { Key = "About", Name = "关于", Icon = "Information" }
    };
}
