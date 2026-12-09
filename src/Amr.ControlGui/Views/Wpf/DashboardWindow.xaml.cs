using System.ComponentModel;
using System.Windows;
using Amr.ControlGui.ViewModels;
using Amr.Core;

namespace Amr.ControlGui.Views.Wpf;

public partial class DashboardWindow : Window
{
    private readonly Action<string?>? _openControls;
    private readonly DashboardViewModel _model;
    private readonly CancellationTokenSource _lifetime = new();
    private Task? _watch;
    private bool _closing;

    internal DashboardWindow(IAmrDataProvider provider, Action<string?>? openControls = null)
    {
        InitializeComponent();
        _openControls = openControls;
        DataContext = _model = new DashboardViewModel(provider);
        if (openControls is null) OpenControlsButton.Visibility = Visibility.Collapsed;
        Loaded += (_, _) => _watch ??= _model.WatchAsync(_lifetime.Token);
    }

    private void OpenControlsClick(object sender, RoutedEventArgs args) => _openControls?.Invoke(_model.SelectedDevice?.Id);

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel || _watch is not { IsCompleted: false }) return;

        e.Cancel = true;
        if (_closing) return;
        _closing = true;
        IsEnabled = false;
        _ = CloseAfterWatchAsync(_watch);
    }

    private async Task CloseAfterWatchAsync(Task watch)
    {
        _lifetime.Cancel();
        await watch;
        // Close only after the original Closing event has returned.
        await Dispatcher.InvokeAsync(Close);
    }

    protected override void OnClosed(EventArgs e)
    {
        _lifetime.Dispose();
        base.OnClosed(e);
    }
}
