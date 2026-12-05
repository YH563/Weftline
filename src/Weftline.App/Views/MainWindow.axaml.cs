using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Weftline.App.Features.Graph.Controls;
using Weftline.App.Models;
using Weftline.App.Services;
using Weftline.App.ViewModels;

namespace Weftline.App.Views;

public partial class MainWindow : Window
{
    private MainWindowViewModel? _subscribedViewModel;
    private bool _wasGraphVisible;
    private bool _rightPaneVisible = true;
    private GridLength _rightPaneWidth = new(2.5, GridUnitType.Star);
    private bool _closeConfirmed;
    private bool _windowStateSaved;

    public MainWindow()
    {
        InitializeComponent();

        GraphView.ModuleActivated += OnModuleActivated;
        GraphView.ModuleEdgeActivated += OnModuleEdgeActivated;
        GraphView.ChapterEdgeActivated += OnChapterEdgeActivated;
        GraphView.ModuleEntryRequested += OnModuleEntryRequested;
        GraphView.ModuleHoverChanged += OnModuleHoverChanged;
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        RestoreWindowState();
    }

    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        SaveWindowState();

        if (e.Cancel ||
            _closeConfirmed ||
            DataContext is not MainWindowViewModel viewModel ||
            !viewModel.HasUnsavedChanges)
        {
            return;
        }

        e.Cancel = true;

