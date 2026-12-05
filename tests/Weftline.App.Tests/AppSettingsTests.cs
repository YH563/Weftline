using Weftline.App.Models;
using Weftline.App.Services;

namespace Weftline.App.Tests;

public sealed class AppSettingsTests
{
    [Fact]
    public void StoreReturnsDefaultsWhenFileMissing()
    {
        using var directory = new TempDirectory();
        var store = new AppSettingsStore(Path.Combine(directory.Path, "settings.json"));

        var document = store.Load();

        Assert.Equal(AppSettingsDocument.CurrentSchemaVersion, document.SchemaVersion);
        Assert.Empty(document.RecentProjects);
        Assert.True(document.RestoreLastProjectOnStartup);
    }

    [Fact]
    public void StoreRoundTripsDocument()
    {
        using var directory = new TempDirectory();
        var path = Path.Combine(directory.Path, "nested", "settings.json");
        var store = new AppSettingsStore(path);

        store.Save(new AppSettingsDocument
        {
            LastProject = "/tmp/project",
            RecentProjects = ["/tmp/project", "/tmp/other"],
            Window = new WindowStateDocument
            {
                X = 10,
                Y = 20,
                Width = 1280,
                Height = 720,
                IsMaximized = true,
            },
            Panes = new PaneStateDocument
            {
                IsGraphVisible = false,
                IsPreviewVisible = true,
                IsProblemsVisible = true,
            },
        });

        Assert.True(File.Exists(path));

        var loaded = store.Load();

        Assert.Equal("/tmp/project", loaded.LastProject);
        Assert.Equal(
            new[] { "/tmp/project", "/tmp/other" },
            loaded.RecentProjects);
        Assert.Equal(10, loaded.Window!.X);
        Assert.True(loaded.Window.IsMaximized);
        Assert.False(loaded.Panes.IsGraphVisible);
        Assert.True(loaded.Panes.IsProblemsVisible);
    }

    [Fact]
    public void StoreFallsBackToDefaultsWhenJsonIsCorrupt()
    {
        using var directory = new TempDirectory();
        var path = Path.Combine(directory.Path, "settings.json");
        File.WriteAllText(path, "{ not valid json");
        var store = new AppSettingsStore(path);

        var document = store.Load();

        Assert.Equal(AppSettingsDocument.CurrentSchemaVersion, document.SchemaVersion);
        Assert.Empty(document.RecentProjects);
    }

    [Fact]
    public void StoreNormalizesOldSchemaAndRecentProjects()
    {
        using var directory = new TempDirectory();
        var path = Path.Combine(directory.Path, "settings.json");
        var recent = string.Join(
            ",",
            Enumerable.Range(0, 12).Select(index => $"\"C:/project{index}\""));
        File.WriteAllText(
            path,
            $$"""
            {
              "schemaVersion": 0,
              "recentProjects": [{{recent}}, "C:/project0"]
            }
            """);

        var document = new AppSettingsStore(path).Load();

        Assert.Equal(AppSettingsDocument.CurrentSchemaVersion, document.SchemaVersion);
        Assert.Equal(AppSettingsDocument.MaxRecentProjects, document.RecentProjects.Count);
        Assert.Equal("C:/project0", document.RecentProjects[0]);
        Assert.Equal(
            document.RecentProjects.Distinct(StringComparer.OrdinalIgnoreCase).Count(),
            document.RecentProjects.Count);
    }

    [Fact]
    public void ServiceRecordsRecentProjectsMostRecentFirstAndCaps()
    {
        var service = new AppSettingsService();
        var fifth = Path.GetFullPath("project5");

        for (var index = 0; index < AppSettingsDocument.MaxRecentProjects + 3; index++)
        {
            service.RecordProjectOpened(Path.GetFullPath($"project{index}"));
        }

        service.RecordProjectOpened(fifth);

        Assert.Equal(
            AppSettingsDocument.MaxRecentProjects,
            service.Settings.RecentProjects.Count);
        Assert.Equal(fifth, service.Settings.RecentProjects[0]);
        Assert.Equal(fifth, service.Settings.LastProject);
    }

    [Fact]
    public void ServiceResolvesStartupFolderOnlyWhenItExists()
    {
        using var directory = new TempDirectory();
        var service = new AppSettingsService();
        service.RecordProjectOpened(directory.Path);

        Assert.Equal(directory.Path, service.ResolveStartupFolder("/fallback"));

        directory.Delete();

        Assert.Equal("/fallback", service.ResolveStartupFolder("/fallback"));
    }

    [Fact]
    public void ServicePersistsPaneAndWindowChanges()
    {
        var store = new RecordingStore();
        var service = new AppSettingsService(store);
        var window = new WindowStateDocument { Width = 800, Height = 600 };

        service.UpdatePanes(graph: false, preview: true, problems: true);
        service.UpdateWindow(window);
        var countAfterUpdates = store.SaveCount;

        service.UpdatePanes(graph: false, preview: true, problems: true);

        Assert.Equal(countAfterUpdates, store.SaveCount);
        Assert.False(store.Saved!.Panes.IsGraphVisible);
        Assert.Same(window, store.Saved.Window);
    }

    private sealed class RecordingStore : IAppSettingsStore
    {
        public string FilePath => "memory";

        public AppSettingsDocument? Saved { get; private set; }

        public int SaveCount { get; private set; }

        public AppSettingsDocument Load() => new();

        public void Save(AppSettingsDocument document)
        {
            Saved = document;
            SaveCount++;
        }
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "weftline-settings-tests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Delete()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }

        public void Dispose() => Delete();
    }
}
