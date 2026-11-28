namespace InterPage.Library.Models;

/// <summary>
/// PDF 书签/目录项。Level 从 1 开始。
/// </summary>
public class PdfOutlineItem
{
    public string Title { get; set; } = string.Empty;

    public int PageNumber { get; set; }

    public int Level { get; set; } = 1;

    public string TitleText => new string(' ', (Level - 1) * 2) + Title;
}