        try
        {
            if (!await viewModel.ConfirmDiscardChangesAsync("关闭窗口").ConfigureAwait(true))
            {
                return;
            }

            _closeConfirmed = true;
            Close();
        }
        catch (Exception exception)
        {
            AppLog.Error(exception, "关闭窗口前确认未保存修改失败");
        }
    }

    private void RestoreWindowState()
    {
        if (DataContext is not MainWindowViewModel viewModel ||
            viewModel.SavedWindowState is not { } state)
        {
            return;
        }

        if (state.Width is { } width && width > 0 &&
            state.Height is { } height && height > 0)
        {
            Width = Math.Max(MinWidth, width);
            Height = Math.Max(MinHeight, height);
        }

        if (state.X is { } x && state.Y is { } y)
        {
            var point = new PixelPoint(
                (int)Math.Round(x),
                (int)Math.Round(y));

            if (Screens.All.Any(screen => screen.WorkingArea.Contains(point)))
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Position = point;
            }
        }

        if (state.IsMaximized)
        {
            WindowState = WindowState.Maximized;
        }
    }

    private void SaveWindowState()
    {
        if (_windowStateSaved || DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        _windowStateSaved = true;

        var maximized = WindowState == WindowState.Maximized;
        var previous = viewModel.SavedWindowState;
        var state = new WindowStateDocument
        {
            IsMaximized = maximized,
        };

        // 最大化时保留上次的还原尺寸，否则记录当前正常位置。
        if (maximized &&
            previous is { } normal &&
            normal.X is not null &&
            normal.Y is not null &&
            normal.Width is not null &&
            normal.Height is not null)
        {
            state.X = normal.X;
            state.Y = normal.Y;
            state.Width = normal.Width;
            state.Height = normal.Height;
        }
        else
        {
            state.X = Position.X;
            state.Y = Position.Y;
            state.Width = Width;
            state.Height = Height;
        }

        viewModel.SaveWindowState(state);
    }

    protected override void OnClosed(EventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.Dispose();
        }

        base.OnClosed(e);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_subscribedViewModel is not null)
        {
            _subscribedViewModel.ProjectOpened -= OnProjectOpened;
            _subscribedViewModel.LayoutSaveRequested -= OnLayoutSaveRequested;
            _subscribedViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        _subscribedViewModel = DataContext as MainWindowViewModel;

        if (_subscribedViewModel is not null)
        {
            _subscribedViewModel.ProjectOpened += OnProjectOpened;
            _subscribedViewModel.LayoutSaveRequested += OnLayoutSaveRequested;
            _subscribedViewModel.PropertyChanged += OnViewModelPropertyChanged;
        }

        _wasGraphVisible = false;
        UpdatePaneLayout();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.IsGraphVisible) ||
            e.PropertyName == nameof(MainWindowViewModel.IsPreviewVisible))
        {
            UpdatePaneLayout();
        }
    }

    private void UpdatePaneLayout()
    {
        var graph = _subscribedViewModel?.IsGraphVisible ?? true;
        var preview = _subscribedViewModel?.IsPreviewVisible ?? false;
        var becameVisible = graph && !_wasGraphVisible;
        _wasGraphVisible = graph;

        GraphPane.IsVisible = graph;
        PreviewPane.IsVisible = preview;
        PaneSplitter.IsVisible = graph && preview;
        UpdateRightPane(graph || preview);

        if (graph && preview)
        {
            RightPaneGrid.RowDefinitions[0].Height = new GridLength(9, GridUnitType.Star);
            RightPaneGrid.RowDefinitions[1].Height = new GridLength(6);
            RightPaneGrid.RowDefinitions[2].Height = new GridLength(11, GridUnitType.Star);
        }
        else if (preview)
        {
            RightPaneGrid.RowDefinitions[0].Height = new GridLength(1, GridUnitType.Star);
            RightPaneGrid.RowDefinitions[1].Height = new GridLength(0);
            RightPaneGrid.RowDefinitions[2].Height = new GridLength(0);
        }
        else
        {
            RightPaneGrid.RowDefinitions[0].Height = new GridLength(0);
            RightPaneGrid.RowDefinitions[1].Height = new GridLength(0);
            RightPaneGrid.RowDefinitions[2].Height = new GridLength(1, GridUnitType.Star);
        }

        if (becameVisible)
        {
            GraphView.ResetLayout();
        }
    }

    private void UpdateRightPane(bool show)
    {
        var column = MainContentGrid.ColumnDefinitions[4];
        column.MinWidth = show ? 300 : 0;
        column.MaxWidth = show ? 900 : double.PositiveInfinity;
        MainContentGrid.ColumnDefinitions[3].Width =
            show ? new GridLength(6) : new GridLength(0);

        if (show != _rightPaneVisible)
        {
            if (show)
            {
                column.Width = _rightPaneWidth;
            }
            else
            {
                _rightPaneWidth = column.Width;
                column.Width = GridLength.Auto;
            }

            _rightPaneVisible = show;
        }

        // 面板内容隐藏，但保留右侧图标栏用于重新打开。
        RightPaneGrid.IsVisible = show;
        RightPaneSplitter.IsVisible = show;
    }

    private void OnProjectOpened(object? sender, EventArgs e)
        => GraphView.ResetLayout();

    private void OnLayoutSaveRequested(object? sender, EventArgs e)
    {
        if (_subscribedViewModel is { } viewModel)
        {
            viewModel.SaveLayout(GraphView.ExportLayout());
        }
    }

    private void OnModuleActivated(object? sender, ModuleActivatedEventArgs e)
        => (DataContext as MainWindowViewModel)?.ActivateModule(e.Module);

    private void OnModuleEdgeActivated(object? sender, ModuleEdgeActivatedEventArgs e)
        => (DataContext as MainWindowViewModel)?.ActivateModuleEdge(e.Edge);

    private void OnChapterEdgeActivated(object? sender, ChapterEdgeActivatedEventArgs e)
        => (DataContext as MainWindowViewModel)?.ActivateChapterEdge(e.Edge);

    private void OnModuleHoverChanged(object? sender, ModuleHoverChangedEventArgs e)
        => (DataContext as MainWindowViewModel)?.UpdateModuleHover(e.Module);

    private async void OnModuleEntryRequested(
        object? sender, ModuleEntryRequestedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        try
        {
            await viewModel.SetEntryAsync(e.Module);
        }
        catch (Exception exception)
        {
            AppLog.Error(exception, $"设置入口失败：{e.Module.ModuleId}");
        }
    }

    private void OnDiagnosticDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel &&
            viewModel.SelectedDiagnostic is { } diagnostic)
        {
            viewModel.NavigateToDiagnostic(diagnostic);
        }
    }
}
