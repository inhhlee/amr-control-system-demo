using System.Runtime.CompilerServices;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Amr.ControlGui.ViewModels;
using Amr.ControlGui.Views.Wpf;
using Amr.Core;
using Xunit;

namespace Amr.ControlGui.Tests;

public sealed class WpfDashboardTests
{
    [Fact]
    public async Task SnapshotsPreserveTheSelectedDeviceAndRejectOlderCoordinates()
    {
        await using var provider = new MockAmrDataProvider(8, 16);
        var model = new DashboardViewModel(provider);
        var first = new AmrSnapshot("AMR_001", 0, 0, 0, AmrState.IDLE,
            ConnectionObservation.Unknown, LivenessObservation.Unknown, null, null, 1);
        var second = first with { AmrId = "AMR_002", X = 5 };
        model.Apply(new(1, AmrChangeKind.InitialSnapshot, [first, second], [], []));
        var selected = model.Devices.Single(row => row.Id == second.AmrId);
        model.SelectedDevice = selected;
        var changedProperties = new List<string?>();
        selected.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        var moved = second with { X = 7, Y = 3, State = AmrState.BUSY, Revision = 2 };
        model.Apply(new(2, AmrChangeKind.DeviceChanged, [moved, first], [], [], second.AmrId));
        model.Apply(new(1, AmrChangeKind.DeviceChanged, [first, second], [], [], second.AmrId));

        Assert.Same(selected, model.SelectedDevice);
        Assert.Equal(7d, selected.X);
        Assert.Equal(3d, selected.Y);
        Assert.Contains(nameof(selected.X), changedProperties);
        Assert.Contains(nameof(selected.StateText), changedProperties);
        model.Apply(new(3, AmrChangeKind.DeviceChanged, [first], [], []));
        Assert.Equal(first.AmrId, model.SelectedDevice?.Id);
        model.Apply(new(4, AmrChangeKind.DeviceChanged, [], [], []));
        Assert.Null(model.SelectedDevice);
    }

    [Fact]
    public async Task WindowBindsIncomingSnapshotsAndWaitsForWatchCleanupWhenClosed()
    {
        // WPF initializes process DPI on its first window. Preserve the host's existing
        // mode so WinForms layout tests run at the same scale in either execution order.
        System.Windows.Forms.Application.SetHighDpiMode(System.Windows.Forms.Application.HighDpiMode);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                var exercise = dispatcher.InvokeAsync(async () =>
                {
                    try { await ExerciseWindowAsync(); }
                    finally { dispatcher.BeginInvokeShutdown(DispatcherPriority.Background); }
                }).Task.Unwrap();
                Dispatcher.Run();
                exercise.GetAwaiter().GetResult();
                finished.TrySetResult();
            }
            catch (Exception error) { finished.TrySetException(error); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(15));
    }

    private static async Task ExerciseWindowAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var provider = new DelayedWatchProvider();
        var window = new DashboardWindow(provider) { ShowInTaskbar = false, ShowActivated = false };
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        window.Closed += (_, _) => closed.TrySetResult();
        try
        {
            window.Show();
            await provider.InitialConsumed.Task.WaitAsync(timeout.Token);
            var model = Assert.IsType<DashboardViewModel>(window.DataContext);
            var list = Assert.IsAssignableFrom<Selector>(window.FindName("DeviceList"));
            Assert.Equal(2, list.Items.Count);
            list.SelectedIndex = 1;
            Assert.Equal("AMR_002", model.SelectedDevice?.Id);
            var position = Assert.IsType<System.Windows.Controls.TextBlock>(window.FindName("SelectedPositionX"));
            var state = Assert.IsType<System.Windows.Controls.TextBlock>(window.FindName("SelectedState"));
            await Dispatcher.Yield(DispatcherPriority.Background);
            Assert.Equal("5", position.Text);
            Assert.Equal("대기", state.Text);

            await Task.Run(() => provider.Mock.AdvanceDeviceAsync("AMR_002"), timeout.Token);
            await provider.UpdateConsumed.Task.WaitAsync(timeout.Token);
            await Dispatcher.Yield(DispatcherPriority.Background);
            Assert.Same(model.SelectedDevice, list.SelectedItem);
            Assert.Equal("6", position.Text);
            Assert.Equal("이동", state.Text);

            window.Close();
            await provider.CancellationObserved.Task.WaitAsync(timeout.Token);
            Assert.False(closed.Task.IsCompleted);
            provider.AllowCleanup.TrySetResult();
            await closed.Task.WaitAsync(timeout.Token);
            Assert.Equal(0, provider.Mock.SubscriptionCount);
            Assert.Equal(2, (await provider.GetDevicesAsync()).Count);
        }
        finally
        {
            provider.AllowCleanup.TrySetResult();
            if (window.IsVisible) window.Close();
        }
    }

    private sealed class DelayedWatchProvider : IAmrDataProvider
    {
        public MockAmrDataProvider Mock { get; } = new(8, 16);
        public TaskCompletionSource InitialConsumed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource UpdateConsumed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource CancellationObserved { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource AllowCleanup { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public ProviderMode Mode => Mock.Mode;

        public async IAsyncEnumerable<AmrChange> WatchAsync([EnumeratorCancellation] CancellationToken token = default)
        {
            try
            {
                await foreach (var change in Mock.WatchAsync(token))
                {
                    yield return change;
                    if (change.Kind == AmrChangeKind.InitialSnapshot) InitialConsumed.TrySetResult();
                    else UpdateConsumed.TrySetResult();
                }
            }
            finally
            {
                if (token.IsCancellationRequested) CancellationObserved.TrySetResult();
                await AllowCleanup.Task;
            }
        }

        public Task<IReadOnlyList<AmrSnapshot>> GetDevicesAsync(CancellationToken token = default) => Mock.GetDevicesAsync(token);
        public Task<AmrSnapshot?> GetDeviceAsync(string id, CancellationToken token = default) => Mock.GetDeviceAsync(id, token);
        public Task<IReadOnlyList<AlarmSnapshot>> GetAlarmsAsync(AmrQuery query, CancellationToken token = default) => Mock.GetAlarmsAsync(query, token);
        public Task<HistoryResult> GetHistoryAsync(AmrQuery query, CancellationToken token = default) => Mock.GetHistoryAsync(query, token);
        public Task<CommandSnapshot?> GetCommandAsync(string id, string commandId, CancellationToken token = default) => Mock.GetCommandAsync(id, commandId, token);
        public ValueTask DisposeAsync() => Mock.DisposeAsync();
    }
}
