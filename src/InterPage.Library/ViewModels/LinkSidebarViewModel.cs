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

/// <summary>
/// 阅读器右侧关联流程：
/// 候选文件 → 打开双屏 → 在目标 PDF 中自由选文字 → 完成关联。
/// </summary>
public class LinkSidebarViewModel : ViewModelBase
{
    private readonly IDocumentStorage _documentStorage;
    private readonly ISentenceLinkStorage _linkStorage;
    private readonly IAlertService _alertService;

    private DocumentRecord _sourceDocument;
    private SentenceRecord _sourceSentence;
    private DocumentRecord _selectedCandidateDocument;
    private DocumentRecord _targetDocument;
    private string _selectedRelationType = "解释";
    private string _note = string.Empty;
    private string _statusText = "选择一个候选文件";
    private bool _isOpen;
    private bool _isSplitView;
    private bool _isExistingLinksMode;
    private bool _isBusy;
    private string _existingSentenceText = string.Empty;
    private string _sidebarTitle = "建立关联";

    public LinkSidebarViewModel(IDocumentStorage documentStorage,
        ISentenceLinkStorage linkStorage,
        IAlertService alertService)
    {
        _documentStorage = documentStorage;
        _linkStorage = linkStorage;
        _alertService = alertService;
        CancelCommand = new RelayCommand(Close);
    }

    public event EventHandler Saved;

    public event EventHandler<DocumentRecord> TargetSelected;

    public event EventHandler<SentenceLinkView> LinkActivated;

    public ObservableCollection<DocumentRecord> CandidateDocuments { get; } = new();

    public ObservableCollection<SentenceLinkView> ExistingLinks { get; } = new();

    public ObservableCollection<LinkAnchorAnnotation> TargetAnchors { get; } = new();

    public IReadOnlyList<string> RelationTypes { get; } = new[]
    {
        "解释", "前置", "例子", "对比", "引用"
    };

    public DocumentRecord SourceDocument
    {
        get => _sourceDocument;
        private set
        {
            if (SetProperty(ref _sourceDocument, value))
            {
                OnPropertyChanged(nameof(SourceTitle));
            }
        }
    }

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

    public string SourceTitle => SourceDocument?.Title ?? string.Empty;

    public string SourceText => SourceSentence?.Text ?? string.Empty;

    public DocumentRecord SelectedCandidateDocument
    {
        get => _selectedCandidateDocument;
        set
        {
            if (SetProperty(ref _selectedCandidateDocument, value) && value is not null)
            {
                _ = OpenTargetAsync(value);
            }
        }
    }

    public DocumentRecord TargetDocument
    {
        get => _targetDocument;
        private set
        {
            if (SetProperty(ref _targetDocument, value))
            {
                OnPropertyChanged(nameof(TargetTitle));
            }
        }
    }

    public string TargetTitle => TargetDocument?.Title ?? string.Empty;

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

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public bool IsOpen
    {
        get => _isOpen;
        private set
        {
            if (SetProperty(ref _isOpen, value))
            {
                OnPropertyChanged(nameof(IsSidebarVisible));
            }
        }
    }

    public bool IsSplitView
    {
        get => _isSplitView;
        private set
        {
            if (SetProperty(ref _isSplitView, value))
            {
                OnPropertyChanged(nameof(IsSidebarVisible));
            }
        }
    }

    public bool IsSidebarVisible => IsOpen && !IsSplitView;

    public bool IsExistingLinksMode
    {
        get => _isExistingLinksMode;
        private set => SetProperty(ref _isExistingLinksMode, value);
    }

    public string ExistingSentenceText
    {
        get => _existingSentenceText;
        private set => SetProperty(ref _existingSentenceText, value);
    }

