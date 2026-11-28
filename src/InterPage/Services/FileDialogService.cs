using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using InterPage.Library.Services;

namespace InterPage.Services;

public class FileDialogService : IFileDialogService
{
    public async Task<string> PickFolderAsync()
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime
            { MainWindow: { } window })
        {
            return null;
        }

        var topLevel = TopLevel.GetTopLevel(window);
        if (topLevel is null)
        {
            return null;
        }

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(
            new FolderPickerOpenOptions
            {
                Title = "选择 InterPage 学习文件夹",
                AllowMultiple = false
            });

        return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
    }
}
