namespace InterPage.Library.Models;

/// <summary>
/// 传给 PDF.js 的下划线锚点。
/// </summary>
public class LinkAnchorAnnotation
{
    public int SentenceId { get; set; }

    public int PageNumber { get; set; }

    public string Text { get; set; } = string.Empty;
}
