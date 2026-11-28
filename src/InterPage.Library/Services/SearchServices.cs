using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InterPage.Library.Helpers;
using InterPage.Library.Models;

namespace InterPage.Library.Services;

public interface ISearchService
{
    Task<IReadOnlyList<SearchResultItem>> SearchAsync(string keyword,
        int limit = 50,
        CancellationToken cancellationToken = default);
}

public interface IStatisticsService
{
    Task<StatisticsSnapshot> GetAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// 文档标题、正文句子、图谱关键词三类搜索。
/// </summary>
public class SqliteSearchService : ISearchService
{
    private readonly IDocumentStorage _documentStorage;
    private readonly IKnowledgeGraphService _graphService;

    public SqliteSearchService(IDocumentStorage documentStorage,
        IKnowledgeGraphService graphService)
    {
        _documentStorage = documentStorage;
        _graphService = graphService;
    }

    public async Task<IReadOnlyList<SearchResultItem>> SearchAsync(string keyword,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var query = keyword?.Trim();
        var results = new List<SearchResultItem>();
        if (string.IsNullOrWhiteSpace(query))
        {
            return results;
        }

        var documents = await _documentStorage.GetAllAsync();
        foreach (var document in documents)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (document.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                document.FileName.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                results.Add(new SearchResultItem
                {
                    Kind = SearchResultKind.Document,
                    Title = document.Title,
                    Snippet = document.FileName,
                    DocumentId = document.Id,
                    PageNumber = 1
                });
            }
        }

        var sentences = await _documentStorage.SearchSentencesAsync(query, 30);
        foreach (var sentence in sentences)
        {
            results.Add(new SearchResultItem
            {
                Kind = SearchResultKind.FullText,
                Title = sentence.DocumentTitle,
                Snippet = sentence.Text,
                DocumentId = sentence.DocumentId,
                PageNumber = sentence.PageNumber,
                SentenceId = sentence.Id
            });
        }

        var graph = await _graphService.BuildAsync(cancellationToken);
        foreach (var node in graph.Nodes.Where(node =>
                     node.Kind == GraphNodeKind.Keyword &&
                     node.Label.Contains(query, StringComparison.OrdinalIgnoreCase)))
        {
            results.Add(new SearchResultItem
            {
                Kind = SearchResultKind.Knowledge,
                Title = node.Label,
                Snippet = node.Detail,
                DocumentId = node.DocumentId,
                PageNumber = node.PageNumber
            });
        }

        return results
            .GroupBy(item => (item.Kind, item.DocumentId, item.PageNumber, item.SentenceId))
            .Select(group => group.First())
            .Take(limit)
            .ToList();
    }
}

public class SqliteStatisticsService : IStatisticsService
{
    private readonly IDatabase _database;

    public SqliteStatisticsService(IDatabase database)
    {
        _database = database;
    }

    public async Task<StatisticsSnapshot> GetAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _database.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var snapshot = new StatisticsSnapshot
        {
            DocumentCount = await ScalarAsync(connection, "select count(*) from documents"),
            PageCount = await ScalarAsync(connection, "select coalesce(sum(page_count), 0) from documents"),
            SentenceCount = await ScalarAsync(connection, "select count(*) from sentences"),
            LinkCount = await ScalarAsync(connection, "select count(*) from sentence_links"),
            ScannedDocumentCount = await ScalarAsync(connection,
                "select count(*) from documents where is_scanned = 1")
        };

        var databasePath = PathHelper.DatabasePath;
        if (System.IO.File.Exists(databasePath))
        {
            snapshot.DatabaseBytes = new System.IO.FileInfo(databasePath).Length;
        }

        return snapshot;
    }

    private static async Task<int> ScalarAsync(Microsoft.Data.Sqlite.SqliteConnection connection,
        string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var value = await command.ExecuteScalarAsync();
        return Convert.ToInt32(value ?? 0);
    }
}
