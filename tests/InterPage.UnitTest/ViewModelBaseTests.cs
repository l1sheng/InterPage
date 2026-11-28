using InterPage.Library.ViewModels;
using Xunit;

namespace InterPage.UnitTest;

public class ViewModelBaseTests
{
    [Fact]
    public void SetParameter_ShouldStoreDocumentPath()
    {
        var vm = new DocumentViewModel();

        vm.SetParameter("/tmp/sample.pdf");

        Assert.Equal("/tmp/sample.pdf", vm.FilePath);
    }

    [Fact]
    public void PlaceholderPages_ShouldExposeTitles()
    {
        Assert.Equal("资料库", new LibraryViewModel().PageTitle);
        Assert.Equal("文档", new DocumentViewModel().PageTitle);
        Assert.Equal("知识图谱", new GraphViewModel().PageTitle);
        Assert.Equal("搜索", new SearchViewModel().PageTitle);
        Assert.Equal("设置", new SettingsViewModel().PageTitle);
    }
}
