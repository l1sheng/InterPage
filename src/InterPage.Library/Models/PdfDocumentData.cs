using System.Collections.Generic;

namespace InterPage.Library.Models;

/// <summary>
/// PDF 解析后的中间结果，不直接落库。
/// </summary>
public class PdfDocumentData
{
    public string Title { get; set; } = string.Empty;

    public IReadOnlyList<DocumentPageRecord> Pages { get; set; } = new List<DocumentPageRecord>();

    public IReadOnlyList<DocumentBlockRecord> Blocks { get; set; } = new List<DocumentBlockRecord>();

    public IReadOnlyList<SentenceRecord> Sentences { get; set; } = new List<SentenceRecord>();

    public bool IsScanned { get; set; }
}
