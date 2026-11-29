using System;

namespace InterPage.Library.Models;

public class SentenceLinkRecord
{
    public int Id { get; set; }

    public int FromSentenceId { get; set; }

    public int ToSentenceId { get; set; }

    public string RelationType { get; set; } = "解释";

    public string Note { get; set; } = string.Empty;

    public bool IsManual { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class SentenceLinkView
{
    public int Id { get; set; }

    public int FromSentenceId { get; set; }

    public int ToSentenceId { get; set; }

    public string FromText { get; set; } = string.Empty;

    public string ToText { get; set; } = string.Empty;

    public int FromDocumentId { get; set; }

    public int ToDocumentId { get; set; }

    public string FromDocumentTitle { get; set; } = string.Empty;

    public int FromPageNumber { get; set; }

    public string ToDocumentTitle { get; set; } = string.Empty;

    public int ToPageNumber { get; set; }

    public string RelationType { get; set; } = string.Empty;

    public string Note { get; set; } = string.Empty;

    public string DisplayText => $"{RelationType} · {ToDocumentTitle} · 第 {ToPageNumber} 页";

    public string BidirectionalDisplayText =>
        $"{FromDocumentTitle} · 第 {FromPageNumber} 页  ↔  {ToDocumentTitle} · 第 {ToPageNumber} 页";

    /// <summary>当前句子所在的一端确定后，另一端用于跳转。</summary>
    public int OtherDocumentId { get; set; }

    public int OtherSentenceId { get; set; }

    public string OtherDocumentTitle { get; set; } = string.Empty;

    public int OtherPageNumber { get; set; }

    public string OtherText { get; set; } = string.Empty;
}

public class SentenceSearchResult
{
    public int Id { get; set; }

    public int DocumentId { get; set; }

    public string DocumentTitle { get; set; } = string.Empty;

    public int PageNumber { get; set; }

    public string Text { get; set; } = string.Empty;

    public string DisplayText => $"{DocumentTitle} · 第 {PageNumber} 页";
}

public class LinkEditorContext
{
    public DocumentRecord SourceDocument { get; set; }

    public SentenceRecord SourceSentence { get; set; }
}

public class DocumentOpenRequest
{
    public DocumentRecord Document { get; set; }

    public int PageNumber { get; set; } = 1;

    public int SentenceId { get; set; }
}
