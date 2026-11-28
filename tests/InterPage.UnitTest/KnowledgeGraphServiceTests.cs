using System;
using System.Threading;
using System.Threading.Tasks;
using InterPage.Library.Helpers;
using InterPage.Library.Models;
using InterPage.Library.Services;
using NSubstitute;
using Xunit;

namespace InterPage.UnitTest;

public class KnowledgeGraphServiceTests
{
    [Fact]
    public async Task Build_ShouldCreateChaptersAndSharedKeywordEdges()
    {
        var storage = Substitute.For<IDocumentStorage>();
        var reader = Substitute.For<IPdfDocumentReader>();

        storage.GetAllAsync().Returns(new[]
        {
            new DocumentRecord { Id = 1, Title = "A", FilePath = "/tmp/a.pdf", PageCount = 2 },
            new DocumentRecord { Id = 2, Title = "B", FilePath = "/tmp/b.pdf", PageCount = 2 }
        });
        storage.GetBlocksAsync(1).Returns(new[]
        {
            new DocumentBlockRecord { PageNumber = 1, Text = "共享关键词 PDF" }
        });
        storage.GetBlocksAsync(2).Returns(new[]
        {
            new DocumentBlockRecord { PageNumber = 1, Text = "共享关键词 PDF" }
        });
        reader.ReadOutlineAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<System.Collections.Generic.IReadOnlyList<PdfOutlineItem>>(
                Array.Empty<PdfOutlineItem>()));

        var service = new SqliteKnowledgeGraphService(
            storage, reader, new KeywordExtractor());
        var graph = await service.BuildAsync();

        Assert.Equal(2, graph.Nodes.FindAll(node => node.Kind == GraphNodeKind.Document).Count);
        Assert.Equal(2, graph.Nodes.FindAll(node => node.Kind == GraphNodeKind.Chapter).Count);
        Assert.Contains(graph.Edges, edge => edge.IsShared && edge.Label == "PDF");
        Assert.Contains(graph.Nodes, node => node.Kind == GraphNodeKind.Keyword && node.Label == "PDF");
    }
}
