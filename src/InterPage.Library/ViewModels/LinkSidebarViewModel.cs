using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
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

    private DocumentRecord _sourceDocument;
    private SentenceRecord _sourceSentence;
    private DocumentRecord _selectedCandidateDocument;
    private DocumentRecord _targetDocument;
    private string _selectedRelationType = "解释";
    private string _note = string.Empty;
    private string _statusText = "选择一个候选文件";
    private bool _isOpen;
    private bool _isSplitView;
    private bool _isBusy;

    public LinkSidebarViewModel(IDocumentStorage documentStorage,
        ISentenceLinkStorage linkStorage)
    {
        _documentStorage = documentStorage;
        _linkStorage = linkStorage;
        CancelCommand = new RelayCommand(Close);
    }

    public event EventHandler Saved;

    public event EventHandler<DocumentRecord> TargetSelected;

    public ObservableCollection<DocumentRecord> CandidateDocuments { get; } = new();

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
        CandidateDocuments.Clear();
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
        CandidateDocuments.Clear();
        SelectedCandidateDocument = null;
        TargetDocument = null;
        StatusText = "已取消关联";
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
            Close();
            Saved?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            StatusText = "保存失败：" + exception.Message;
        }
    }

    private Task OpenTargetAsync(DocumentRecord document)
    {
        TargetDocument = document;
        IsOpen = false;
        IsSplitView = true;
        StatusText = "在右侧目标 PDF 中选择文字";
        TargetSelected?.Invoke(this, document);
        return Task.CompletedTask;
    }
}
