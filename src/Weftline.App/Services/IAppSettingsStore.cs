using Weftline.App.Models;

namespace Weftline.App.Services;

/// <summary>
/// settings.json 的读写。
/// Reads and writes settings.json.
/// </summary>
public interface IAppSettingsStore
{
    /// <summary>设置文件路径，便于诊断和测试。</summary>
    string FilePath { get; }

    /// <summary>读取设置；文件缺失或损坏时返回默认值，不抛异常。</summary>
    AppSettingsDocument Load();

    /// <summary>写入设置；失败时记录日志，不抛异常，避免阻塞退出。</summary>
    void Save(AppSettingsDocument document);
}
