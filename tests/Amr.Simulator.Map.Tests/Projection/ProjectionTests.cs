using Amr.Contracts.Messages;
using Amr.Simulator.Map;
using Xunit;

namespace Amr.Simulator.Map.Tests;

public sealed class ProjectionTests
{
    private static readonly DateTimeOffset ReceivedAtUtc = DateTimeOffset.FromUnixTimeMilliseconds(1000);

    private static TelemetryMessage Point(long ts = 100, double x = 1, double y = 2, double speed = 0, string state = "IDLE", string id = "AMR_001") =>
        new(id, ts, new(x, y), speed, state);

    [Fact]
    public void NoPositionUntilTelemetry_HeartbeatDoesNotMoveRobot()
    {
        var view = new MqttMapProjection("AMR_001");
        Assert.Null(view.Read().Telemetry);
        Assert.True(view.Apply(new HeartbeatMessage("AMR_001", 100, "OK"), ReceivedAtUtc));
        var data = view.Read();
        Assert.Null(data.Telemetry);
        Assert.Null(data.TelemetryReceivedAtUtc);
        Assert.Equal(ReceivedAtUtc, data.HeartbeatReceivedAtUtc);
        Assert.Equal(1, data.HeartbeatCount);
    }

    [Fact]
    public void ReceivedValuesAndTimestamp_ArePreservedExactly()
    {
        var view = new MqttMapProjection("AMR_001");
        var message = Point(x: -0.8918197999999999, y: 0, speed: 1, state: "BUSY");
        view.Apply(message, ReceivedAtUtc);
        var data = view.Read();
        Assert.Equal(message, data.Telemetry);
        Assert.Equal(ReceivedAtUtc, data.TelemetryReceivedAtUtc);
        Assert.Equal(1, data.TelemetryCount);
    }

    [Fact]
    public void OtherAmr_CannotOverwriteCurrentPosition()
    {
        var view = new MqttMapProjection("AMR_001");
        var current = Point(200);
        view.Apply(current, ReceivedAtUtc);
        Assert.False(view.Apply(Point(300, x: 99, id: "AMR_002"), ReceivedAtUtc.AddSeconds(1)));
        Assert.Equal(current, view.Read().Telemetry);
        Assert.Equal(ReceivedAtUtc, view.Read().TelemetryReceivedAtUtc);
        Assert.Equal(1, view.Read().IgnoredCount);
    }

    [Fact]
    public void ClockCorrection_DoesNotDiscardLaterReceivedPosition()
    {
        var view = new MqttMapProjection("AMR_001");
        view.Apply(Point(200, x: -1, y: 0), ReceivedAtUtc);
        var laterReceived = Point(199);
        Assert.True(view.Apply(laterReceived, ReceivedAtUtc.AddSeconds(1)));
        Assert.Equal(laterReceived, view.Read().Telemetry);
    }

    [Fact]
    public void EqualMillisecondTimestamp_IsAllowedForDistinctUpdates()
    {
        var view = new MqttMapProjection("AMR_001");
        view.Apply(Point(x: -1, y: 0), ReceivedAtUtc);
        Assert.True(view.Apply(Point(), ReceivedAtUtc.AddMilliseconds(1)));
        Assert.True(view.MatchesFinal(100, 1, 2));
    }

    [Theory]
    [InlineData(99, 1, 2, 0, "IDLE")]
    [InlineData(100, 0, 2, 0, "IDLE")]
    [InlineData(100, 1, 2, 1, "BUSY")]
    public void Completion_RequiresMatchingPublicationTimestampPositionAndStop(long ts, double x, double y, double speed, string state)
    {
        var view = new MqttMapProjection("AMR_001");
        view.Apply(Point(ts, x, y, speed, state), ReceivedAtUtc);
        Assert.False(view.MatchesFinal(100, 1, 2));
    }

}
