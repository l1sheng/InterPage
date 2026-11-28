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
    public async Task Load_PagesAndPaging_ShouldWork()
    {
        var storage = Substitute.For<IDocumentStorage>();
        var renderer = Substitute.For<IPdfPageRenderer>();
        var reader = Substitute.For<IPdfDocumentReader>();

        storage.GetPagesAsync(7).Returns(new[]
        {
            new DocumentPageRecord { PageNumber = 1, Width = 595, Height = 842 },
            new DocumentPageRecord { PageNumber = 2, Width = 595, Height = 842 }
        });
        renderer.RenderPageAsync(Arg.Any<string>(), Arg.Any<int>(),
                Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new byte[] { 1, 2, 3 }));
        reader.ReadOutlineAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<System.Collections.Generic.IReadOnlyList<PdfOutlineItem>>(
                Array.Empty<PdfOutlineItem>()));

        var vm = new DocumentViewModel(storage, renderer, reader);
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
