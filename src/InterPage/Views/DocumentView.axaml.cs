using System;
using System.ComponentModel;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Input;
using AvaloniaWebView;
using InterPage.Library.Models;
using InterPage.Library.ViewModels;
using WebViewCore.Events;

namespace InterPage.Views;

public partial class DocumentView : UserControl
{
    private DocumentViewModel _viewModel;
    private WebView _webView;
    private bool _syncingPageFromWeb;

    public DocumentView()
    {
        InitializeComponent();

        _webView = this.FindControl<WebView>("PdfWebView");
        if (_webView is not null)
        {
            _webView.WebMessageReceived += OnWebMessageReceived;
            _webView.WebViewCreated += (_, _) => LoadDocumentIntoWebView();
            _webView.Loaded += (_, _) => LoadDocumentIntoWebView();
        }

        DataContextChanged += (_, _) => AttachViewModel();
        AttachViewModel();
    }

    private void AttachViewModel()
    {
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        _viewModel = DataContext as DocumentViewModel;
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        }

        LoadDocumentIntoWebView();
    }

    private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (_syncingPageFromWeb)
        {
            return;
        }

        if (e.PropertyName is nameof(DocumentViewModel.CurrentPageNumber) or
            nameof(DocumentViewModel.PageTitle))
        {
            LoadDocumentIntoWebView();
        }
    }

    private void LoadDocumentIntoWebView()
    {
        if (_webView is null || !_webView.IsLoaded)
        {
            return;
        }

        if (_viewModel?.Document is null)
        {
            _webView.HtmlContent = """
                <html><body style="margin:0;background:#f6f7f9;font-family:Segoe UI,Microsoft YaHei;">
                <div style="padding:40px;color:#6b7280;">请从资料库打开一份 PDF。</div>
                </body></html>
                """;
            return;
        }

        var server = ServiceLocator.Current.PdfViewerServer;
        server.SetDocument(_viewModel.Document.FilePath);
        var page = Math.Max(1, _viewModel.CurrentPageNumber);
        _webView.Url = new Uri($"{server.ViewerUrl}?page={page}");
    }

    private void OnWebMessageReceived(object sender, WebViewMessageReceivedEventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(e.Message))
            {
                return;
            }

            using var document = JsonDocument.Parse(e.Message);
            var root = document.RootElement;
            if (!root.TryGetProperty("type", out var type))
            {
                return;
            }

            switch (type.GetString())
            {
                case "page" when root.TryGetProperty("page", out var pageElement):
                    if (_viewModel is not null)
                    {
                        _syncingPageFromWeb = true;
                        _viewModel.SetPageFromWeb(pageElement.GetInt32());
                        _syncingPageFromWeb = false;
                    }
                    break;

                case "create-link" when root.TryGetProperty("text", out var textElement) &&
                                        root.TryGetProperty("page", out var linkPageElement):
                    if (_viewModel is not null)
                    {
                        _ = _viewModel.CreateLinkFromWebSelectionAsync(
                            textElement.GetString(), linkPageElement.GetInt32());
                    }
                    break;
            }
        }
        catch
        {
            // 忽略格式异常的浏览器消息。
        }
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is DocumentViewModel viewModel)
        {
            viewModel.SearchCommand.Execute(null);
        }
    }

    private void OnLinkClick(object sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SentenceLinkView link } &&
            DataContext is DocumentViewModel viewModel)
        {
            viewModel.OpenLinkCommand.Execute(link);
        }
    }
}
