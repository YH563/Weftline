namespace Weftline.App.Models;

/// <summary>
/// settings.json 的磁盘格式：应用级设置，不属于某个项目。
/// On-disk format for settings.json: app-level state, not bound to one project.
/// </summary>
public sealed class AppSettingsDocument
{
    public const int CurrentSchemaVersion = 1;

    public const int MaxRecentProjects = 10;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    public List<string> RecentProjects { get; set; } = [];

    public string? LastProject { get; set; }

    public bool RestoreLastProjectOnStartup { get; set; } = true;

    public WindowStateDocument? Window { get; set; }

    public PaneStateDocument Panes { get; set; } = new();

    /// <summary>
    /// 修复反序列化后的非法值，避免损坏文件把界面状态带偏。
    /// Repairs values after deserialization so corrupt files cannot break the UI.
    /// </summary>
    public void Normalize()
    {
        if (SchemaVersion <= 0)
        {
            SchemaVersion = CurrentSchemaVersion;
        }

        RecentProjects ??= [];
        RecentProjects = RecentProjects
            .Where(static path => !string.IsNullOrWhiteSpace(path))
            .Select(static path => path.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxRecentProjects)
            .ToList();

        Panes ??= new PaneStateDocument();

        if (string.IsNullOrWhiteSpace(LastProject))
        {
            LastProject = null;
        }
    }
}

/// <summary>
/// 主窗口的位置、大小和最大化状态。坐标是像素，宽高是 DIP。
/// Window position (pixels), size (DIPs) and maximized state.
/// </summary>
public sealed class WindowStateDocument
{
    public double? X { get; set; }

    public double? Y { get; set; }

    public double? Width { get; set; }

    public double? Height { get; set; }

    public bool IsMaximized { get; set; }
}

/// <summary>
/// 主窗口主要面板的可见性。
/// Visibility of the main window panels.
/// </summary>
public sealed class PaneStateDocument
{
    public bool IsGraphVisible { get; set; } = true;

    public bool IsPreviewVisible { get; set; } = true;

    public bool IsProblemsVisible { get; set; }
}