    public string SidebarTitle
    {
        get => _sidebarTitle;
        private set => SetProperty(ref _sidebarTitle, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public override string PageTitle => "建立关联";

    public IRelayCommand CancelCommand { get; }

    public async Task OpenAsync(DocumentRecord sourceDocument, SentenceRecord sourceSentence)
    {
        SourceDocument = sourceDocument;
        SourceSentence = sourceSentence;
        SelectedCandidateDocument = null;
        TargetDocument = null;
        ExistingLinks.Clear();
        CandidateDocuments.Clear();
        IsExistingLinksMode = false;
        SidebarTitle = "建立关联";
        Note = string.Empty;
        IsSplitView = false;
        IsOpen = true;
        IsBusy = true;
        StatusText = "正在加载候选文件…";

        try
        {
            var documents = await _documentStorage.GetAllAsync();
            foreach (var document in documents.Where(item => item.Id != sourceDocument.Id))
            {
                CandidateDocuments.Add(document);
            }

            StatusText = CandidateDocuments.Count == 0
                ? "没有其他候选文件"
                : $"找到 {CandidateDocuments.Count} 个候选文件";
        }
        catch (Exception exception)
        {
            StatusText = "加载候选文件失败：" + exception.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void Close()
    {
        IsOpen = false;
        IsSplitView = false;
        IsExistingLinksMode = false;
        CandidateDocuments.Clear();
        ExistingLinks.Clear();
        TargetAnchors.Clear();
        SelectedCandidateDocument = null;
        TargetDocument = null;
        StatusText = "已取消关联";
    }

    public async Task OpenExistingLinksAsync(int sentenceId)
    {
        var sentence = await _documentStorage.GetSentenceByIdAsync(sentenceId);
        if (sentence is null)
        {
            return;
        }

        ExistingSentenceText = sentence.Text;
        ExistingLinks.Clear();
        IsExistingLinksMode = true;
        SidebarTitle = "本句关联";
        IsOpen = true;
        IsSplitView = false;
        SourceDocument = null;
        SourceSentence = null;
        TargetDocument = null;

        foreach (var link in await _linkStorage.GetForSentenceAsync(sentenceId))
        {
            var incoming = link.ToSentenceId == sentenceId;
            if (incoming)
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

            ExistingLinks.Add(link);
        }

        StatusText = ExistingLinks.Count == 0
            ? "该句子还没有关联"
            : $"该句子有 {ExistingLinks.Count} 条关联";
    }

    public void ActivateLink(SentenceLinkView link)
    {
        LinkActivated?.Invoke(this, link);
    }

    public async Task DeleteLinkAsync(SentenceLinkView link)
    {
        if (link is null)
        {
            return;
        }

        try
        {
            await _linkStorage.DeleteAsync(link.Id);
            ExistingLinks.Remove(link);
            StatusText = ExistingLinks.Count == 0
                ? "关联已删除，当前句子没有其他关联"
                : $"关联已删除，还剩 {ExistingLinks.Count} 条";
            _alertService.Show("关联已删除", AlertKind.Success);
            Saved?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            StatusText = "删除失败：" + exception.Message;
            _alertService.Show("删除失败：" + exception.Message, AlertKind.Error);
        }
    }

    public async Task CompleteWithTargetSelectionAsync(string text, int pageNumber)
    {
        if (SourceSentence is null || TargetDocument is null || string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        try
        {
            var blocks = await _documentStorage.GetBlocksAsync(TargetDocument.Id);
            var block = blocks.FirstOrDefault(item => item.PageNumber == pageNumber)
                        ?? blocks.FirstOrDefault();
            if (block is null)
            {
                StatusText = "目标页面没有可用的文本块";
                return;
            }

            var target = await _documentStorage.AddAnchorAsync(new SentenceRecord
            {
                DocumentId = TargetDocument.Id,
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

            await _linkStorage.AddAsync(new SentenceLinkRecord
            {
                FromSentenceId = SourceSentence.Id,
                ToSentenceId = target.Id,
                RelationType = SelectedRelationType,
                Note = Note.Trim(),
                IsManual = true,
                CreatedAt = DateTime.Now
            });

            StatusText = "关联已保存";
            _alertService.Show("关联已保存", AlertKind.Success);
            Close();
            Saved?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            StatusText = "保存失败：" + exception.Message;
            _alertService.Show("保存失败：" + exception.Message, AlertKind.Error);
        }
    }

    private async Task OpenTargetAsync(DocumentRecord document)
    {
        TargetDocument = document;
        IsOpen = false;
        IsSplitView = true;
        StatusText = "在右侧目标 PDF 中选择文字";

        TargetAnchors.Clear();
        foreach (var anchor in LinkAnnotationBuilder.Build(
                     await _linkStorage.GetForDocumentAsync(document.Id), document.Id))
        {
            TargetAnchors.Add(anchor);
        }

        TargetSelected?.Invoke(this, document);
    }
}
