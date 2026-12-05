using System.Text.Encodings.Web;
using System.Text.Json;
using Weftline.App.Models;

namespace Weftline.App.Services;

/// <summary>
/// 把应用级设置写到用户配置目录下的 Weftline/settings.json。
/// 采用临时文件 + 替换的原子写入；损坏文件回退默认值，不让启动失败。
/// </summary>
public sealed class AppSettingsStore : IAppSettingsStore
{
    public const string FileName = "settings.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public AppSettingsStore()
        : this(GetDefaultPath())
    {
    }

    public AppSettingsStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        FilePath = filePath;
    }

    public string FilePath { get; }

    public AppSettingsDocument Load()
    {
        if (!File.Exists(FilePath))
        {
            return new AppSettingsDocument();
        }

        try
        {
            var document = JsonSerializer.Deserialize<AppSettingsDocument>(
                File.ReadAllText(FilePath), JsonOptions);

            if (document is null)
            {
                return new AppSettingsDocument();
            }

            document.Normalize();
            return document;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
            JsonException or NotSupportedException)
        {
            AppLog.Error(exception, $"读取设置失败：{FilePath}");
            return new AppSettingsDocument();
        }
    }

    public void Save(AppSettingsDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        try
        {
            var directory = Path.GetDirectoryName(FilePath);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var tempPath = FilePath + ".tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(document, JsonOptions));
            File.Move(tempPath, FilePath, overwrite: true);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
            JsonException or NotSupportedException)
        {
            AppLog.Error(exception, $"保存设置失败：{FilePath}");
        }
    }

    private static string GetDefaultPath()
    {
        var root = OperatingSystem.IsMacOS()
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library",
                "Application Support")
            : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        if (string.IsNullOrWhiteSpace(root))
        {
            root = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }

        if (string.IsNullOrWhiteSpace(root))
        {
            root = Path.GetTempPath();
        }

        return Path.Combine(root, "Weftline", FileName);
    }
}
