using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using InterPage.Library.Helpers;
using InterPage.Library.Services;

namespace InterPage.Library.ViewModels;

public class SettingsViewModel : ViewModelBase
{
    private const string FolderPreferenceKey = "library.folder";

    private readonly IPreferenceStorage _preferenceStorage;
    private readonly IFileDialogService _fileDialogService;

    private string _libraryFolder;
    private string _statusText = string.Empty;

    public SettingsViewModel(IPreferenceStorage preferenceStorage,
        IFileDialogService fileDialogService)
    {
        _preferenceStorage = preferenceStorage;
        _fileDialogService = fileDialogService;

        ChooseFolderCommand = new AsyncRelayCommand(ChooseFolderAsync);
        RefreshCommand = new RelayCommand(RefreshInfo);
        _libraryFolder = _preferenceStorage.Get(FolderPreferenceKey, string.Empty);
        RefreshInfo();
    }

    public override string PageTitle => "设置";

    public string Description => "管理学习文件夹、本地数据，以及使用帮助和版本信息。";

    public string LibraryFolder
    {
        get => _libraryFolder;
        private set
        {
            if (SetProperty(ref _libraryFolder, value))
            {
                OnPropertyChanged(nameof(LibraryFolderDisplay));
            }
        }
    }

    public string LibraryFolderDisplay => string.IsNullOrWhiteSpace(LibraryFolder)
        ? "尚未选择"
        : LibraryFolder;

    public string DataDirectory => PathHelper.DataDirectory;

    public string DatabasePath => PathHelper.DatabasePath;

    public string DatabaseSizeText
    {
        get
        {
            var file = new FileInfo(DatabasePath);
            if (!file.Exists)
            {
                return "0 B";
            }

            return file.Length switch
            {
                >= 1024 * 1024 => $"{file.Length / 1024.0 / 1024.0:0.0} MB",
                >= 1024 => $"{file.Length / 1024.0:0.0} KB",
                _ => $"{file.Length} B"
            };
        }
    }

    public string CacheText => "当前没有持久化页面缓存，PDF 页面按需渲染。";

    public string Version => "1.0.0 · 课程期末项目";

    public string LicenseNote => "第三方组件授权说明见 THIRD-PARTY-NOTICES.md。";

    public IReadOnlyList<string> HelpSteps { get; } = new[]
    {
        "在资料库选择学习文件夹，扫描有文本层的 PDF。",
        "打开文档，使用目录、翻页、缩放和页内搜索阅读。",
        "在右侧句子文本层选中句子，建立跨文档关联。",
        "在图谱查看章节、关键词和共享关键词边。",
        "在搜索中按文档、正文或知识点定位内容。"
    };

    public IReadOnlyList<string> HelpNotes { get; } = new[]
    {
        "当前只支持本地 PDF，不联网。",
        "扫描版 PDF 只检测、不做 OCR。",
        "关键词和章节来自规则提取，不做语义模型推断。"
    };

    public IReadOnlyList<string> AboutStack { get; } = new[]
    {
        ".NET 8 + Avalonia 11",
        "MVVM + Microsoft.Extensions.DependencyInjection",
        "SQLite + Dapper",
        "PdfPig 文本提取 + PDFtoImage 页面渲染",
        "Material.Icons.Avalonia 开源图标"
    };

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public IAsyncRelayCommand ChooseFolderCommand { get; }

    public IRelayCommand RefreshCommand { get; }

    private async Task ChooseFolderAsync()
    {
        var folder = await _fileDialogService.PickFolderAsync();
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }

        LibraryFolder = folder;
        _preferenceStorage.Set(FolderPreferenceKey, folder);
        RefreshInfo();
        StatusText = "学习文件夹已保存；回到资料库点击“重新扫描”即可导入。";
    }

    private void RefreshInfo()
    {
        OnPropertyChanged(nameof(DataDirectory));
        OnPropertyChanged(nameof(DatabasePath));
        OnPropertyChanged(nameof(DatabaseSizeText));
        OnPropertyChanged(nameof(CacheText));
        StatusText = string.IsNullOrWhiteSpace(LibraryFolder)
            ? "请选择学习文件夹"
            : "设置已加载";
    }
}
