using System;
using System.IO;

namespace InterPage.Library.Helpers;

/// <summary>
/// 本地数据目录与默认学习目录。开发时可用环境变量覆盖。
/// </summary>
public static class PathHelper
{
    private static readonly Lazy<string> _dataDirectory = new(() =>
    {
        var custom = Environment.GetEnvironmentVariable("INTERPAGE_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(custom))
        {
            Directory.CreateDirectory(custom);
            return custom;
        }

        var primary = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "InterPage");

        try
        {
            Directory.CreateDirectory(primary);
            return primary;
        }
        catch (UnauthorizedAccessException)
        {
            var fallback = Path.Combine(AppContext.BaseDirectory, ".data");
            Directory.CreateDirectory(fallback);
            return fallback;
        }
    });

    public static string DataDirectory => _dataDirectory.Value;

    public static string DatabasePath => Path.Combine(DataDirectory, "interpage.db");

    public static string PreferencePath => Path.Combine(DataDirectory, "preferences.json");

    public static string DefaultLibraryDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "InterPage");
}
