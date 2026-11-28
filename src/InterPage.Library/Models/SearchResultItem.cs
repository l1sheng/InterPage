namespace InterPage.Library.Models;

public enum SearchResultKind
{
    Document,
    FullText,
    Knowledge
}

public class SearchResultItem
{
    public SearchResultKind Kind { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Snippet { get; set; } = string.Empty;

    public int DocumentId { get; set; }

    public int PageNumber { get; set; } = 1;

    public int SentenceId { get; set; }

    public string KindText => Kind switch
    {
        SearchResultKind.Document => "文档",
        SearchResultKind.FullText => "正文",
        _ => "知识点"
    };

    public string LocationText => DocumentId <= 0
        ? string.Empty
        : $"第 {PageNumber} 页";
}

public class StatisticsSnapshot
{
    public int DocumentCount { get; set; }

    public int PageCount { get; set; }

    public int SentenceCount { get; set; }

    public int LinkCount { get; set; }

    public int ScannedDocumentCount { get; set; }

    public long DatabaseBytes { get; set; }

    public string DatabaseSizeText => DatabaseBytes switch
    {
        >= 1024 * 1024 => $"{DatabaseBytes / 1024.0 / 1024.0:0.0} MB",
        >= 1024 => $"{DatabaseBytes / 1024.0:0.0} KB",
        _ => $"{DatabaseBytes} B"
    };
}
