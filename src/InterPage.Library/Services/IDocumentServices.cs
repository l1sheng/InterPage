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

    Task<IReadOnlyList<SentenceRecord>> GetSentencesAsync(int documentId, int pageNumber);

    Task<IReadOnlyList<SentenceRecord>> GetSentencesForDocumentAsync(int documentId);

    Task<SentenceRecord> GetSentenceByIdAsync(int sentenceId);

    Task<IReadOnlyList<SentenceSearchResult>> SearchSentencesAsync(string keyword, int limit = 20);

    Task<bool> HasSentencesAsync(int documentId);

    Task<SentenceRecord> AddAnchorAsync(SentenceRecord anchor,
        CancellationToken cancellationToken = default);

    Task<int> UpsertAsync(DocumentRecord document,
        IReadOnlyList<DocumentPageRecord> pages,
        IReadOnlyList<DocumentBlockRecord> blocks,
        IReadOnlyList<SentenceRecord> sentences,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(int id);
}

public interface ISentenceLinkStorage
{
    Task<int> AddAsync(SentenceLinkRecord link, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SentenceLinkView>> GetForDocumentAsync(int documentId);

    Task<IReadOnlyList<SentenceLinkView>> GetForSentenceAsync(int sentenceId);

    Task DeleteAsync(int id);
}

public interface IPdfDocumentReader
{
    Task<PdfDocumentData> ReadAsync(string filePath, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PdfOutlineItem>> ReadOutlineAsync(string filePath,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PdfTextCharacter>> ReadPageCharactersAsync(string filePath,
        int pageNumber,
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

public interface IKnowledgeGraphService
{
    Task<KnowledgeGraph> BuildAsync(CancellationToken cancellationToken = default);
}
