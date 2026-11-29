using System;
using System.Threading;
using System.Threading.Tasks;
using InterPage.Library.Models;
using InterPage.Library.Services;
using InterPage.Library.ViewModels;
using NSubstitute;
using Xunit;

namespace InterPage.UnitTest;

public class DocumentViewModelTests
{
    [Fact]
    public async Task OpenLink_ShouldNavigateToTargetPageAndSentence()
    {
        var storage = Substitute.For<IDocumentStorage>();
        var renderer = Substitute.For<IPdfPageRenderer>();
        var reader = Substitute.For<IPdfDocumentReader>();
        var links = Substitute.For<ISentenceLinkStorage>();
        var navigation = Substitute.For<IContentNavigationService>();

        storage.GetPagesAsync(7).Returns(new[]
        {
            new DocumentPageRecord { PageNumber = 1, Width = 595, Height = 842 }
        });
        storage.GetBlocksAsync(7).Returns(Array.Empty<DocumentBlockRecord>());
        storage.GetSentencesAsync(7, 1).Returns(Array.Empty<SentenceRecord>());
        storage.GetByIdAsync(8).Returns(new DocumentRecord
        {
            Id = 8,
            Title = "目标",
            FilePath = "/tmp/target.pdf"
        });
        links.GetForDocumentAsync(7).Returns(Array.Empty<SentenceLinkView>());
        renderer.RenderPageAsync(Arg.Any<string>(), Arg.Any<int>(),
                Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new byte[] { 1 }));
        reader.ReadOutlineAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<System.Collections.Generic.IReadOnlyList<PdfOutlineItem>>(
                Array.Empty<PdfOutlineItem>()));

        var vm = new DocumentViewModel(storage, renderer, reader, links, navigation, TestFactory.CreateLinkSidebar());
        vm.SetParameter(new DocumentRecord { Id = 7, Title = "源", FilePath = "/tmp/source.pdf" });
        await vm.LoadAsync();

        await vm.OpenLinkCommand.ExecuteAsync(new SentenceLinkView
        {
            ToDocumentId = 8,
            ToPageNumber = 3,
            ToSentenceId = 42
        });

        navigation.Received(1).NavigateTo(
            ContentNavigationConstant.Document,
            Arg.Is<DocumentOpenRequest>(request =>
                request.Document.Id == 8 &&
                request.PageNumber == 3 &&
                request.SentenceId == 42));
    }

    [Fact]
    public async Task SelectSentenceAt_ShouldSelectSentenceFromPageArea()
    {
        var storage = Substitute.For<IDocumentStorage>();
        var renderer = Substitute.For<IPdfPageRenderer>();
        var reader = Substitute.For<IPdfDocumentReader>();
        var links = Substitute.For<ISentenceLinkStorage>();
        var navigation = Substitute.For<IContentNavigationService>();

        storage.GetPagesAsync(7).Returns(new[]
        {
            new DocumentPageRecord { PageNumber = 1, Width = 595, Height = 842 }
        });
        storage.GetBlocksAsync(7).Returns(new[]
        {
            new DocumentBlockRecord
            {
                Id = 1,
                PageNumber = 1,
                BlockOrder = 0,
                Text = "ABCDEFGHIJ",
                X = 50,
                Y = 700,
                Width = 400,
                Height = 20
            }
        });
        storage.GetSentencesAsync(7, 1).Returns(new[]
        {
            new SentenceRecord
            {
                Id = 10,
                DocumentId = 7,
                PageNumber = 1,
                BlockId = 1,
                BlockOrder = 0,
                StartOffset = 0,
                EndOffset = 10,
                Text = "ABCDEFGHIJ"
            }
        });
        links.GetForDocumentAsync(7).Returns(Array.Empty<SentenceLinkView>());
        renderer.RenderPageAsync(Arg.Any<string>(), Arg.Any<int>(),
                Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new byte[] { 1 }));
        reader.ReadOutlineAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<System.Collections.Generic.IReadOnlyList<PdfOutlineItem>>(
                Array.Empty<PdfOutlineItem>()));

        var vm = new DocumentViewModel(storage, renderer, reader, links, navigation, TestFactory.CreateLinkSidebar());
        vm.SetParameter(new DocumentRecord
        {
            Id = 7,
            Title = "Selectable",
            FilePath = "/tmp/selectable.pdf"
        });
        await vm.LoadAsync();

        var area = Assert.Single(vm.SentenceAreas);
        Assert.True(vm.SelectSentenceAt(area.X + 2, area.Y + 2));
        Assert.NotNull(vm.SelectedSentence);
        Assert.True(vm.HasSelection);
        Assert.True(vm.SelectionButtonX >= 0);
    }

    [Fact]
    public async Task SelectTextRange_ShouldSupportCharacterAndWordSelection()
    {
        var storage = Substitute.For<IDocumentStorage>();
        var renderer = Substitute.For<IPdfPageRenderer>();
        var reader = Substitute.For<IPdfDocumentReader>();
        var links = Substitute.For<ISentenceLinkStorage>();
        var navigation = Substitute.For<IContentNavigationService>();

        storage.GetPagesAsync(7).Returns(new[]
        {
            new DocumentPageRecord { PageNumber = 1, Width = 595, Height = 842 }
        });
        storage.GetBlocksAsync(7).Returns(new[]
        {
            new DocumentBlockRecord
            {
                Id = 1,
                PageNumber = 1,
                BlockOrder = 0,
                Text = "ABCDEFGHIJ",
                X = 50,
                Y = 700,
                Width = 400,
                Height = 20
            }
        });
        storage.GetSentencesAsync(7, 1).Returns(Array.Empty<SentenceRecord>());
        links.GetForDocumentAsync(7).Returns(Array.Empty<SentenceLinkView>());
        renderer.RenderPageAsync(Arg.Any<string>(), Arg.Any<int>(),
                Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new byte[] { 1 }));
        reader.ReadOutlineAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<System.Collections.Generic.IReadOnlyList<PdfOutlineItem>>(
                Array.Empty<PdfOutlineItem>()));

        var vm = new DocumentViewModel(storage, renderer, reader, links, navigation, TestFactory.CreateLinkSidebar());
        vm.SetParameter(new DocumentRecord
        {
            Id = 7,
            Title = "Text",
            FilePath = "/tmp/text.pdf"
        });
        await vm.LoadAsync();

        Assert.True(vm.BeginTextSelection(60, 30));
        Assert.True(vm.HasTextSelection);
        Assert.Equal(1, vm.SelectionText.Length);

        Assert.True(vm.ExtendTextSelection(240, 30));
        Assert.True(vm.SelectionText.Length > 1);
        Assert.True(vm.HasSelection);
        Assert.NotEmpty(vm.SelectionRects);

        vm.ClearSelection();
        Assert.False(vm.HasSelection);
        Assert.Empty(vm.SelectionRects);
    }

    [Fact]
    public async Task Load_PagesAndPaging_ShouldWork()
    {
        var storage = Substitute.For<IDocumentStorage>();
        var renderer = Substitute.For<IPdfPageRenderer>();
        var reader = Substitute.For<IPdfDocumentReader>();
        var links = Substitute.For<ISentenceLinkStorage>();
        var navigation = Substitute.For<IContentNavigationService>();

        storage.GetPagesAsync(7).Returns(new[]
        {
            new DocumentPageRecord { PageNumber = 1, Width = 595, Height = 842 },
            new DocumentPageRecord { PageNumber = 2, Width = 595, Height = 842 }
        });
        storage.GetBlocksAsync(7).Returns(Array.Empty<DocumentBlockRecord>());
        storage.GetSentencesAsync(7, Arg.Any<int>()).Returns(Array.Empty<SentenceRecord>());
        links.GetForDocumentAsync(7).Returns(Array.Empty<SentenceLinkView>());
        renderer.RenderPageAsync(Arg.Any<string>(), Arg.Any<int>(),
                Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new byte[] { 1, 2, 3 }));
        reader.ReadOutlineAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<System.Collections.Generic.IReadOnlyList<PdfOutlineItem>>(
                Array.Empty<PdfOutlineItem>()));

        var vm = new DocumentViewModel(storage, renderer, reader, links, navigation, TestFactory.CreateLinkSidebar());
        vm.SetParameter(new DocumentRecord
        {
            Id = 7,
            Title = "Two pages",
            FilePath = "/tmp/two.pdf"
        });

        await vm.LoadAsync();

        Assert.Equal(2, vm.PageCount);
        Assert.Equal(1, vm.CurrentPageNumber);
        Assert.True(vm.HasPage);
        Assert.Equal("1 / 2", vm.PageIndicator);

        await vm.NextPageCommand.ExecuteAsync(null);
        Assert.Equal(2, vm.CurrentPageNumber);
        Assert.False(vm.CanGoNext);

        vm.ZoomInCommand.Execute(null);
        Assert.Equal(125, vm.ZoomPercent);
    }
}

