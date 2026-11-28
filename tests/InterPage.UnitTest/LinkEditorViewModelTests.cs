using System;
using System.Threading;
using System.Threading.Tasks;
using InterPage.Library.Models;
using InterPage.Library.Services;
using InterPage.Library.ViewModels;
using NSubstitute;
using Xunit;

namespace InterPage.UnitTest;

public class LinkEditorViewModelTests
{
    [Fact]
    public async Task SearchAndSave_ShouldCreateManualLink()
    {
        var links = Substitute.For<ISentenceLinkStorage>();
        var documents = Substitute.For<IDocumentStorage>();
        var navigation = Substitute.For<IContentNavigationService>();

        documents.SearchSentencesAsync("目标", Arg.Any<int>())
            .Returns(new[]
            {
                new SentenceSearchResult
                {
                    Id = 20,
                    DocumentId = 2,
                    DocumentTitle = "目标文档",
                    PageNumber = 3,
                    Text = "目标句子"
                }
            });

        var vm = new LinkEditorViewModel(links, documents, navigation);
        vm.SetParameter(new LinkEditorContext
        {
            SourceDocument = new DocumentRecord { Id = 1, Title = "源文档" },
            SourceSentence = new SentenceRecord { Id = 10, Text = "源句子" }
        });

        vm.SearchText = "目标";
        await vm.SearchCommand.ExecuteAsync(null);

        Assert.Single(vm.SearchResults);
        vm.SelectedTarget = vm.SearchResults[0];
        vm.SelectedRelationType = "解释";

        await vm.SaveCommand.ExecuteAsync(null);

        await links.Received(1).AddAsync(
            Arg.Is<SentenceLinkRecord>(link =>
                link.FromSentenceId == 10 &&
                link.ToSentenceId == 20 &&
                link.RelationType == "解释"),
            Arg.Any<CancellationToken>());
        navigation.Received(1).GoBack();
    }
}
