using System.Collections.Generic;

namespace InterPage.Library.ViewModels;

public class MenuItem
{
    public string Key { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Icon { get; init; } = string.Empty;

    public static IReadOnlyList<MenuItem> Items { get; } = new List<MenuItem>
    {
        new() { Key = "Library", Name = "资料库", Icon = "▤" },
        new() { Key = "Document", Name = "文档", Icon = "▣" },
        new() { Key = "Graph", Name = "图谱", Icon = "◎" },
        new() { Key = "Search", Name = "搜索", Icon = "⌕" },
        new() { Key = "Statistics", Name = "统计", Icon = "▥" },
        new() { Key = "Settings", Name = "设置", Icon = "⚙" },
        new() { Key = "Help", Name = "帮助", Icon = "?" },
        new() { Key = "About", Name = "关于", Icon = "i" }
    };
}
