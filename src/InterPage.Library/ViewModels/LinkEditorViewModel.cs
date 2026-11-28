using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using InterPage.Library.Models;
using InterPage.Library.Services;

namespace InterPage.Library.ViewModels;

public class LinkEditorViewModel : ViewModelBase
{
    private readonly ISentenceLinkStorage _linkStorage;
    private readonly IDocumentStorage _documentStorage;
    private readonly IContentNavigationService _contentNavigationService;

    private DocumentRecord _sourceDocument;
    private SentenceRecord _sourceSentence;
    private string _searchText = string.Empty;
    private string _statusText = "输入关键词，搜索目标句子";
    private SentenceSearchResult _selectedTarget;
    private string _selectedRelationType = "解释";
    private string _note = string.Empty;

    public LinkEditorViewModel(ISentenceLinkStorage linkStorage,
        IDocumentStorage documentStorage,
        IContentNavigationService contentNavigationService)
    {
        _linkStorage = linkStorage;
        _documentStorage = documentStorage;
        _contentNavigationService = contentNavigationService;

        SearchCommand = new AsyncRelayCommand(SearchAsync);
        SaveCommand = new AsyncRelayCommand(SaveAsync, () => SelectedTarget is not null);
        CancelCommand = new RelayCommand(() => _contentNavigationService.GoBack());
    }

    public ObservableCollection<SentenceSearchResult> SearchResults { get; } = new();

    public IReadOnlyList<string> RelationTypes { get; } = new[]
    {
        "解释", "前置", "例子", "对比", "引用"
    };

    public string SourceText => SourceSentence?.Text ?? string.Empty;

    public string SourceDocumentTitle => SourceDocument?.Title ?? string.Empty;

    public SentenceRecord SourceSentence
    {
        get => _sourceSentence;
        private set
        {
            if (SetProperty(ref _sourceSentence, value))
            {
                OnPropertyChanged(nameof(SourceText));
            }
        }
    }

    public DocumentRecord SourceDocument
    {
        get => _sourceDocument;
        private set
        {
            if (SetProperty(ref _sourceDocument, value))
            {
                OnPropertyChanged(nameof(SourceDocumentTitle));
            }
        }
    }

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

    public SentenceSearchResult SelectedTarget
    {
        get => _selectedTarget;
        set
        {
            if (SetProperty(ref _selectedTarget, value))
            {
                SaveCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string SelectedRelationType
    {
        get => _selectedRelationType;
        set => SetProperty(ref _selectedRelationType, value);
    }

    public string Note
    {
        get => _note;
        set => SetProperty(ref _note, value);
    }

    public override string PageTitle => "建立句子关联";

    public IAsyncRelayCommand SearchCommand { get; }

    public IAsyncRelayCommand SaveCommand { get; }

    public IRelayCommand CancelCommand { get; }

    public override void SetParameter(object parameter)
    {
        if (parameter is not LinkEditorContext context)
        {
            return;
        }

        SourceDocument = context.SourceDocument;
        SourceSentence = context.SourceSentence;
        SearchText = string.Empty;
        Note = string.Empty;
        SearchResults.Clear();
        SelectedTarget = null;
        StatusText = "输入关键词，搜索目标句子";
    }

    private async Task SearchAsync()
    {
        SearchResults.Clear();
        SelectedTarget = null;

        if (string.IsNullOrWhiteSpace(SearchText))
        {
            StatusText = "请输入关键词";
            return;
        }

        var hits = await _documentStorage.SearchSentencesAsync(SearchText.Trim());
        foreach (var hit in hits)
        {
            SearchResults.Add(hit);
        }

        StatusText = SearchResults.Count == 0
            ? "没有找到匹配句子"
            : $"找到 {SearchResults.Count} 个候选句子";
    }

    private async Task SaveAsync()
    {
        if (SourceSentence is null || SelectedTarget is null)
        {
            return;
        }

        if (SourceSentence.Id == SelectedTarget.Id)
        {
            StatusText = "不能关联到句子自身";
            return;
        }

        try
        {
            await _linkStorage.AddAsync(new SentenceLinkRecord
            {
                FromSentenceId = SourceSentence.Id,
                ToSentenceId = SelectedTarget.Id,
                RelationType = SelectedRelationType,
                Note = Note.Trim(),
                IsManual = true,
                CreatedAt = DateTime.Now
            });

            StatusText = "关联已保存";
            _contentNavigationService.GoBack();
        }
        catch (Exception exception)
        {
            StatusText = "保存失败：" + exception.Message;
        }
    }
}
