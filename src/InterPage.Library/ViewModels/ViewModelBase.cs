using CommunityToolkit.Mvvm.ComponentModel;

namespace InterPage.Library.ViewModels;

/// <summary>
/// 所有 ViewModel 的基类。导航层在切换页面前调用 SetParameter，
/// 把“谁传给我”和“我要做什么”解耦。
/// </summary>
public abstract class ViewModelBase : ObservableObject
{
    public virtual string PageTitle => "页间";

    public virtual void SetParameter(object parameter)
    {
    }
}
