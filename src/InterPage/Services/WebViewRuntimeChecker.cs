using Microsoft.Web.WebView2.Core;

namespace InterPage.Services;

/// <summary>
/// 检测系统是否安装了 Microsoft Edge WebView2 Runtime。
/// </summary>
public static class WebViewRuntimeChecker
{
    public static string GetVersion()
    {
        try
        {
            return CoreWebView2Environment.GetAvailableBrowserVersionString();
        }
        catch
        {
            return null;
        }
    }
}
