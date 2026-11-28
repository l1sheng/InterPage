using System;
using System.IO;

namespace InterPage.Library.Models;

/// <summary>
/// 资料库中的一份 PDF，对应 documents 表。
/// </summary>
public class DocumentRecord
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string FilePath { get; set; } = string.Empty;

    public string FileHash { get; set; } = string.Empty;

    public int PageCount { get; set; }

    public long FileSize { get; set; }

    public DateTime LastModified { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? LastOpenedAt { get; set; }

    public bool IsScanned { get; set; }

    public string FileName => Path.GetFileName(FilePath);

    public string PageCountText => $"{PageCount} 页";

    public string FileSizeText => FileSize switch
    {
        >= 1024 * 1024 => $"{FileSize / 1024.0 / 1024.0:0.0} MB",
        >= 1024 => $"{FileSize / 1024.0:0.0} KB",
        _ => $"{FileSize} B"
    };

    public string LastModifiedText => LastModified.ToString("yyyy-MM-dd HH:mm");

    public string StatusText => IsScanned ? "扫描版" : "文本版";
}
