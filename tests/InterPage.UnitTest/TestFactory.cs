using InterPage.Library.Services;
using InterPage.Library.ViewModels;
using NSubstitute;

namespace InterPage.UnitTest;

internal static class TestFactory
{
    public static LibraryViewModel CreateLibraryViewModel()
    {
        return new LibraryViewModel(
            Substitute.For<IDocumentStorage>(),
            Substitute.For<ILibraryScanService>(),
            Substitute.For<IFileDialogService>(),
            Substitute.For<IPreferenceStorage>(),
            Substitute.For<IContentNavigationService>());
    }

    public static GraphViewModel CreateGraphViewModel()
    {
        return new GraphViewModel(
            Substitute.For<IKnowledgeGraphService>(),
            Substitute.For<IDocumentStorage>(),
            Substitute.For<IContentNavigationService>(),
            Substitute.For<IMenuNavigationService>(),
            new SearchViewModel());
    }

    public static DocumentViewModel CreateDocumentViewModel()
    {
        return new DocumentViewModel(
            Substitute.For<IDocumentStorage>(),
            Substitute.For<IPdfPageRenderer>(),
            Substitute.For<IPdfDocumentReader>(),
            Substitute.For<ISentenceLinkStorage>(),
            Substitute.For<IContentNavigationService>());
    }
}
