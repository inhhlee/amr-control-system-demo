using Amr.Contracts.Messages;

namespace Amr.Communication.Models;

/// <summary>콘솔과 관제 지도에서 보여주는 수신 기록이다. MQTT 송신 JSON과 필드명·수신 시각이 다르다.</summary>
public static class ReceivedMessageView
{
    public static object From(ReceivedMessage message) => new
    {
        message.AmrId,
        message.Kind,
        Model = Model(message.Model, message.ReceivedAtUtc),
        message.ReceivedAtUtc
    };

    public static object Model(object model, DateTimeOffset receivedAtUtc) => model switch
    {
        HeartbeatMessage m => new { m.Id, m.Timestamp, m.Status, ReceivedAtUtc = receivedAtUtc },
        TelemetryMessage m => new
        {
            m.Id, m.Timestamp, Position = new { m.Position.X, m.Position.Y },
            m.Speed, m.State, ReceivedAtUtc = receivedAtUtc
        },
        AlarmMessage m => new { m.Id, m.Timestamp, m.Code, m.Level, m.AlarmState, m.Message, ReceivedAtUtc = receivedAtUtc },
        AckMessage m => new { m.CommandId, m.Result, m.Timestamp, m.Id, m.Reason, ReceivedAtUtc = receivedAtUtc },
        _ => throw new ArgumentException("Unknown received MQTT message.", nameof(model))
    };
}
