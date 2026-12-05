using System.Text.Json;
using Amr.Communication.Models;
using Amr.Contracts.Messages;
using Amr.Contracts.Topics;
using Xunit;

namespace Amr.Communication.Tests;

public sealed class WireContractTests
{
    [Fact]
    public void TelemetryAndHeartbeatPreserveTheSimulatorPayloads()
    {
        AssertWire(new TelemetryMessage("A", 100, new(1.5, -2), 0.5, "BUSY"),
            """{"id":"A","ts":100,"pos":{"x":1.5,"y":-2},"sp":0.5,"state":"BUSY"}""");
        AssertWire(new HeartbeatMessage("A", 100, "OK"),
            """{"id":"A","ts":100,"status":"OK"}""");
    }

    [Fact]
    public void CommandParametersKeepTheExistingMoveAndStopShapes()
    {
        AssertWire(new CommandMessage("C1", "MOVE", 100, new(1, -2)),
            """{"cmdId":"C1","type":"MOVE","ts":100,"param":{"x":1,"y":-2}}""");
        AssertWire(new CommandMessage("C2", "STOP", 101, new()),
            """{"cmdId":"C2","type":"STOP","ts":101,"param":{}}""");
    }

    [Fact]
    public void AlarmAndAckKeepOptionalFieldsAbsentUntilSupplied()
    {
        AssertWire(new AlarmMessage("A", 100, "A01", "WARN", "ACTIVE"),
            """{"id":"A","ts":100,"code":"A01","level":"WARN","alarmState":"ACTIVE"}""");
        AssertWire(new AlarmMessage("A", 101, "A01", "WARN", "CLEARED", "clear"),
            """{"id":"A","ts":101,"code":"A01","level":"WARN","alarmState":"CLEARED","message":"clear"}""");
        AssertWire(new AckMessage("C1", "SUCCESS", 100),
            """{"cmdId":"C1","result":"SUCCESS","ts":100}""");
        AssertWire(new AckMessage("C1", "FAILURE", 101, "A", "STOP_INTERRUPTED"),
            """{"id":"A","cmdId":"C1","result":"FAILURE","ts":101,"reason":"STOP_INTERRUPTED"}""");
    }

    [Fact]
    public void BuildersKeepDeviceSpellingAndTheFourSubscribedTopicFilters()
    {
        const string id = "AMR_002";
        Assert.Equal("amr/AMR_002/command", MqttTopics.Command(id));
        Assert.Equal("amr/AMR_002/telemetry", MqttTopics.Telemetry(id));
        Assert.Equal("amr/AMR_002/alarm", MqttTopics.Alarm(id));
        Assert.Equal("amr/AMR_002/ack", MqttTopics.Ack(id));
        Assert.Equal("amr/AMR_002/heartbeat", MqttTopics.Heartbeat(id));
        Assert.Equal("amr/+/telemetry", MqttTopics.TelemetryFilter);
        Assert.Equal("amr/+/alarm", MqttTopics.AlarmFilter);
        Assert.Equal("amr/+/ack", MqttTopics.AckFilter);
        Assert.Equal("amr/+/heartbeat", MqttTopics.HeartbeatFilter);
    }

    [Fact]
    public void ReceivedRecordsKeepTheConsoleFieldNamesAndBothReceiptTimestamps()
    {
        var receivedAt = DateTimeOffset.UnixEpoch;
        AssertDiagnostic("heartbeat", new HeartbeatMessage("A", 100, "OK"),
            new { Id = "A", Timestamp = 100L, Status = "OK", ReceivedAtUtc = receivedAt });
        AssertDiagnostic("telemetry", new TelemetryMessage("A", 100, new(1, -2), 0.5, "BUSY"),
            new { Id = "A", Timestamp = 100L, Position = new { X = 1, Y = -2 }, Speed = 0.5, State = "BUSY", ReceivedAtUtc = receivedAt });
        AssertDiagnostic("alarm", new AlarmMessage("A", 100, "A01", "WARN", "ACTIVE"),
            new { Id = "A", Timestamp = 100L, Code = "A01", Level = "WARN", AlarmState = "ACTIVE", Message = (string?)null, ReceivedAtUtc = receivedAt });
        AssertDiagnostic("ack", new AckMessage("C1", "SUCCESS", 100),
            new { CommandId = "C1", Result = "SUCCESS", Timestamp = 100L, Id = (string?)null, Reason = (string?)null, ReceivedAtUtc = receivedAt });

        void AssertDiagnostic(string kind, object model, object expectedModel)
        {
            var received = new ReceivedMessage("A", kind, model, receivedAt);
            var expected = new { AmrId = "A", Kind = kind, Model = expectedModel, ReceivedAtUtc = receivedAt };
            Assert.Equal(JsonSerializer.Serialize(expected), JsonSerializer.Serialize(ReceivedMessageView.From(received)));
        }
    }

    private static void AssertWire<T>(T message, string expected)
    {
        Assert.Equal(expected, JsonSerializer.Serialize(message));
        Assert.Equal(message, JsonSerializer.Deserialize<T>(expected));
    }
}
