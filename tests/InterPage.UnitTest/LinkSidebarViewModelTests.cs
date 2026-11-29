using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using InterPage.Library.Models;
using InterPage.Library.Services;
using InterPage.Library.ViewModels;
using NSubstitute;
using Xunit;

namespace InterPage.UnitTest;

public class LinkSidebarViewModelTests
{
    [Fact]
    public async Task DeleteLink_ShouldDeleteAndRefreshAndNotifyAlert()
    {
        var storage = Substitute.For<IDocumentStorage>();
        var links = Substitute.For<ISentenceLinkStorage>();
        var alerts = Substitute.For<IAlertService>();

        var sentence = new SentenceRecord
        {
            Id = 10,
            DocumentId = 1,
            PageNumber = 1,
            Text = "源句子"
        };
        var link = new SentenceLinkView
        {
            Id = 7,
            FromSentenceId = 10,
            ToSentenceId = 20,
            FromDocumentId = 1,
            ToDocumentId = 2,
            FromText = "源句子",
            ToText = "目标句子",
            FromPageNumber = 1,
            ToPageNumber = 2
        };

        storage.GetSentenceByIdAsync(10).Returns(sentence);
        links.GetForSentenceAsync(10).Returns(new List<SentenceLinkView> { link });

        var vm = new LinkSidebarViewModel(storage, links, alerts);
        var saved = false;
        vm.Saved += (_, _) => saved = true;

        await vm.OpenExistingLinksAsync(10);
        Assert.True(vm.IsExistingLinksMode);
        Assert.Single(vm.ExistingLinks);

        await vm.DeleteLinkAsync(link);

        await links.Received(1).DeleteAsync(7);
        Assert.Empty(vm.ExistingLinks);
        Assert.True(saved);
        alerts.Received(1).Show(Arg.Any<string>(), AlertKind.Success);
    }
}
