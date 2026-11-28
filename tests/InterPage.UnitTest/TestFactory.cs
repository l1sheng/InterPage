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
}
