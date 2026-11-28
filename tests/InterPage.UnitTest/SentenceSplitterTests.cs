using InterPage.Library.Helpers;
using Xunit;

namespace InterPage.UnitTest;

public class SentenceSplitterTests
{
    [Fact]
    public void Split_ShouldKeepPunctuationAndOffsets()
    {
        var segments = SentenceSplitter.Split("第一句。第二句！最后一句");

        Assert.Equal(3, segments.Count);
        Assert.Equal("第一句。", segments[0].Text);
        Assert.Equal("第二句！", segments[1].Text);
        Assert.Equal("最后一句", segments[2].Text);
        Assert.Equal(0, segments[0].Start);
        Assert.Equal(4, segments[1].Start);
    }

    [Fact]
    public void Split_EmptyOrWhitespace_ShouldReturnNothing()
    {
        Assert.Empty(SentenceSplitter.Split("   "));
        Assert.Empty(SentenceSplitter.Split(string.Empty));
    }
}
