using System;
using System.Threading.Tasks;
using InterPage.Library.Models;
using InterPage.Library.Services;

namespace InterPage.Library.ViewModels;

public class StatisticsViewModel : ViewModelBase
{
    private readonly IStatisticsService _statisticsService;

    private bool _isLoading;
    private string _statusText = "正在统计…";
    private StatisticsSnapshot _snapshot = new();

    public StatisticsViewModel(IStatisticsService statisticsService)
    {
        _statisticsService = statisticsService;
    }

    public override string PageTitle => "统计";

    public string Description => "资料库规模、句子锚点和关联数量。";

    public StatisticsSnapshot Snapshot
    {
        get => _snapshot;
        private set
        {
            if (SetProperty(ref _snapshot, value))
            {
                OnPropertyChanged(nameof(DocumentCountText));
                OnPropertyChanged(nameof(PageCountText));
                OnPropertyChanged(nameof(SentenceCountText));
                OnPropertyChanged(nameof(LinkCountText));
                OnPropertyChanged(nameof(ScannedCountText));
                OnPropertyChanged(nameof(DatabaseSizeText));
            }
        }
    }

    public string DocumentCountText => $"{Snapshot.DocumentCount}";

    public string PageCountText => $"{Snapshot.PageCount}";

    public string SentenceCountText => $"{Snapshot.SentenceCount}";

    public string LinkCountText => $"{Snapshot.LinkCount}";

    public string ScannedCountText => $"{Snapshot.ScannedDocumentCount}";

    public string DatabaseSizeText => Snapshot.DatabaseSizeText;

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

    public void Activate()
    {
        _ = LoadAsync();
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        StatusText = "正在统计…";

        try
        {
            Snapshot = await _statisticsService.GetAsync();
            StatusText = "统计完成（本地数据库）";
        }
        catch (Exception exception)
        {
            StatusText = "统计失败：" + exception.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }
}
