using InterPage.Library.Helpers;
using Xunit;

namespace InterPage.UnitTest;

public class KeywordExtractorTests
{
    [Fact]
    public void Extract_ShouldReturnFrequentKeywords()
    {
        var extractor = new KeywordExtractor();

        var keywords = extractor.Extract(new[]
        {
            "PDF 文本提取 PDF",
            "PDF 页面渲染"
        });

        Assert.Contains("PDF", keywords);
        Assert.Contains("文本提取", keywords);
        Assert.True(keywords.Count <= 8);
    }
}
