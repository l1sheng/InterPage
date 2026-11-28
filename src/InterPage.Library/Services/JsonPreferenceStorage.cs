using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using InterPage.Library.Helpers;

namespace InterPage.Library.Services;

/// <summary>
/// 简单的 JSON 偏好存储：M1 只保存学习文件夹。
/// </summary>
public class JsonPreferenceStorage : IPreferenceStorage
{
    private readonly string _path;
    private Dictionary<string, string> _values;

    public JsonPreferenceStorage()
        : this(PathHelper.PreferencePath)
    {
    }

    public JsonPreferenceStorage(string path)
    {
        _path = path;
        _values = Load(path);
    }

    public string Get(string key, string defaultValue = null)
    {
        return _values.TryGetValue(key, out var value) ? value : defaultValue;
    }

    public void Set(string key, string value)
    {
        _values[key] = value;
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(_values,
            new JsonSerializerOptions { WriteIndented = true }));
    }

    private static Dictionary<string, string> Load(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                return JsonSerializer.Deserialize<Dictionary<string, string>>(
                    File.ReadAllText(path)) ?? new Dictionary<string, string>();
            }
        }
        catch (JsonException)
        {
            // 偏好文件损坏时重新开始，避免应用无法启动。
        }

        return new Dictionary<string, string>();
    }
}
