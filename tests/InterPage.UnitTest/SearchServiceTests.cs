using System;
using System.Threading;
using System.Threading.Tasks;
using InterPage.Library.Models;
using InterPage.Library.Services;
using NSubstitute;
using Xunit;

namespace InterPage.UnitTest;

public class SearchServiceTests
{
    [Fact]
    public async Task Search_ShouldReturnDocumentSentenceAndKeywordResults()
    {
        var storage = Substitute.For<IDocumentStorage>();
        var graph = Substitute.For<IKnowledgeGraphService>();

        storage.GetAllAsync().Returns(new[]
        {
            new DocumentRecord { Id = 1, Title = "PDF 入门", FilePath = "/tmp/pdf.pdf" }
        });
        storage.SearchSentencesAsync("PDF", Arg.Any<int>()).Returns(new[]
        {
            new SentenceSearchResult
            {
                Id = 10,
                DocumentId = 1,
                DocumentTitle = "PDF 入门",
                PageNumber = 2,
                Text = "PDF 文本层"
            }
        });

        var knowledge = new KnowledgeGraph();
        knowledge.Nodes.Add(new GraphNode
        {
            Id = "kw:1",
            Label = "PDF",
            Kind = GraphNodeKind.Keyword,
            DocumentId = 1,
            PageNumber = 2,
            Detail = "关键词"
        });
        graph.BuildAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(knowledge));

        var service = new SqliteSearchService(storage, graph);
        var results = await service.SearchAsync("PDF");

        Assert.Contains(results, item => item.Kind == SearchResultKind.Document);
        Assert.Contains(results, item => item.Kind == SearchResultKind.FullText);
        Assert.Contains(results, item => item.Kind == SearchResultKind.Knowledge);
    }
}
