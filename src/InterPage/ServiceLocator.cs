using System;
using InterPage.Library.Helpers;
using InterPage.Library.Services;
using InterPage.Library.ViewModels;
using InterPage.Services;
using Microsoft.Extensions.DependencyInjection;

namespace InterPage;

/// <summary>
/// 轻量 ServiceLocator：用 ServiceCollection 集中组装接口和 ViewModel。
/// </summary>
public class ServiceLocator
{
    private static ServiceLocator _current;
    private IServiceProvider _provider;

    public static ServiceLocator Current =>
        _current ?? throw new InvalidOperationException("ServiceLocator 尚未初始化。");

    public MainWindowViewModel MainWindowViewModel => _provider.GetRequiredService<MainWindowViewModel>();
    public MainViewModel MainViewModel => _provider.GetRequiredService<MainViewModel>();
    public LibraryViewModel LibraryViewModel => _provider.GetRequiredService<LibraryViewModel>();
    public DocumentViewModel DocumentViewModel => _provider.GetRequiredService<DocumentViewModel>();
    public GraphViewModel GraphViewModel => _provider.GetRequiredService<GraphViewModel>();
    public SearchViewModel SearchViewModel => _provider.GetRequiredService<SearchViewModel>();
    public StatisticsViewModel StatisticsViewModel => _provider.GetRequiredService<StatisticsViewModel>();
    public SettingsViewModel SettingsViewModel => _provider.GetRequiredService<SettingsViewModel>();
    public LinkSidebarViewModel LinkSidebarViewModel => _provider.GetRequiredService<LinkSidebarViewModel>();
    public LinkEditorViewModel LinkEditorViewModel => _provider.GetRequiredService<LinkEditorViewModel>();

    public IRootNavigationService RootNavigationService => _provider.GetRequiredService<IRootNavigationService>();
    public IMenuNavigationService MenuNavigationService => _provider.GetRequiredService<IMenuNavigationService>();
    public IContentNavigationService ContentNavigationService => _provider.GetRequiredService<IContentNavigationService>();
    public ILibraryScanService LibraryScanService => _provider.GetRequiredService<ILibraryScanService>();
    public IPreferenceStorage PreferenceStorage => _provider.GetRequiredService<IPreferenceStorage>();
    public PdfViewerServer PdfViewerServer => _provider.GetRequiredService<PdfViewerServer>();

    public void Initialize()
    {
        var services = new ServiceCollection();

        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<LibraryViewModel>();
        services.AddSingleton<DocumentViewModel>();
        services.AddSingleton<GraphViewModel>();
        services.AddSingleton<SearchViewModel>();
        services.AddSingleton<StatisticsViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<LinkSidebarViewModel>();
        services.AddSingleton<LinkEditorViewModel>();

        services.AddSingleton<IDatabase, SqliteDatabase>();
        services.AddSingleton<IDocumentStorage, SqliteDocumentStorage>();
        services.AddSingleton<ISentenceLinkStorage, SqliteSentenceLinkStorage>();
        services.AddSingleton<IPdfDocumentReader, PdfPigDocumentReader>();
        services.AddSingleton<IPdfPageRenderer, PdfPageRenderer>();
        services.AddSingleton<IFileHashService, Sha256FileHashService>();
        services.AddSingleton<IKeywordExtractor, KeywordExtractor>();
        services.AddSingleton<IKnowledgeGraphService, SqliteKnowledgeGraphService>();
        services.AddSingleton<ISearchService, SqliteSearchService>();
        services.AddSingleton<IStatisticsService, SqliteStatisticsService>();
        services.AddSingleton<ILibraryScanService, LibraryScanService>();
        services.AddSingleton<IPreferenceStorage, JsonPreferenceStorage>();
        services.AddSingleton<IFileDialogService, FileDialogService>();
        services.AddSingleton<PdfViewerServer>();

        services.AddSingleton<IRootNavigationService, RootNavigationService>();
        services.AddSingleton<IMenuNavigationService, MenuNavigationService>();
        services.AddSingleton<IContentNavigationService, ContentNavigationService>();

        _provider = services.BuildServiceProvider();
        _current = this;

        _provider.GetRequiredService<IDatabase>().Initialize();
    }
}
