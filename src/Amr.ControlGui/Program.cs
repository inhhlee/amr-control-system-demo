using Amr.Infrastructure;
using Amr.Core;
using Amr.ControlGui.Views.Wpf;
using Amr.Simulator.Configuration;
using System.Diagnostics;
using System.Windows.Interop;

namespace Amr.ControlGui;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.FirstOrDefault() == "--mqtt")
        {
            MqttGuiOptions options;
            try { options = MqttGuiOptions.Parse(args); }
            catch (ArgumentException error)
            {
                MessageBox.Show(error.Message, "MQTT 실행 설정 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.ExitCode = 2;
                return;
            }
            MapStation? destination = null;
            if (options.SimulatorConfig is not null)
            {
                try
                {
                    var settings = SimulatorSettingsLoader.LoadAsync(options.SimulatorConfig).GetAwaiter().GetResult();
                    if (settings.AmrId != options.AmrId) throw new ArgumentException("설정 파일의 AMR ID와 관리 대상이 다릅니다.");
                    if (settings.Waypoints.Count != 0)
                    { var goal = settings.Waypoints[^1]; destination = new("설정 목적지", goal.X, goal.Y); }
                }
                catch (Exception error) when (error is ArgumentException or IOException or ConfigurationException)
                { MessageBox.Show(error.Message, "AMR 설정 오류", MessageBoxButtons.OK, MessageBoxIcon.Error); Environment.ExitCode = 2; return; }
            }
            var actual = new MqttAmrDataProvider(options.Connection, options.AmrId, options.Reconnect,
                commandTimeout: TimeSpan.FromSeconds(options.CommandTimeoutSeconds), destination: destination);
            try
            {
                actual.Start();
                RunDashboard(actual, () => new MainForm(actual, actual));
            }
            finally { actual.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
            return;
        }
        if (args.Length != 0)
        {
            if (args.Length != 2 || args[0] != "--grid-url" || !Uri.TryCreate(args[1], UriKind.Absolute, out var endpoint))
                throw new ArgumentException("Usage: Amr.ControlGui [--grid-url http://127.0.0.1:<port>]");
            var grid = new GridMapDataProvider(endpoint);
            try
            {
                using var liveForm = new MainForm(grid, null);
                Application.Run(liveForm);
            }
            finally { grid.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
            return;
        }
        var provider = new MockAmrDataProvider(subscriptionCapacity: 64, commandCapacity: 128, feedbackDemo: true);
        try
        {
            using var clock = MockSimulationClock.Start(provider);
            var dispatcher = new MockCommandDispatcher(provider);
            RunDashboard(provider, () => new MainForm(provider, dispatcher,
                provider.AdvanceDeviceAsync, provider.CompleteCommandAsync, ownsSimulationClock: false));
        }
        finally
        {
            // 폼은 자기 구독만 정리한다. 공유 공급자의 소유자는 시작 지점이다.
            provider.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private static void RunDashboard(IAmrDataProvider provider, Func<MainForm> createControls)
    {
        var application = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnMainWindowClose };
        var dashboard = new DashboardWindow(provider, selectedId =>
        {
            using var controls = createControls();
            var owner = new WindowInteropHelper(application.MainWindow);
            controls.ShowForDevice(new DialogOwner(owner.Handle), selectedId);
        });
        application.Run(dashboard);
    }

    private sealed class DialogOwner(IntPtr handle) : System.Windows.Forms.IWin32Window
    {
        public IntPtr Handle { get; } = handle;
    }
}

internal static class MockSimulationClock
{
    public static System.Windows.Forms.Timer Start(MockAmrDataProvider provider)
    {
        var timer = new System.Windows.Forms.Timer { Interval = 100 };
        long lastTick = Stopwatch.GetTimestamp();
        timer.Tick += (_, _) =>
        {
            long now = Stopwatch.GetTimestamp();
            double seconds = Stopwatch.GetElapsedTime(lastTick, now).TotalSeconds;
            lastTick = now;
            provider.AdvanceSimulations(seconds);
        };
        timer.Start();
        return timer;
    }
}
