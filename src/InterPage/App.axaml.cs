using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using AvaloniaWebView;
using InterPage.Library.Services;
using InterPage.Services;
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
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var webViewVersion = WebViewRuntimeChecker.GetVersion();
            if (string.IsNullOrWhiteSpace(webViewVersion))
            {
                ShowWebViewRuntimeMissing(desktop);
                base.OnFrameworkInitializationCompleted();
                return;
            }

            AvaloniaWebViewBuilder.Initialize(default);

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

    private static void ShowWebViewRuntimeMissing(
        IClassicDesktopStyleApplicationLifetime desktop)
    {
        var window = new Window
        {
            Title = "需要安装 WebView2 Runtime",
            Width = 560,
            Height = 250,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = Brushes.White
        };

        var openButton = new Button
        {
            Content = "打开 WebView2 下载页面",
            Padding = new Avalonia.Thickness(14, 8),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        openButton.Click += (_, _) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://developer.microsoft.com/microsoft-edge/webview2/",
                    UseShellExecute = true
                });
            }
            catch
            {
                // 没有默认浏览器时无法自动打开，用户可手动访问地址。
            }
        };

        var exitButton = new Button
        {
            Content = "退出",
            Padding = new Avalonia.Thickness(14, 8),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        exitButton.Click += (_, _) => window.Close();

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Children = { openButton, exitButton }
        };

        var panel = new StackPanel
        {
            Margin = new Avalonia.Thickness(28),
            Spacing = 14,
            Children =
            {
                new TextBlock
                {
                    Text = "缺少 Microsoft Edge WebView2 Runtime",
                    FontSize = 20,
                    FontWeight = FontWeight.SemiBold
                },
                new TextBlock
                {
                    Text = "InterPage 使用 WebView2 显示 PDF。请先安装 WebView2 Runtime，然后重新打开应用。",
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = Brushes.DimGray
                },
                new TextBlock
                {
                    Text = "下载地址：https://developer.microsoft.com/microsoft-edge/webview2/",
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 12,
                    Foreground = Brushes.Gray
                },
                buttons
            }
        };

        window.Content = panel;
        desktop.MainWindow = window;
        window.Show();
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
