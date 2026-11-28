using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InterPage.Library.Models;

namespace InterPage.Library.Services;

public interface IDocumentStorage
{
    Task<IReadOnlyList<DocumentRecord>> GetAllAsync();

    Task<DocumentRecord> GetByIdAsync(int id);

    Task<DocumentRecord> GetByPathAsync(string filePath);

    Task<IReadOnlyList<DocumentPageRecord>> GetPagesAsync(int documentId);

    Task<IReadOnlyList<DocumentBlockRecord>> GetBlocksAsync(int documentId);

    Task<int> UpsertAsync(DocumentRecord document,
        IReadOnlyList<DocumentPageRecord> pages,
        IReadOnlyList<DocumentBlockRecord> blocks,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(int id);
}

public interface IPdfDocumentReader
{
    Task<PdfDocumentData> ReadAsync(string filePath, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PdfOutlineItem>> ReadOutlineAsync(string filePath,
        CancellationToken cancellationToken = default);
}

public interface IPdfPageRenderer
{
    Task<byte[]> RenderPageAsync(string filePath,
        int pageNumber,
        int dpi = 144,
        CancellationToken cancellationToken = default);
}

public interface IFileHashService
{
    Task<string> ComputeAsync(string filePath, CancellationToken cancellationToken = default);
}

public interface ILibraryScanService
{
    Task<ScanSummary> ScanAsync(string folder,
        IProgress<ScanProgress> progress = null,
        CancellationToken cancellationToken = default);
}

public interface IPreferenceStorage
{
    string Get(string key, string defaultValue = null);

    void Set(string key, string value);
}

public interface IFileDialogService
{
    Task<string> PickFolderAsync();
}
