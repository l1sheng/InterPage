using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using InterPage.Library.Helpers;
using InterPage.Library.Models;
using InterPage.Library.Services;

namespace InterPage.Library.ViewModels;

public class DocumentViewModel : ViewModelBase
{
    private const int BasePageWidth = 560;
    private const double SelectionButtonWidth = 96;

    private readonly IDocumentStorage _documentStorage;
    private readonly IPdfPageRenderer _pageRenderer;
    private readonly IPdfDocumentReader _documentReader;
    private readonly ISentenceLinkStorage _linkStorage;
    private readonly IContentNavigationService _contentNavigationService;
    private readonly LinkSidebarViewModel _linkSidebar;

    private DocumentRecord _document;
    private int _loadVersion;
    private IReadOnlyList<DocumentPageRecord> _pages = Array.Empty<DocumentPageRecord>();
    private IReadOnlyList<DocumentBlockRecord> _blocks = Array.Empty<DocumentBlockRecord>();
    private IReadOnlyList<PdfTextCharacter> _pageCharacters = Array.Empty<PdfTextCharacter>();
    private readonly List<PageTextChar> _pageChars = new();
    private int _selectionStart = -1;
    private int _selectionEnd = -1;
    private bool _hasTextSelection;
    private string _selectionText = string.Empty;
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
        IContentNavigationService contentNavigationService,
        LinkSidebarViewModel linkSidebar)
    {
        _documentStorage = documentStorage;
        _pageRenderer = pageRenderer;
        _documentReader = documentReader;
        _linkStorage = linkStorage;
        _contentNavigationService = contentNavigationService;
        _linkSidebar = linkSidebar;
        _linkSidebar.Saved += (_, _) => _ = RefreshLinksAsync();
        _linkSidebar.LinkActivated += (_, link) =>
        {
            _linkSidebar.Close();
            _ = OpenLinkAsync(link);
        };

        PreviousPageCommand = new AsyncRelayCommand(GoPreviousAsync, () => CanGoPrevious);
        NextPageCommand = new AsyncRelayCommand(GoNextAsync, () => CanGoNext);
        ZoomInCommand = new RelayCommand(() => ZoomPercent += 25, () => ZoomPercent < 200);
        ZoomOutCommand = new RelayCommand(() => ZoomPercent -= 25, () => ZoomPercent > 75);
        SearchCommand = new AsyncRelayCommand(SearchAsync);
        CreateLinkCommand = new AsyncRelayCommand(CreateLinkAsync, () => HasSelection);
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

    public ObservableCollection<SentenceHitArea> SentenceAreas { get; } = new();

    public ObservableCollection<SelectionRect> SelectionRects { get; } = new();

    public ObservableCollection<SentenceLinkView> Links { get; } = new();

    public ObservableCollection<LinkAnchorAnnotation> AnchorAnnotations { get; } = new();

    public LinkSidebarViewModel LinkSidebar => _linkSidebar;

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

    public void SetPageFromWeb(int pageNumber)
    {
        if (PageCount == 0)
        {
            return;
        }

        CurrentPageNumber = Math.Clamp(pageNumber, 1, PageCount);
    }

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
                BuildPageTextMap();
                BuildSentenceAreas();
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
                if (value is not null)
                {
                    ClearTextSelectionCore();
                }

                OnPropertyChanged(nameof(CanCreateLink));
                OnPropertyChanged(nameof(HasSelection));
                OnPropertyChanged(nameof(HasTextSelection));
                CreateLinkCommand.NotifyCanExecuteChanged();
                UpdateHighlight();
            }
        }
    }

    public bool CanCreateLink => HasSelection;

    public bool HasSelection => HasTextSelection || SelectedSentence is not null;

    public bool HasTextSelection => _hasTextSelection;

    public string SelectionText => _selectionText;

    public double SelectionButtonX { get; private set; }

    public double SelectionButtonY { get; private set; }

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

    public IAsyncRelayCommand CreateLinkCommand { get; }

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

        var document = Document;
        var version = ++_loadVersion;
        IsLoading = true;
        StatusText = "正在加载 PDF…";

        try
        {
            var pages = await _documentStorage.GetPagesAsync(document.Id) ??
                        Array.Empty<DocumentPageRecord>();
            var blocks = await _documentStorage.GetBlocksAsync(document.Id) ??
                         Array.Empty<DocumentBlockRecord>();
            if (!IsCurrentLoad(document, version))
            {
                return;
            }

            _pages = pages;
            _blocks = blocks;
            OnPropertyChanged(nameof(PageCount));
            OnPropertyChanged(nameof(PageIndicator));
            OnPropertyChanged(nameof(CanGoNext));

            var outline = await _documentReader.ReadOutlineAsync(document.FilePath);
            if (!IsCurrentLoad(document, version))
            {
                return;
            }

            Outline.Clear();
            foreach (var item in outline)
            {
                Outline.Add(item);
            }

            CurrentPageNumber = _pages.Count == 0
                ? 0
                : Math.Clamp(_pendingPageNumber, 1, _pages.Count);

            await LoadPageSentencesAsync(document, version);
            if (!IsCurrentLoad(document, version))
            {
                return;
            }

            await RefreshLinksAsync();
            if (!IsCurrentLoad(document, version))
            {
                return;
            }

            await RenderCurrentPageAsync(version);
            if (!IsCurrentLoad(document, version))
            {
                return;
            }

            if (_pendingSentenceId > 0)
            {
                SelectedSentence = CurrentSentences.FirstOrDefault(
                    sentence => sentence.Id == _pendingSentenceId);
                _pendingSentenceId = 0;
            }

            StatusText = _pages.Count == 0
                ? "PDF 没有可读取的页面"
                : $"{document.StatusText} · {PageCount} 页";
        }
        catch (Exception exception)
        {
            if (IsCurrentLoad(document, version))
            {
                StatusText = "加载失败：" + exception.Message;
            }
        }
        finally
        {
            if (IsCurrentLoad(document, version))
            {
                IsLoading = false;
            }
        }
    }

    private bool IsCurrentLoad(DocumentRecord document, int version)
    {
        return version == _loadVersion && ReferenceEquals(Document, document);
    }

    public async Task RefreshLinksAsync()
    {
        if (Document is null)
        {
            return;
        }

        var documentId = Document.Id;
        var links = await _linkStorage.GetForDocumentAsync(documentId);
        if (Document?.Id != documentId)
        {
            return;
        }

        Links.Clear();
        foreach (var link in links)
        {
            if (link.ToDocumentId == documentId)
            {
                link.OtherDocumentId = link.FromDocumentId;
                link.OtherSentenceId = link.FromSentenceId;
                link.OtherDocumentTitle = link.FromDocumentTitle;
                link.OtherPageNumber = link.FromPageNumber;
                link.OtherText = link.FromText;
            }
            else
            {
                link.OtherDocumentId = link.ToDocumentId;
                link.OtherSentenceId = link.ToSentenceId;
                link.OtherDocumentTitle = link.ToDocumentTitle;
                link.OtherPageNumber = link.ToPageNumber;
                link.OtherText = link.ToText;
            }

            Links.Add(link);
        }

        AnchorAnnotations.Clear();
        foreach (var anchor in LinkAnnotationBuilder.Build(Links, documentId))
        {
            AnchorAnnotations.Add(anchor);
        }
    }

    public Task ShowLinksForSentenceAsync(int sentenceId)
    {
        return _linkSidebar.OpenExistingLinksAsync(sentenceId);
    }

    private Task LoadPageSentencesAsync()
    {
        return Document is null
            ? Task.CompletedTask
            : LoadPageSentencesAsync(Document, _loadVersion);
    }

    private async Task LoadPageSentencesAsync(DocumentRecord document, int version)
    {
        if (version != _loadVersion)
        {
            return;
        }

        CurrentSentences.Clear();
        ClearTextSelectionCore();
        SelectedSentence = null;

        if (CurrentPageNumber <= 0)
        {
            return;
        }

        var pageNumber = CurrentPageNumber;
        var sentences = await _documentStorage.GetSentencesAsync(document.Id, pageNumber);
        if (!IsCurrentLoad(document, version) || CurrentPageNumber != pageNumber)
        {
            return;
        }

        foreach (var sentence in sentences)
        {
            CurrentSentences.Add(sentence);
        }

        try
        {
            _pageCharacters = await _documentReader.ReadPageCharactersAsync(
                document.FilePath, pageNumber) ?? Array.Empty<PdfTextCharacter>();
        }
        catch
        {
            _pageCharacters = Array.Empty<PdfTextCharacter>();
        }

        if (!IsCurrentLoad(document, version) || CurrentPageNumber != pageNumber)
        {
            return;
        }

        BuildPageTextMap();
        BuildSentenceAreas();
    }

    private async Task RenderCurrentPageAsync(int version = -1)
    {
        if (Document is null || CurrentPageNumber <= 0)
        {
            PageImage = null;
            UpdateHighlight();
            return;
        }

        var document = Document;
        var pageNumber = CurrentPageNumber;
        try
        {
            var image = await _pageRenderer.RenderPageAsync(
                document.FilePath, pageNumber);
            if ((version >= 0 && version != _loadVersion) ||
                !ReferenceEquals(Document, document) ||
                CurrentPageNumber != pageNumber)
            {
                return;
            }

            PageImage = image;
            OnPropertyChanged(nameof(PageDisplayHeight));
            BuildPageTextMap();
            BuildSentenceAreas();
            UpdateHighlight();
        }
        catch (Exception exception)
        {
            if (version >= 0 && version != _loadVersion)
            {
                return;
            }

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

    private async Task OpenLinkAsync(SentenceLinkView link)
    {
        if (link is null)
        {
            return;
        }

        var documentId = link.OtherDocumentId > 0
            ? link.OtherDocumentId
            : link.ToDocumentId;
        var pageNumber = link.OtherDocumentId > 0
            ? link.OtherPageNumber
            : link.ToPageNumber;

        var document = await _documentStorage.GetByIdAsync(documentId);
        if (document is null)
        {
            StatusText = "目标文档已不存在";
            return;
        }

        _contentNavigationService.NavigateTo(ContentNavigationConstant.Document,
            new DocumentOpenRequest
            {
                Document = document,
                PageNumber = link.OtherDocumentId > 0
                    ? Math.Max(1, pageNumber)
                    : Math.Max(1, link.ToPageNumber),
                SentenceId = link.OtherDocumentId > 0
                    ? link.OtherSentenceId
                    : link.ToSentenceId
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

    public SentenceRecord FindSentenceAt(double x, double y)
    {
        return SentenceAreas
            .Where(area => x >= area.X - 2 &&
                           x <= area.X + area.Width + 2 &&
                           y >= area.Y - 2 &&
                           y <= area.Y + area.Height + 2)
            .OrderBy(area => area.Y)
            .Select(area => area.Sentence)
            .FirstOrDefault();
    }

    public bool BeginTextSelection(double x, double y)
    {
        var index = FindCharIndexAt(x, y);
        if (index < 0)
        {
            return false;
        }

        SelectedSentence = null;
        _selectionStart = index;
        _selectionEnd = index;
        _hasTextSelection = true;
        UpdateTextSelection();
        return true;
    }

    public bool ExtendTextSelection(double x, double y)
    {
        if (!_hasTextSelection || _selectionStart < 0)
        {
            return false;
        }

        var index = FindCharIndexAt(x, y);
        if (index < 0)
        {
            return false;
        }

        _selectionEnd = index;
        UpdateTextSelection();
        return true;
    }

    public void ClearTextSelection()
    {
        ClearTextSelectionCore();
        SelectionRects.Clear();
        HasHighlight = false;
        OnPropertyChanged(nameof(HasHighlight));
        OnPropertyChanged(nameof(HasTextSelection));
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(CanCreateLink));
        OnPropertyChanged(nameof(SelectionText));
        CreateLinkCommand.NotifyCanExecuteChanged();
    }

    public void ClearSelection()
    {
        SelectedSentence = null;
        ClearTextSelection();
    }

    private void ClearTextSelectionCore()
    {
        _selectionStart = -1;
        _selectionEnd = -1;
        _hasTextSelection = false;
        _selectionText = string.Empty;
        SelectionRects.Clear();
    }

    private int FindCharIndexAt(double x, double y)
    {
        for (var index = 0; index < _pageChars.Count; index++)
        {
            var item = _pageChars[index];
            if (x >= item.X - 2 &&
                x <= item.X + item.Width + 2 &&
                y >= item.Y - 2 &&
                y <= item.Y + item.Height + 2)
            {
                return index;
            }
        }

        return -1;
    }

    private void BuildPageTextMap()
    {
        _pageChars.Clear();

        if (CurrentPage is null || CurrentPage.Width <= 0 || CurrentPage.Height <= 0)
        {
            return;
        }

        var scaleX = PageDisplayWidth / CurrentPage.Width;
        var scaleY = PageDisplayHeight / CurrentPage.Height;

        if (_pageCharacters.Count > 0)
        {
            foreach (var glyph in _pageCharacters)
            {
                if (string.IsNullOrEmpty(glyph.Text))
                {
                    continue;
                }

                var block = FindBlockFor(glyph);
                if (block is null || block.Text.Length == 0)
                {
                    continue;
                }

                var characters = glyph.Text.ToCharArray();
                var characterWidth = glyph.Width / characters.Length;

                for (var index = 0; index < characters.Length; index++)
                {
                    var offset = Math.Clamp(
                        (int)((glyph.X - block.X) / Math.Max(1, block.Width) * block.Text.Length),
                        0,
                        block.Text.Length - 1);

                    _pageChars.Add(new PageTextChar
                    {
                        Block = block,
                        Offset = offset,
                        Character = characters[index],
                        X = (glyph.X + index * characterWidth) * scaleX,
                        Y = (CurrentPage.Height - glyph.Y - glyph.Height) * scaleY,
                        Width = Math.Max(1, characterWidth * scaleX),
                        Height = Math.Max(1, glyph.Height * scaleY)
                    });
                }
            }

            return;
        }

        foreach (var block in _blocks
                     .Where(item => item.PageNumber == CurrentPageNumber)
                     .OrderBy(item => item.BlockOrder))
        {
            if (block.Text.Length == 0)
            {
                continue;
            }

            var charWidth = block.Width / block.Text.Length;
            var y = (CurrentPage.Height - block.Y - block.Height) * scaleY;

            for (var index = 0; index < block.Text.Length; index++)
            {
                _pageChars.Add(new PageTextChar
                {
                    Block = block,
                    Offset = index,
                    Character = block.Text[index],
                    X = (block.X + index * charWidth) * scaleX,
                    Y = y,
                    Width = Math.Max(1, charWidth * scaleX),
                    Height = Math.Max(1, block.Height * scaleY)
                });
            }
        }
    }

    private DocumentBlockRecord FindBlockFor(PdfTextCharacter glyph)
    {
        return _blocks
                   .Where(item => item.PageNumber == CurrentPageNumber)
                   .FirstOrDefault(item =>
                       glyph.Y >= item.Y - 3 &&
                       glyph.Y <= item.Y + item.Height + 3)
               ?? _blocks.FirstOrDefault(item => item.PageNumber == CurrentPageNumber);
    }

    private void UpdateTextSelection()
    {
        if (!_hasTextSelection || _pageChars.Count == 0)
        {
            return;
        }

        var start = Math.Clamp(Math.Min(_selectionStart, _selectionEnd), 0, _pageChars.Count - 1);
        var end = Math.Clamp(Math.Max(_selectionStart, _selectionEnd), 0, _pageChars.Count - 1);

        var builder = new StringBuilder();
        var previousBlockId = -1;
        for (var index = start; index <= end; index++)
        {
            var item = _pageChars[index];
            if (previousBlockId >= 0 && item.Block.Id != previousBlockId)
            {
                builder.Append('\n');
            }

            builder.Append(item.Character);
            previousBlockId = item.Block.Id;
        }

        _selectionText = builder.ToString();
        var selected = _pageChars.Skip(start).Take(end - start + 1).ToList();
        var left = selected.Min(item => item.X);
        var top = selected.Min(item => item.Y);
        var right = selected.Max(item => item.X + item.Width);
        var bottom = selected.Max(item => item.Y + item.Height);

        SelectionRects.Clear();
        foreach (var line in selected.GroupBy(item => new
                 {
                     item.Block.Id,
                     Y = Math.Round(item.Y, 1)
                 }))
        {
            var lineLeft = line.Min(item => item.X);
            var lineTop = line.Min(item => item.Y);
            var lineRight = line.Max(item => item.X + item.Width);
            var lineBottom = line.Max(item => item.Y + item.Height);

            SelectionRects.Add(new SelectionRect
            {
                X = lineLeft,
                Y = lineTop,
                Width = Math.Max(2, lineRight - lineLeft),
                Height = Math.Max(2, lineBottom - lineTop)
            });
        }

        HighlightX = left;
        HighlightY = top;
        HighlightWidth = Math.Max(2, right - left);
        HighlightHeight = Math.Max(2, bottom - top);
        HasHighlight = true;

        SelectionButtonX = Math.Clamp(
            left + (right - left) / 2 - SelectionButtonWidth / 2,
            4,
            Math.Max(4, PageDisplayWidth - SelectionButtonWidth - 4));
        SelectionButtonY = Math.Max(4, top - 40);

        OnPropertyChanged(nameof(HasTextSelection));
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(CanCreateLink));
        OnPropertyChanged(nameof(SelectionText));
        OnPropertyChanged(nameof(SelectionButtonX));
        OnPropertyChanged(nameof(SelectionButtonY));
        CreateLinkCommand.NotifyCanExecuteChanged();
        NotifyHighlight();
    }

    public async Task CreateLinkFromWebSelectionAsync(string text, int pageNumber)
    {
        if (Document is null || string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var block = _blocks.FirstOrDefault(item => item.PageNumber == pageNumber)
                    ?? _blocks.FirstOrDefault();
        if (block is null)
        {
            StatusText = "当前页面没有可用的文本块";
            return;
        }

        var anchor = await _documentStorage.AddAnchorAsync(new SentenceRecord
        {
            DocumentId = Document.Id,
            PageNumber = pageNumber,
            BlockId = block.Id,
            BlockOrder = block.BlockOrder,
            SentenceOrder = 1_000_000,
            Text = text.Trim(),
            StartOffset = 0,
            EndOffset = text.Trim().Length,
            TextHash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(text.Trim())))
        });

        await _linkSidebar.OpenAsync(Document, anchor);
    }

    private async Task CreateLinkAsync()
    {
        if (Document is null)
        {
            return;
        }

        SentenceRecord anchor;
        if (HasTextSelection && _pageChars.Count > 0)
        {
            var start = Math.Clamp(Math.Min(_selectionStart, _selectionEnd), 0, _pageChars.Count - 1);
            var end = Math.Clamp(Math.Max(_selectionStart, _selectionEnd), 0, _pageChars.Count - 1);
            var first = _pageChars[start];
            var last = _pageChars[end];
            var text = SelectionText.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            anchor = await _documentStorage.AddAnchorAsync(new SentenceRecord
            {
                DocumentId = Document.Id,
                PageNumber = CurrentPageNumber,
                BlockId = first.Block.Id,
                BlockOrder = first.Block.BlockOrder,
                SentenceOrder = 1_000_000,
                Text = text,
                StartOffset = first.Offset,
                EndOffset = last.Offset + 1,
                TextHash = Convert.ToHexString(
                    SHA256.HashData(Encoding.UTF8.GetBytes(text)))
            });
        }
        else
        {
            anchor = SelectedSentence;
        }

        if (anchor is null)
        {
            return;
        }

        await _linkSidebar.OpenAsync(Document, anchor);
    }

    public bool SelectSentenceAt(double x, double y)
    {
        var sentence = FindSentenceAt(x, y);
        if (sentence is null)
        {
            return false;
        }

        SelectedSentence = sentence;
        return true;
    }

    private void BuildSentenceAreas()
    {
        SentenceAreas.Clear();

        if (CurrentPage is null || CurrentPage.Width <= 0 || CurrentPage.Height <= 0)
        {
            return;
        }

        var scaleX = PageDisplayWidth / CurrentPage.Width;
        var scaleY = PageDisplayHeight / CurrentPage.Height;

        foreach (var sentence in CurrentSentences)
        {
            var block = _blocks.FirstOrDefault(item => item.Id == sentence.BlockId)
                        ?? _blocks.FirstOrDefault(item =>
                            item.PageNumber == sentence.PageNumber &&
                            item.BlockOrder == sentence.BlockOrder);

            if (block is null || block.Text.Length == 0)
            {
                continue;
            }

            var start = Math.Clamp(sentence.StartOffset, 0, block.Text.Length);
            var end = Math.Clamp(sentence.EndOffset, start, block.Text.Length);
            var startRatio = start / (double)block.Text.Length;
            var endRatio = end / (double)block.Text.Length;

            SentenceAreas.Add(new SentenceHitArea
            {
                Sentence = sentence,
                X = (block.X + block.Width * startRatio) * scaleX,
                Y = (CurrentPage.Height - block.Y - block.Height) * scaleY,
                Width = Math.Max(8, block.Width * (endRatio - startRatio) * scaleX),
                Height = Math.Max(8, block.Height * scaleY)
            });
        }
    }

    private void UpdateHighlight()
    {
        HasHighlight = false;
        OnPropertyChanged(nameof(HasHighlight));

        if (HasTextSelection)
        {
            UpdateTextSelection();
            return;
        }

        SelectionRects.Clear();

        if (SelectedSentence is null || CurrentPage is null)
        {
            return;
        }

        var area = SentenceAreas.FirstOrDefault(item =>
            item.Sentence.Id == SelectedSentence.Id);

        if (area is not null)
        {
            HighlightX = area.X;
            HighlightY = area.Y;
            HighlightWidth = area.Width;
            HighlightHeight = area.Height;
            SelectionRects.Add(new SelectionRect
            {
                X = area.X,
                Y = area.Y,
                Width = area.Width,
                Height = area.Height
            });
            UpdateSelectionButton(area);
            HasHighlight = true;
            NotifyHighlight();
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
        var fallback = new SentenceHitArea
        {
            Sentence = SelectedSentence,
            X = block.X * scaleX,
            Y = (CurrentPage.Height - block.Y - block.Height) * scaleY,
            Width = block.Width * scaleX,
            Height = block.Height * scaleY
        };

        HighlightX = fallback.X;
        HighlightY = fallback.Y;
        HighlightWidth = fallback.Width;
        HighlightHeight = fallback.Height;
        SelectionRects.Add(new SelectionRect
        {
            X = fallback.X,
            Y = fallback.Y,
            Width = fallback.Width,
            Height = fallback.Height
        });
        UpdateSelectionButton(fallback);
        HasHighlight = true;
        NotifyHighlight();
    }

    private void UpdateSelectionButton(SentenceHitArea area)
    {
        SelectionButtonX = Math.Clamp(
            area.X + area.Width / 2 - SelectionButtonWidth / 2,
            4,
            Math.Max(4, PageDisplayWidth - SelectionButtonWidth - 4));
        SelectionButtonY = Math.Max(4, area.Y - 40);

        OnPropertyChanged(nameof(SelectionButtonX));
        OnPropertyChanged(nameof(SelectionButtonY));
    }

    private void NotifyHighlight()
    {
        OnPropertyChanged(nameof(HighlightX));
        OnPropertyChanged(nameof(HighlightY));
        OnPropertyChanged(nameof(HighlightWidth));
        OnPropertyChanged(nameof(HighlightHeight));
        OnPropertyChanged(nameof(HasHighlight));
    }
}
