using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Text;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Weftline.App.Features.Editor.Services;
using Weftline.App.Features.Editor.ViewModels;
using Weftline.App.Features.Graph;
using Weftline.App.Features.Graph.Layout;
using Weftline.App.Features.Graph.ViewModels;
using Weftline.App.Features.Player.ViewModels;
using Weftline.App.Models;
using Weftline.App.Services;
using Weftline.Core;
using Weftline.Core.Language;
using Weftline.Core.Runtime;
using Weftline.Native;

namespace Weftline.App.ViewModels;

public partial class MainWindowViewModel
{
    [RelayCommand]
    private void TogglePreviewPanel() => IsPreviewVisible = !IsPreviewVisible;

    [RelayCommand]
    private void ToggleGraphPanel() => IsGraphVisible = !IsGraphVisible;

    partial void OnIsGraphVisibleChanged(bool value)
    {
        if (!_uiReady)
        {
            return;
        }

        PersistPaneSettings();
    }

    partial void OnIsPreviewVisibleChanged(bool value)
    {
        if (!_uiReady)
        {
            return;
        }

        if (value)
        {
            _ = EnsurePreviewAsync();
        }
        else
        {
            UpdatePreviewFile();
        }

        PersistPaneSettings();
    }

    public async Task EnsurePreviewAsync()
    {
        if (string.IsNullOrWhiteSpace(_projectFolder))
        {
            return;
        }

        if (_lastRuntime is not null)
        {
            Preview.UpdateProject(
                _projectFolder,
                _lastRuntime,
                _lastGoodProjection,
                isStale: false);
            UpdatePreviewFile();
        }

        await CompileNowAsync(includeRuntime: true).ConfigureAwait(true);
    }

    private void UpdatePreviewFile()
        => Preview.SetFile(Editor.SelectedDocument?.FilePath);
}
