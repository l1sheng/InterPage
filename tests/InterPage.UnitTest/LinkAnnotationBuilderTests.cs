using System.Collections.Generic;
using InterPage.Library.Helpers;
using InterPage.Library.Models;
using Xunit;

namespace InterPage.UnitTest;

public class LinkAnnotationBuilderTests
{
    [Fact]
    public void Build_ShouldIncludeBothEndpointsForBothDocuments()
    {
        var link = new SentenceLinkView
        {
            FromSentenceId = 10,
            ToSentenceId = 20,
            FromDocumentId = 1,
            FromPageNumber = 2,
            FromText = "源句子",
            ToDocumentId = 2,
            ToPageNumber = 3,
            ToText = "目标句子"
        };

        var source = LinkAnnotationBuilder.Build(new[] { link }, 1);
        var target = LinkAnnotationBuilder.Build(new[] { link }, 2);

        var sourceAnchor = Assert.Single(source);
        Assert.Equal(10, sourceAnchor.SentenceId);
        Assert.Equal(2, sourceAnchor.PageNumber);
        Assert.Equal("源句子", sourceAnchor.Text);

        var targetAnchor = Assert.Single(target);
        Assert.Equal(20, targetAnchor.SentenceId);
        Assert.Equal(3, targetAnchor.PageNumber);
        Assert.Equal("目标句子", targetAnchor.Text);
    }

    [Fact]
    public void Build_ShouldDeduplicateRepeatedSentence()
    {
        var links = new List<SentenceLinkView>
        {
            new()
            {
                FromSentenceId = 10,
                ToSentenceId = 20,
                FromDocumentId = 1,
                FromPageNumber = 1,
                FromText = "重复句子",
                ToDocumentId = 2,
                ToPageNumber = 1,
                ToText = "另一句"
            },
            new()
            {
                FromSentenceId = 10,
                ToSentenceId = 21,
                FromDocumentId = 1,
                FromPageNumber = 1,
                FromText = "重复句子",
                ToDocumentId = 2,
                ToPageNumber = 2,
                ToText = "另一句 2"
            }
        };

        var anchors = LinkAnnotationBuilder.Build(links, 1);

        Assert.Single(anchors);
        Assert.Equal(10, anchors[0].SentenceId);
    }
}
