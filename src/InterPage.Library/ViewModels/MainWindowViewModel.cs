namespace InterPage.Library.ViewModels;

/// <summary>
/// 窗口级 ViewModel：承载主界面。后续可扩展初始化/欢迎页。
/// </summary>
public class MainWindowViewModel : ViewModelBase
{
    private ViewModelBase _content;

    public MainWindowViewModel(MainViewModel main)
    {
        Main = main;
        Content = main;
    }

    public MainViewModel Main { get; }

    public ViewModelBase Content
    {
        get => _content;
        set => SetProperty(ref _content, value);
    }
}
