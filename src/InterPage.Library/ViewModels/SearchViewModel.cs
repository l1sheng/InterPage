using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using InterPage.Library.Models;
using InterPage.Library.Services;

namespace InterPage.Library.ViewModels;

public class SearchViewModel : ViewModelBase
{
    private readonly ISearchService _searchService;
    private readonly IDocumentStorage _documentStorage;
    private readonly IContentNavigationService _contentNavigationService;

    private string _searchText = string.Empty;
    private string _statusText = "输入关键词开始搜索";
    private bool _isBusy;

    public SearchViewModel(ISearchService searchService,
        IDocumentStorage documentStorage,
        IContentNavigationService contentNavigationService)
    {
        _searchService = searchService;
        _documentStorage = documentStorage;
        _contentNavigationService = contentNavigationService;

        SearchCommand = new AsyncRelayCommand(SearchAsync, () => !IsBusy);
        OpenResultCommand = new AsyncRelayCommand<SearchResultItem>(OpenResultAsync);
    }

    public ObservableCollection<SearchResultItem> Results { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                SearchCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string ResultCountText => Results.Count == 0 ? string.Empty : $"共 {Results.Count} 条结果";

    public override string PageTitle => "搜索";

    public string Description => "搜索文档标题、正文句子和知识图谱关键词。";

    public IAsyncRelayCommand SearchCommand { get; }

    public IAsyncRelayCommand<SearchResultItem> OpenResultCommand { get; }

    public override void SetParameter(object parameter)
    {
        if (parameter is string keyword)
        {
            SearchText = keyword;
            _ = SearchAsync();
        }
    }

    public async Task SearchAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            Results.Clear();
            OnPropertyChanged(nameof(ResultCountText));
            StatusText = "请输入关键词";
            return;
        }

        IsBusy = true;
        StatusText = "搜索中…";

        try
        {
            var results = await _searchService.SearchAsync(SearchText.Trim());
            Results.Clear();
            foreach (var result in results)
            {
                Results.Add(result);
            }

            OnPropertyChanged(nameof(ResultCountText));
            StatusText = Results.Count == 0
                ? "没有找到匹配内容"
                : $"找到 {Results.Count} 条结果";
        }
        catch (Exception exception)
        {
            StatusText = "搜索失败：" + exception.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OpenResultAsync(SearchResultItem result)
    {
        if (result is null || result.DocumentId <= 0)
        {
            return;
        }

        var document = await _documentStorage.GetByIdAsync(result.DocumentId);
        if (document is null)
        {
            StatusText = "目标文档已不存在";
            return;
        }

        _contentNavigationService.NavigateTo(ContentNavigationConstant.Document,
            new DocumentOpenRequest
            {
                Document = document,
                PageNumber = Math.Max(1, result.PageNumber),
                SentenceId = result.SentenceId
            });
    }
}
