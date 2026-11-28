using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InterPage.Library.Helpers;
using InterPage.Library.Models;

namespace InterPage.Library.Services;

/// <summary>
/// 从文档、书签、文本块生成可解释的知识图谱：
/// 文档 → 章节；文档 → 关键词；共享关键词把多个文档连接起来。
/// </summary>
public class SqliteKnowledgeGraphService : IKnowledgeGraphService
{
    private readonly IDocumentStorage _documentStorage;
    private readonly IPdfDocumentReader _documentReader;
    private readonly IKeywordExtractor _keywordExtractor;

    public SqliteKnowledgeGraphService(IDocumentStorage documentStorage,
        IPdfDocumentReader documentReader,
        IKeywordExtractor keywordExtractor)
    {
        _documentStorage = documentStorage;
        _documentReader = documentReader;
        _keywordExtractor = keywordExtractor;
    }

    public async Task<KnowledgeGraph> BuildAsync(CancellationToken cancellationToken = default)
    {
        var graph = new KnowledgeGraph();
        var documents = await _documentStorage.GetAllAsync();
        var documentNodes = new Dictionary<int, GraphNode>();
        var keywordDocuments = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
        var keywordDisplay = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var document in documents)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var documentNode = new GraphNode
            {
                Id = $"doc:{document.Id}",
                Label = document.Title,
                Kind = GraphNodeKind.Document,
                DocumentId = document.Id,
                PageNumber = 1,
                Detail = $"{document.FileName} · {document.PageCount} 页"
            };

            graph.Nodes.Add(documentNode);
            documentNodes[document.Id] = documentNode;

            var outline = (await _documentReader.ReadOutlineAsync(
                    document.FilePath, cancellationToken))
                .Where(item => item.PageNumber > 0)
                .Take(30)
                .ToList();

            AddChapters(graph, documentNode, document, outline);

            var blocks = await _documentStorage.GetBlocksAsync(document.Id);
            var keywords = _keywordExtractor.Extract(
                blocks.Select(block => block.Text), limit: 6);

            foreach (var keyword in keywords)
            {
                if (!keywordDocuments.TryGetValue(keyword, out var ids))
                {
                    ids = new HashSet<int>();
                    keywordDocuments[keyword] = ids;
                    keywordDisplay[keyword] = keyword;
                }

                ids.Add(document.Id);
            }
        }

        var keywordIndex = 0;
        foreach (var pair in keywordDocuments.OrderBy(pair => pair.Key))
        {
            var keywordNode = new GraphNode
            {
                Id = $"kw:{keywordIndex++}",
                Label = keywordDisplay[pair.Key],
                Kind = GraphNodeKind.Keyword,
                DocumentId = pair.Value.First(),
                PageNumber = 1,
                Detail = pair.Value.Count > 1
                    ? $"共享于 {pair.Value.Count} 个文档"
                    : "关键词"
            };

            graph.Nodes.Add(keywordNode);
            foreach (var documentId in pair.Value)
            {
                if (documentNodes.TryGetValue(documentId, out var documentNode))
                {
                    graph.Edges.Add(new GraphEdge
                    {
                        From = documentNode,
                        To = keywordNode,
                        IsShared = pair.Value.Count > 1,
                        Label = keywordNode.Label
                    });
                }
            }

            if (keywordIndex >= 60)
            {
                break;
            }
        }

        return graph;
    }

    private static void AddChapters(KnowledgeGraph graph, GraphNode documentNode,
        DocumentRecord document, IReadOnlyList<PdfOutlineItem> outline)
    {
        if (outline.Count == 0)
        {
            var fallback = new GraphNode
            {
                Id = $"chapter:{document.Id}:0",
                Label = document.PageCount > 1 ? $"第 1–{document.PageCount} 页" : "第 1 页",
                Kind = GraphNodeKind.Chapter,
                DocumentId = document.Id,
                PageNumber = 1,
                Detail = "PDF 没有书签，使用页范围"
            };

            graph.Nodes.Add(fallback);
            graph.Edges.Add(new GraphEdge { From = documentNode, To = fallback });
            return;
        }

        var stack = new List<(int Level, GraphNode Node)>();
        for (var index = 0; index < outline.Count; index++)
        {
            var item = outline[index];
            var chapter = new GraphNode
            {
                Id = $"chapter:{document.Id}:{index + 1}",
                Label = item.Title,
                Kind = GraphNodeKind.Chapter,
                DocumentId = document.Id,
                PageNumber = item.PageNumber,
                Level = item.Level,
                Detail = $"{document.Title} · 第 {item.PageNumber} 页"
            };

            while (stack.Count > 0 && stack[^1].Level >= item.Level)
            {
                stack.RemoveAt(stack.Count - 1);
            }

            var parent = stack.Count > 0 ? stack[^1].Node : documentNode;
            graph.Nodes.Add(chapter);
            graph.Edges.Add(new GraphEdge { From = parent, To = chapter });
            stack.Add((item.Level, chapter));
        }
    }
}
