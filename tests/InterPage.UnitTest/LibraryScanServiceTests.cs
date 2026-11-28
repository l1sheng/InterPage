using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using InterPage.Library.Models;
using InterPage.Library.Services;
using NSubstitute;
using Xunit;

namespace InterPage.UnitTest;

public class LibraryScanServiceTests
{
    [Fact]
    public async Task Scan_NewPdf_AddsDocumentAndPersistsPagesAndBlocks()
    {
        var folder = CreateTempFolder();
        var file = Path.Combine(folder, "sample.pdf");
        await File.WriteAllTextAsync(file, "fake pdf");

        var storage = Substitute.For<IDocumentStorage>();
        var reader = Substitute.For<IPdfDocumentReader>();
        var hash = Substitute.For<IFileHashService>();

        storage.GetByPathAsync(Arg.Any<string>()).Returns((DocumentRecord)null);
        hash.ComputeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult("hash-1"));
        reader.ReadAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new PdfDocumentData
            {
                Title = "Sample",
                Pages = new[]
                {
                    new DocumentPageRecord { PageNumber = 1, TextLength = 10 }
                },
                Blocks = new[]
                {
                    new DocumentBlockRecord { PageNumber = 1, Text = "hello" }
                }
            }));

        try
        {
            var service = new LibraryScanService(storage, reader, hash);
            var summary = await service.ScanAsync(folder);

            Assert.Equal(1, summary.TotalFiles);
            Assert.Equal(1, summary.Added);
            Assert.Equal(0, summary.Failed);
            await storage.Received(1).UpsertAsync(
                Arg.Is<DocumentRecord>(document => document.Title == "Sample"),
                Arg.Is<System.Collections.Generic.IReadOnlyList<DocumentPageRecord>>(pages => pages.Count == 1),
                Arg.Is<System.Collections.Generic.IReadOnlyList<DocumentBlockRecord>>(blocks => blocks.Count == 1),
                Arg.Any<System.Collections.Generic.IReadOnlyList<SentenceRecord>>(),
                Arg.Any<CancellationToken>());
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public async Task Scan_UnchangedPdf_SkipsIt()
    {
        var folder = CreateTempFolder();
        var file = Path.Combine(folder, "sample.pdf");
        await File.WriteAllTextAsync(file, "fake pdf");

        var storage = Substitute.For<IDocumentStorage>();
        var reader = Substitute.For<IPdfDocumentReader>();
        var hash = Substitute.For<IFileHashService>();

        storage.GetByPathAsync(Arg.Any<string>())
            .Returns(new DocumentRecord { FileHash = "hash-1" });
        storage.HasSentencesAsync(Arg.Any<int>()).Returns(true);
        hash.ComputeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult("hash-1"));

        try
        {
            var service = new LibraryScanService(storage, reader, hash);
            var summary = await service.ScanAsync(folder);

            Assert.Equal(1, summary.Skipped);
            Assert.Equal(0, summary.Added);
            await reader.DidNotReceiveWithAnyArgs().ReadAsync(default, default);
            await storage.DidNotReceiveWithAnyArgs().UpsertAsync(default, default, default, default, default);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private static string CreateTempFolder()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "scan-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }
}
