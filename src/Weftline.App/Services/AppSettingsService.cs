using Weftline.App.Models;

namespace Weftline.App.Services;

/// <summary>
/// 应用级设置的单一入口：持有当前设置、维护最近项目并负责落盘。
/// 不传 store 时只在内存中工作，供截图和测试使用。
/// Single entry point for app settings; an omitted store keeps everything in memory.
/// </summary>
public sealed class AppSettingsService
{
    private readonly IAppSettingsStore? _store;

    public AppSettingsService(IAppSettingsStore? store = null)
    {
        _store = store;
        Settings = store?.Load() ?? new AppSettingsDocument();
        Settings.Normalize();
    }

    public AppSettingsDocument Settings { get; }

    /// <summary>启动时优先恢复上次项目；路径失效时回退。</summary>
    public string ResolveStartupFolder(string fallback)
    {
        if (Settings.RestoreLastProjectOnStartup &&
            Settings.LastProject is { } last &&
            Directory.Exists(last))
        {
            return last;
        }

        return fallback;
    }

    /// <summary>记录一次项目打开，维护最近列表和上次项目。</summary>
    public void RecordProjectOpened(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }

        string fullPath;

        try
        {
            fullPath = Path.GetFullPath(folder);
        }
        catch (Exception exception) when (
            exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return;
        }

        Settings.RecentProjects.RemoveAll(
            path => string.Equals(path, fullPath, StringComparison.OrdinalIgnoreCase));
        Settings.RecentProjects.Insert(0, fullPath);

        if (Settings.RecentProjects.Count > AppSettingsDocument.MaxRecentProjects)
        {
            Settings.RecentProjects.RemoveRange(
                AppSettingsDocument.MaxRecentProjects,
                Settings.RecentProjects.Count - AppSettingsDocument.MaxRecentProjects);
        }

        Settings.LastProject = fullPath;
        Persist();
    }

    /// <summary>保存面板可见性；值未变化时不重复写盘。</summary>
    public void UpdatePanes(bool graph, bool preview, bool problems)
    {
        var panes = Settings.Panes;

        if (panes.IsGraphVisible == graph &&
            panes.IsPreviewVisible == preview &&
            panes.IsProblemsVisible == problems)
        {
            return;
        }

        panes.IsGraphVisible = graph;
        panes.IsPreviewVisible = preview;
        panes.IsProblemsVisible = problems;
        Persist();
    }

    /// <summary>保存窗口位置、大小和最大化状态。</summary>
    public void UpdateWindow(WindowStateDocument window)
    {
        Settings.Window = window;
        Persist();
    }

    private void Persist() => _store?.Save(Settings);
}
