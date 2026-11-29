using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using AvaloniaWebView;
using InterPage.Library.Services;
using InterPage.Views;

namespace InterPage;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        AvaloniaWebViewBuilder.Initialize(default);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var locator = new ServiceLocator();
            locator.Initialize();

            var defaultTestDocs = Path.Combine(AppContext.BaseDirectory, "Assets", "test-docs");
            var configuredLibrary = locator.PreferenceStorage.Get("library.folder", string.Empty);
            if (Directory.Exists(defaultTestDocs) &&
                (string.IsNullOrWhiteSpace(configuredLibrary) || !Directory.Exists(configuredLibrary)))
            {
                locator.PreferenceStorage.Set("library.folder", defaultTestDocs);
            }

            desktop.MainWindow = new MainWindow
            {
                DataContext = locator.MainWindowViewModel
            };

            locator.RootNavigationService.NavigateTo(RootNavigationConstant.Main);
            locator.MenuNavigationService.NavigateTo(MenuNavigationConstant.Library);

            if (Environment.GetCommandLineArgs().Contains("--smoke"))
            {
                RunSmoke(locator, desktop);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    private async void RunSmoke(ServiceLocator locator,
        IClassicDesktopStyleApplicationLifetime desktop)
    {
        await Task.Delay(800);

        var outputDirectory = Path.Combine(AppContext.BaseDirectory, "smoke");
        Directory.CreateDirectory(outputDirectory);

        var smokeFolder = Environment.GetEnvironmentVariable("INTERPAGE_SMOKE_FOLDER");
        if (!string.IsNullOrWhiteSpace(smokeFolder))
        {
            locator.PreferenceStorage.Set("library.folder", smokeFolder);
            var summary = await locator.LibraryScanService.ScanAsync(smokeFolder);
            Console.WriteLine("smoke scan: " + summary.SummaryText);
            await locator.LibraryViewModel.ActivateAsync();

            var first = locator.LibraryViewModel.Documents.FirstOrDefault();
            if (first is not null)
            {
                locator.LibraryViewModel.OpenDocumentCommand.Execute(first);
                await Task.Delay(900);

                var document = locator.DocumentViewModel;
                document.SelectedSentence = document.CurrentSentences.FirstOrDefault();
                await Task.Delay(200);
                Capture(desktop, Path.Combine(outputDirectory, "00-Document-detail.png"));
                Console.WriteLine($"smoke document: {document.PageTitle}, sentences={document.CurrentSentences.Count}");

                if (document.SelectedSentence is not null)
                {
                    document.CreateLinkCommand.Execute(null);
                    await Task.Delay(500);
                    Capture(desktop, Path.Combine(outputDirectory, "01-LinkSidebar.png"));

                    var candidate = document.LinkSidebar.CandidateDocuments.FirstOrDefault();
                    if (candidate is not null)
                    {
                        document.LinkSidebar.SelectedCandidateDocument = candidate;
                        await Task.Delay(1200);
                        Capture(desktop, Path.Combine(outputDirectory, "02-Split.png"));
                    }

                    locator.MainViewModel.GoBack();
                    await Task.Delay(200);
                }

                locator.MainViewModel.GoBack();
            }
        }

        var pages = new[]
        {
            MenuNavigationConstant.Document,
            MenuNavigationConstant.Graph,
            MenuNavigationConstant.Search,
            MenuNavigationConstant.Statistics,
            MenuNavigationConstant.Settings,
            MenuNavigationConstant.Library
        };

        for (var i = 0; i < pages.Length; i++)
        {
            if (pages[i] == MenuNavigationConstant.Search)
            {
                locator.SearchViewModel.SearchText = "PDF";
                await locator.SearchViewModel.SearchCommand.ExecuteAsync(null);
            }

            locator.MenuNavigationService.NavigateTo(pages[i]);
            await Task.Delay(500);
            var title = locator.MainViewModel.CurrentContent?.PageTitle ?? "(null)";
            Capture(desktop, Path.Combine(outputDirectory, $"{i + 1:00}-{pages[i]}.png"));
            Console.WriteLine($"smoke page {i + 1}: {pages[i]} -> {title}");
        }

        desktop.Shutdown();
    }

    private static void Capture(IClassicDesktopStyleApplicationLifetime desktop, string path)
    {
        var window = desktop.MainWindow;
        if (window is null || window.Bounds.Width < 1 || window.Bounds.Height < 1)
        {
            return;
        }

        var size = new PixelSize((int)window.Bounds.Width, (int)window.Bounds.Height);
        using var bitmap = new RenderTargetBitmap(size, new Vector(96, 96));
        bitmap.Render(window);
        bitmap.Save(path);
    }
}
