namespace InterPage.Library.Models;

/// <summary>
/// 一个句子锚点。StartOffset/EndOffset 是它在所属 block 内的字符范围。
/// </summary>
public class SentenceRecord
{
    public int Id { get; set; }

    public int DocumentId { get; set; }

    public int PageNumber { get; set; }

    public int BlockId { get; set; }

    public int BlockOrder { get; set; }

    public int SentenceOrder { get; set; }

    public string Text { get; set; } = string.Empty;

    public int StartOffset { get; set; }

    public int EndOffset { get; set; }

    public string TextHash { get; set; } = string.Empty;
}
