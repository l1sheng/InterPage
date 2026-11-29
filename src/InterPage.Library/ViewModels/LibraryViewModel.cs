using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using InterPage.Library.Models;
using InterPage.Library.Services;

namespace InterPage.Library.ViewModels;

public class LibraryViewModel : ViewModelBase
{
    private const string FolderPreferenceKey = "library.folder";

    private readonly IDocumentStorage _documentStorage;
    private readonly ILibraryScanService _scanService;
    private readonly IFileDialogService _fileDialogService;
    private readonly IPreferenceStorage _preferenceStorage;
    private readonly IContentNavigationService _contentNavigationService;

    private string _libraryFolder = string.Empty;
    private string _statusText = "请选择学习文件夹";
    private bool _isBusy;

    public LibraryViewModel(IDocumentStorage documentStorage,
        ILibraryScanService scanService,
        IFileDialogService fileDialogService,
        IPreferenceStorage preferenceStorage,
        IContentNavigationService contentNavigationService)
    {
        _documentStorage = documentStorage;
        _scanService = scanService;
        _fileDialogService = fileDialogService;
        _preferenceStorage = preferenceStorage;
        _contentNavigationService = contentNavigationService;

        ChooseFolderCommand = new AsyncRelayCommand(ChooseFolderAsync, () => !IsBusy);
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsBusy);
        OpenDocumentCommand = new RelayCommand<DocumentRecord>(OpenDocument);
    }

    public ObservableCollection<DocumentRecord> Documents { get; } = new();

    public string LibraryFolder
    {
        get => _libraryFolder;
        private set
        {
            if (SetProperty(ref _libraryFolder, value))
            {
                OnPropertyChanged(nameof(FolderDisplayText));
            }
        }
    }

    public string FolderDisplayText => string.IsNullOrWhiteSpace(LibraryFolder)
        ? "尚未选择学习文件夹"
        : LibraryFolder;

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
                ChooseFolderCommand.NotifyCanExecuteChanged();
                RefreshCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool IsEmpty => Documents.Count == 0;

    public string DocumentCountText => $"共 {Documents.Count} 个 PDF";

    public override string PageTitle => "资料库";

    public IAsyncRelayCommand ChooseFolderCommand { get; }

    public IAsyncRelayCommand RefreshCommand { get; }

    public IRelayCommand<DocumentRecord> OpenDocumentCommand { get; }

    public void Activate()
    {
        _ = ActivateAsync();
    }

    public async Task ActivateAsync()
    {
        LibraryFolder = _preferenceStorage.Get(FolderPreferenceKey, string.Empty);
        await LoadDocumentsAsync();

        if (!string.IsNullOrWhiteSpace(LibraryFolder) &&
            Documents.Count == 0 &&
            Directory.Exists(LibraryFolder))
        {
            await ScanAsync();
            return;
        }

        if (string.IsNullOrWhiteSpace(LibraryFolder))
        {
            StatusText = "请选择学习文件夹";
        }
        else if (Documents.Count == 0)
        {
            StatusText = "文件夹已保存，点击“重新扫描”开始导入 PDF";
        }
        else
        {
            StatusText = $"已加载 {Documents.Count} 个 PDF";
        }
    }

    private async Task ChooseFolderAsync()
    {
        var folder = await _fileDialogService.PickFolderAsync();
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }

        LibraryFolder = folder;
        _preferenceStorage.Set(FolderPreferenceKey, folder);
        await ScanAsync();
    }

    private async Task RefreshAsync()
    {
        if (string.IsNullOrWhiteSpace(LibraryFolder))
        {
            StatusText = "请先选择学习文件夹";
            return;
        }

        await ScanAsync();
    }

    private async Task ScanAsync()
    {
        IsBusy = true;
        StatusText = "正在扫描 PDF…";

        try
        {
            var progress = new Progress<ScanProgress>(item =>
                StatusText = $"正在扫描 {item.Index}/{item.Total}：{Path.GetFileName(item.FilePath)}");

            var summary = await _scanService.ScanAsync(LibraryFolder, progress);
            await LoadDocumentsAsync();

            StatusText = summary.SummaryText;
            if (summary.Failures.Count > 0)
            {
                StatusText += $"（首个失败：{Path.GetFileName(summary.Failures[0].FilePath)}）";
            }
        }
        catch (Exception exception)
        {
            StatusText = "扫描失败：" + exception.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadDocumentsAsync()
    {
        Documents.Clear();
        var items = await _documentStorage.GetAllAsync();
        foreach (var item in items)
        {
            Documents.Add(item);
        }

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(DocumentCountText));
    }

    private void OpenDocument(DocumentRecord document)
    {
        if (document is null)
        {
            return;
        }

        _contentNavigationService.NavigateTo(ContentNavigationConstant.Document, document);
    }
}
