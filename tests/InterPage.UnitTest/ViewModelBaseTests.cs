using InterPage.Library.Models;
using InterPage.Library.ViewModels;
using Xunit;

namespace InterPage.UnitTest;

public class ViewModelBaseTests
{
    [Fact]
    public void SetParameter_ShouldStoreDocument()
    {
        var vm = TestFactory.CreateDocumentViewModel();

        vm.SetParameter(new DocumentRecord
        {
            Title = "测试文档",
            FilePath = "/tmp/sample.pdf",
            PageCount = 3
        });

        Assert.Equal("测试文档", vm.Title);
        Assert.Equal("/tmp/sample.pdf", vm.FilePath);
        Assert.Equal(3, vm.Document.PageCount);
    }

    [Fact]
    public void PlaceholderPages_ShouldExposeTitles()
    {
        Assert.Equal("资料库", TestFactory.CreateLibraryViewModel().PageTitle);
        Assert.Equal("文档", TestFactory.CreateDocumentViewModel().PageTitle);
        Assert.Equal("知识图谱", TestFactory.CreateGraphViewModel().PageTitle);
        Assert.Equal("搜索", TestFactory.CreateSearchViewModel().PageTitle);
        Assert.Equal("设置", TestFactory.CreateSettingsViewModel().PageTitle);
    }
}
