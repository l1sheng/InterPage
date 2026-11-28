using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using InterPage.Library.Models;
using InterPage.Library.Services;

namespace InterPage.Library.ViewModels;

public class DocumentViewModel : ViewModelBase
{
    private const int BasePageWidth = 560;

    private readonly IDocumentStorage _documentStorage;
    private readonly IPdfPageRenderer _pageRenderer;
    private readonly IPdfDocumentReader _documentReader;
    private readonly ISentenceLinkStorage _linkStorage;
    private readonly IContentNavigationService _contentNavigationService;

    private DocumentRecord _document;
    private IReadOnlyList<DocumentPageRecord> _pages = Array.Empty<DocumentPageRecord>();
    private IReadOnlyList<DocumentBlockRecord> _blocks = Array.Empty<DocumentBlockRecord>();
    private byte[] _pageImage;
    private SentenceRecord _selectedSentence;
    private int _currentPageNumber;
    private int _zoomPercent = 100;
    private bool _isLoading;
    private string _statusText = "未选择文档";
    private string _searchText = string.Empty;
    private PdfOutlineItem _selectedOutlineItem;
    private DocumentSearchResult _selectedSearchResult;
    private int _pendingPageNumber = 1;
    private int _pendingSentenceId;

    public DocumentViewModel(IDocumentStorage documentStorage,
        IPdfPageRenderer pageRenderer,
        IPdfDocumentReader documentReader,
        ISentenceLinkStorage linkStorage,
        IContentNavigationService contentNavigationService)
    {
        _documentStorage = documentStorage;
        _pageRenderer = pageRenderer;
        _documentReader = documentReader;
        _linkStorage = linkStorage;
        _contentNavigationService = contentNavigationService;

        PreviousPageCommand = new AsyncRelayCommand(GoPreviousAsync, () => CanGoPrevious);
        NextPageCommand = new AsyncRelayCommand(GoNextAsync, () => CanGoNext);
        ZoomInCommand = new RelayCommand(() => ZoomPercent += 25, () => ZoomPercent < 200);
        ZoomOutCommand = new RelayCommand(() => ZoomPercent -= 25, () => ZoomPercent > 75);
        SearchCommand = new AsyncRelayCommand(SearchAsync);
        CreateLinkCommand = new RelayCommand(CreateLink, () => SelectedSentence is not null);
        OpenLinkCommand = new AsyncRelayCommand<SentenceLinkView>(OpenLinkAsync);
    }

    public DocumentRecord Document
    {
        get => _document;
        private set
        {
            if (SetProperty(ref _document, value))
            {
                OnPropertyChanged(nameof(Title));
                OnPropertyChanged(nameof(FilePath));
                OnPropertyChanged(nameof(PageTitle));
            }
        }
    }

    public ObservableCollection<PdfOutlineItem> Outline { get; } = new();

    public ObservableCollection<DocumentSearchResult> SearchResults { get; } = new();

    public ObservableCollection<SentenceRecord> CurrentSentences { get; } = new();

    public ObservableCollection<SentenceLinkView> Links { get; } = new();

    public byte[] PageImage
    {
        get => _pageImage;
        private set
        {
            if (SetProperty(ref _pageImage, value))
            {
                OnPropertyChanged(nameof(HasPage));
            }
        }
    }

