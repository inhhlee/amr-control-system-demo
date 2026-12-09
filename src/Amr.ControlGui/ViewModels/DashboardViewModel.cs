using System.Collections.ObjectModel;
using System.ComponentModel;
using Amr.Core;

namespace Amr.ControlGui.ViewModels;

public sealed class DashboardViewModel : INotifyPropertyChanged
{
    private readonly ObservableCollection<DashboardDeviceRow> _devices = [];
    private readonly IAmrDataProvider _provider;
    private long _revision = -1;
    private DashboardDeviceRow? _selectedDevice;

    public DashboardViewModel(IAmrDataProvider provider)
    {
        _provider = provider;
        var mode = provider.Mode;
        Devices = new ReadOnlyObservableCollection<DashboardDeviceRow>(_devices);
        ModeText = mode == ProviderMode.Mock ? "MOCK · 시험 데이터" : "ACTUAL · 실제 공급자";
        ConnectionText = mode == ProviderMode.Mock ? "Mock 통신 상태" : "연결 정보 수신 대기";
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ReadOnlyObservableCollection<DashboardDeviceRow> Devices { get; }
    public string ModeText { get; }
    public string ConnectionText { get; private set; }
    public string StatusText { get; private set; } = "장비 데이터 수신 대기";
    public int DeviceCount => _devices.Count;
    public bool HasSelection => _selectedDevice is not null;

    public DashboardDeviceRow? SelectedDevice
    {
        get => _selectedDevice;
        set
        {
            if (ReferenceEquals(_selectedDevice, value)) return;
            bool hadSelection = HasSelection;
            _selectedDevice = value;
            Notify(nameof(SelectedDevice));
            if (hadSelection != HasSelection) Notify(nameof(HasSelection));
        }
    }

    internal async Task WatchAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    // Loaded starts this on the UI context, where bound collections can be updated.
                    await foreach (var change in _provider.WatchAsync(token))
                    {
                        token.ThrowIfCancellationRequested();
                        Apply(change);
                    }
                    return;
                }
                catch (AmrResyncRequiredException)
                {
                    // The next subscription starts with a fresh snapshot.
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error)
        {
            SetStatus($"장비 데이터 수신 오류 · {error.Message}");
        }
    }

    internal void Apply(AmrChange change)
    {
        if (change.Revision < _revision) return;
        _revision = change.Revision;
        int previousCount = DeviceCount;
        string? selectedId = SelectedDevice?.Id;
        bool staleTelemetry = change.Connection is { TelemetryIsCurrent: false };

        // 변경 통지도 전체 스냅샷이다. 같은 장비 행을 재사용해 선택과 바인딩을 유지한다.
        for (int index = 0; index < change.Devices.Length; index++)
        {
            var snapshot = change.Devices[index];
            if (index < _devices.Count && _devices[index].Id == snapshot.AmrId)
            {
                _devices[index].Update(snapshot, staleTelemetry);
                continue;
            }

            var existing = _devices.FirstOrDefault(row => row.Id == snapshot.AmrId);
            if (existing is null)
                _devices.Insert(index, new DashboardDeviceRow(snapshot, staleTelemetry));
            else
            {
                _devices.Move(_devices.IndexOf(existing), index);
                existing.Update(snapshot, staleTelemetry);
            }
        }
        while (_devices.Count > change.Devices.Length) _devices.RemoveAt(_devices.Count - 1);
        SelectedDevice = _devices.FirstOrDefault(row => row.Id == selectedId) ?? _devices.FirstOrDefault();
        if (previousCount != DeviceCount) Notify(nameof(DeviceCount));

        string connection = change.Connection?.State switch
        {
            DataConnectionState.Disconnected => "서버 연결 끊김",
            DataConnectionState.Connecting => "서버 접속 중",
            DataConnectionState.Connected => "서버 연결됨",
            DataConnectionState.ReconnectWaiting => "연결 끊김 · 재접속 대기",
            DataConnectionState.Reconnecting => "재접속 시도 중",
            DataConnectionState.Failed => "통신 복구 실패",
            DataConnectionState.Stopped => "통신 종료",
            _ => _provider.Mode == ProviderMode.Mock ? "Mock 통신 상태" : "연결 정보 수신 대기"
        };
        if (ConnectionText != connection)
        {
            ConnectionText = connection;
            Notify(nameof(ConnectionText));
        }
        string status = $"장비 {DeviceCount}대 · 활성 알람 {change.Alarms.Count(alarm => alarm.IsActive)}건 · 요청 {change.Commands.Length}건";
        if (change.Connection is { } observation)
        {
            if (DeviceCount == 0) status += " · 위치 수신 대기";
            else if (staleTelemetry) status += " · 마지막 수신값 표시 중";
            if (observation.DataWarning is { } warning) status += " · " + warning;
        }
        SetStatus(status);
    }

    private void SetStatus(string message)
    {
        if (StatusText == message) return;
        StatusText = message;
        Notify(nameof(StatusText));
    }

    private void Notify(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed class DashboardDeviceRow : INotifyPropertyChanged
{
    private AmrSnapshot _snapshot;
    private bool _staleTelemetry;

    internal DashboardDeviceRow(AmrSnapshot snapshot, bool staleTelemetry)
    {
        _snapshot = snapshot;
        _staleTelemetry = staleTelemetry;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public string Id => _snapshot.AmrId;
    public double X => _snapshot.X;
    public double Y => _snapshot.Y;
    public double Speed => _snapshot.SpeedMps;
    public string StateText => (_snapshot.State switch
    {
        AmrState.IDLE => "대기", AmrState.BUSY => "이동", AmrState.STOPPED => "정지", AmrState.FAULT => "오류", _ => "미확인"
    }) + (_staleTelemetry ? " · 마지막 수신" : "");
    public string BrokerText => _snapshot.BrokerConnection switch
    {
        ConnectionObservation.Connected => "연결됨", ConnectionObservation.Disconnected => "연결 끊김", _ => "미확인"
    };
    public string LivenessText => _snapshot.Liveness switch
    {
        LivenessObservation.Alive => "확인됨", LivenessObservation.Unresponsive => "응답 없음", _ => "미확인"
    };

    internal void Update(AmrSnapshot snapshot, bool staleTelemetry)
    {
        var previous = _snapshot;
        bool wasStale = _staleTelemetry;
        _snapshot = snapshot;
        _staleTelemetry = staleTelemetry;
        if (previous.X != X) Notify(nameof(X));
        if (previous.Y != Y) Notify(nameof(Y));
        if (previous.SpeedMps != Speed) Notify(nameof(Speed));
        if (previous.State != snapshot.State || wasStale != staleTelemetry) Notify(nameof(StateText));
        if (previous.BrokerConnection != snapshot.BrokerConnection) Notify(nameof(BrokerText));
        if (previous.Liveness != snapshot.Liveness) Notify(nameof(LivenessText));
    }

    private void Notify(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
