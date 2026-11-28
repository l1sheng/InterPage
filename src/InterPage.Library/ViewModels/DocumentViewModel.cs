using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using InterPage.Library.Models;
using InterPage.Library.Services;

namespace InterPage.Library.ViewModels;

public class DocumentViewModel : ViewModelBase
{
    private const int BasePageWidth = 640;

    private readonly IDocumentStorage _documentStorage;
    private readonly IPdfPageRenderer _pageRenderer;
    private readonly IPdfDocumentReader _documentReader;

    private DocumentRecord _document;
    private IReadOnlyList<DocumentPageRecord> _pages = Array.Empty<DocumentPageRecord>();
    private byte[] _pageImage;
    private int _currentPageNumber;
    private int _zoomPercent = 100;
    private bool _isLoading;
    private string _statusText = "未选择文档";
    private string _searchText = string.Empty;
    private PdfOutlineItem _selectedOutlineItem;
    private DocumentSearchResult _selectedSearchResult;

    public DocumentViewModel(IDocumentStorage documentStorage,
        IPdfPageRenderer pageRenderer,
        IPdfDocumentReader documentReader)
    {
        _documentStorage = documentStorage;
        _pageRenderer = pageRenderer;
        _documentReader = documentReader;

        PreviousPageCommand = new AsyncRelayCommand(GoPreviousAsync, () => CanGoPrevious);
        NextPageCommand = new AsyncRelayCommand(GoNextAsync, () => CanGoNext);
        ZoomInCommand = new RelayCommand(() => ZoomPercent += 25, () => ZoomPercent < 200);
        ZoomOutCommand = new RelayCommand(() => ZoomPercent -= 25, () => ZoomPercent > 75);
        SearchCommand = new AsyncRelayCommand(SearchAsync);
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
                OnPropertyChanged(nameof(PageCount));
                OnPropertyChanged(nameof(PageTitle));
                OnPropertyChanged(nameof(StatusText));
            }
        }
    }

    public ObservableCollection<PdfOutlineItem> Outline { get; } = new();

    public ObservableCollection<DocumentSearchResult> SearchResults { get; } = new();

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
                ZoomInCommand.NotifyCanExecuteChanged();
                ZoomOutCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public double PageDisplayWidth => BasePageWidth * ZoomPercent / 100.0;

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

    public string Title => Document?.Title ?? "文档";

    public string FilePath => Document?.FilePath ?? string.Empty;

    public override string PageTitle => Title;

    public IAsyncRelayCommand PreviousPageCommand { get; }

    public IAsyncRelayCommand NextPageCommand { get; }

    public IRelayCommand ZoomInCommand { get; }

    public IRelayCommand ZoomOutCommand { get; }

    public IAsyncRelayCommand SearchCommand { get; }

    public override void SetParameter(object parameter)
    {
        Document = parameter as DocumentRecord;
        if (Document is not null)
        {
            _ = LoadAsync();
        }
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        StatusText = "正在加载 PDF…";

        try
        {
            _pages = await _documentStorage.GetPagesAsync(Document.Id);
            OnPropertyChanged(nameof(PageCount));
            OnPropertyChanged(nameof(PageIndicator));
            OnPropertyChanged(nameof(CanGoNext));
            Outline.Clear();
            foreach (var item in await _documentReader.ReadOutlineAsync(Document.FilePath))
            {
                Outline.Add(item);
            }

            CurrentPageNumber = _pages.Count > 0 ? 1 : 0;
            await RenderCurrentPageAsync();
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

    private async Task RenderCurrentPageAsync()
    {
        if (Document is null || CurrentPageNumber <= 0)
        {
            PageImage = null;
            return;
        }

        try
        {
            PageImage = await _pageRenderer.RenderPageAsync(
                Document.FilePath, CurrentPageNumber);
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
        await RenderCurrentPageAsync();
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
}