    public int CurrentPageNumber
    {
        get => _currentPageNumber;
        private set
        {
            if (SetProperty(ref _currentPageNumber, value))
            {
                OnPropertyChanged(nameof(PageIndicator));
                OnPropertyChanged(nameof(PageDisplayHeight));
                OnPropertyChanged(nameof(CanGoPrevious));
                OnPropertyChanged(nameof(CanGoNext));
                PreviousPageCommand.NotifyCanExecuteChanged();
                NextPageCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public int PageCount => _pages.Count;

    public string PageIndicator => PageCount == 0 ? "0 / 0" : $"{CurrentPageNumber} / {PageCount}";

    public bool CanGoPrevious => CurrentPageNumber > 1;

    public bool CanGoNext => CurrentPageNumber > 0 && CurrentPageNumber < PageCount;

    public bool HasPage => PageImage is { Length: > 0 };

    public int ZoomPercent
    {
        get => _zoomPercent;
        private set
        {
            if (SetProperty(ref _zoomPercent, Math.Clamp(value, 75, 200)))
            {
                OnPropertyChanged(nameof(PageDisplayWidth));
                OnPropertyChanged(nameof(PageDisplayHeight));
                UpdateHighlight();
                ZoomInCommand.NotifyCanExecuteChanged();
                ZoomOutCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public double PageDisplayWidth => BasePageWidth * ZoomPercent / 100.0;

    public double PageDisplayHeight
    {
        get
        {
            var page = CurrentPage;
            return page is null || page.Width <= 0
                ? 0
                : PageDisplayWidth * page.Height / page.Width;
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public PdfOutlineItem SelectedOutlineItem
    {
        get => _selectedOutlineItem;
        set
        {
            if (SetProperty(ref _selectedOutlineItem, value) && value is not null)
            {
                _ = GoToPageAsync(value.PageNumber);
            }
        }
    }

    public DocumentSearchResult SelectedSearchResult
    {
        get => _selectedSearchResult;
        set
        {
            if (SetProperty(ref _selectedSearchResult, value) && value is not null)
            {
                _ = GoToPageAsync(value.PageNumber);
            }
        }
    }

    public SentenceRecord SelectedSentence
    {
        get => _selectedSentence;
        set
        {
            if (SetProperty(ref _selectedSentence, value))
            {
                OnPropertyChanged(nameof(CanCreateLink));
                CreateLinkCommand.NotifyCanExecuteChanged();
                UpdateHighlight();
            }
        }
    }

    public bool CanCreateLink => SelectedSentence is not null;

    public double HighlightX { get; private set; }

    public double HighlightY { get; private set; }

    public double HighlightWidth { get; private set; }

    public double HighlightHeight { get; private set; }

    public bool HasHighlight { get; private set; }

    public string Title => Document?.Title ?? "文档";

    public string FilePath => Document?.FilePath ?? string.Empty;

    public override string PageTitle => Title;

    public IAsyncRelayCommand PreviousPageCommand { get; }

    public IAsyncRelayCommand NextPageCommand { get; }

    public IRelayCommand ZoomInCommand { get; }

    public IRelayCommand ZoomOutCommand { get; }

    public IAsyncRelayCommand SearchCommand { get; }

    public IRelayCommand CreateLinkCommand { get; }

    public IAsyncRelayCommand<SentenceLinkView> OpenLinkCommand { get; }

    private DocumentPageRecord CurrentPage =>
        _pages.FirstOrDefault(page => page.PageNumber == CurrentPageNumber);

    public override void SetParameter(object parameter)
    {
        switch (parameter)
        {
            case DocumentOpenRequest request when request.Document is not null:
                Document = request.Document;
                _pendingPageNumber = request.PageNumber;
                _pendingSentenceId = request.SentenceId;
                _ = LoadAsync();
                break;
            case DocumentRecord document:
                Document = document;
                _pendingPageNumber = 1;
                _pendingSentenceId = 0;
                _ = LoadAsync();
                break;
        }
    }

    public async Task LoadAsync()
    {
        if (Document is null)
        {
            return;
        }

        IsLoading = true;
        StatusText = "正在加载 PDF…";

        try
        {
            _pages = await _documentStorage.GetPagesAsync(Document.Id) ??
                     Array.Empty<DocumentPageRecord>();
            _blocks = await _documentStorage.GetBlocksAsync(Document.Id) ??
                      Array.Empty<DocumentBlockRecord>();
            OnPropertyChanged(nameof(PageCount));
            OnPropertyChanged(nameof(PageIndicator));
            OnPropertyChanged(nameof(CanGoNext));

            Outline.Clear();
            foreach (var item in await _documentReader.ReadOutlineAsync(Document.FilePath))
            {
                Outline.Add(item);
            }

            CurrentPageNumber = _pages.Count == 0
                ? 0
                : Math.Clamp(_pendingPageNumber, 1, _pages.Count);

            await LoadPageSentencesAsync();
            await RefreshLinksAsync();
            await RenderCurrentPageAsync();

            if (_pendingSentenceId > 0)
            {
                SelectedSentence = CurrentSentences.FirstOrDefault(
                    sentence => sentence.Id == _pendingSentenceId);
                _pendingSentenceId = 0;
            }

            StatusText = _pages.Count == 0
                ? "PDF 没有可读取的页面"
                : $"{Document.StatusText} · {PageCount} 页";
        }
        catch (Exception exception)
        {
            StatusText = "加载失败：" + exception.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task RefreshLinksAsync()
    {
        if (Document is null)
        {
            return;
        }

        Links.Clear();
        foreach (var link in await _linkStorage.GetForDocumentAsync(Document.Id))
        {
            Links.Add(link);
        }
    }

    private async Task LoadPageSentencesAsync()
    {
        CurrentSentences.Clear();
        SelectedSentence = null;

        if (Document is null || CurrentPageNumber <= 0)
        {
            return;
        }

        foreach (var sentence in await _documentStorage.GetSentencesAsync(
                     Document.Id, CurrentPageNumber))
        {
            CurrentSentences.Add(sentence);
        }
    }

    private async Task RenderCurrentPageAsync()
    {
        if (Document is null || CurrentPageNumber <= 0)
        {
            PageImage = null;
            UpdateHighlight();
            return;
        }

        try
        {
            PageImage = await _pageRenderer.RenderPageAsync(
                Document.FilePath, CurrentPageNumber);
            OnPropertyChanged(nameof(PageDisplayHeight));
            UpdateHighlight();
        }
        catch (Exception exception)
        {
            PageImage = null;
            StatusText = "页面渲染失败：" + exception.Message;
        }
    }

    private async Task GoPreviousAsync()
    {
        if (CanGoPrevious)
        {
            await GoToPageAsync(CurrentPageNumber - 1);
        }
    }

    private async Task GoNextAsync()
    {
        if (CanGoNext)
        {
            await GoToPageAsync(CurrentPageNumber + 1);
        }
    }

    private async Task GoToPageAsync(int pageNumber)
    {
        if (PageCount == 0)
        {
            return;
        }

        var target = Math.Clamp(pageNumber, 1, PageCount);
        if (target == CurrentPageNumber && PageImage is { Length: > 0 })
        {
            return;
        }

        CurrentPageNumber = target;
        await LoadPageSentencesAsync();
        await RenderCurrentPageAsync();
    }

    private void CreateLink()
    {
        if (Document is null || SelectedSentence is null)
        {
            return;
        }

        _contentNavigationService.NavigateTo(ContentNavigationConstant.LinkEditor,
            new LinkEditorContext
            {
                SourceDocument = Document,
                SourceSentence = SelectedSentence
            });
    }

    private async Task OpenLinkAsync(SentenceLinkView link)
    {
        if (link is null)
        {
            return;
        }

        var document = await _documentStorage.GetByIdAsync(link.ToDocumentId);
        if (document is null)
        {
            StatusText = "目标文档已不存在";
            return;
        }

        _contentNavigationService.NavigateTo(ContentNavigationConstant.Document,
            new DocumentOpenRequest
            {
                Document = document,
                PageNumber = link.ToPageNumber,
                SentenceId = link.ToSentenceId
            });
    }

    private async Task SearchAsync()
    {
        SearchResults.Clear();
        if (Document is null || string.IsNullOrWhiteSpace(SearchText))
        {
            return;
        }

        var keyword = SearchText.Trim();
        var blocks = await _documentStorage.GetBlocksAsync(Document.Id);
        foreach (var block in blocks)
        {
            var index = block.Text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                continue;
            }

            var start = Math.Max(0, index - 24);
            var length = Math.Min(block.Text.Length - start, keyword.Length + 48);
            SearchResults.Add(new DocumentSearchResult
            {
                PageNumber = block.PageNumber,
                Snippet = block.Text.Substring(start, length).Trim()
            });

            if (SearchResults.Count >= 50)
            {
                break;
            }
        }
    }

    private void UpdateHighlight()
    {
        HasHighlight = false;
        OnPropertyChanged(nameof(HasHighlight));

        if (SelectedSentence is null || CurrentPage is null)
        {
            return;
        }

        var block = _blocks.FirstOrDefault(item => item.Id == SelectedSentence.BlockId)
                    ?? _blocks.FirstOrDefault(item =>
                        item.PageNumber == SelectedSentence.PageNumber &&
                        item.BlockOrder == SelectedSentence.BlockOrder);

        if (block is null)
        {
            return;
        }

        var scaleX = PageDisplayWidth / CurrentPage.Width;
        var scaleY = PageDisplayHeight / CurrentPage.Height;
        HighlightX = block.X * scaleX;
        HighlightY = (CurrentPage.Height - block.Y - block.Height) * scaleY;
        HighlightWidth = block.Width * scaleX;
        HighlightHeight = block.Height * scaleY;
        HasHighlight = true;

        OnPropertyChanged(nameof(HighlightX));
        OnPropertyChanged(nameof(HighlightY));
        OnPropertyChanged(nameof(HighlightWidth));
        OnPropertyChanged(nameof(HighlightHeight));
        OnPropertyChanged(nameof(HasHighlight));
    }
}
