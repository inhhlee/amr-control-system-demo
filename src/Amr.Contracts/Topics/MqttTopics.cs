namespace Amr.Contracts.Topics;

public static class MqttTopics
{
    public const string Root = "amr";
    public const string CommandKind = "command";
    public const string TelemetryKind = "telemetry";
    public const string HeartbeatKind = "heartbeat";
    public const string AlarmKind = "alarm";
    public const string AckKind = "ack";

    public const string TelemetryFilter = Root + "/+/" + TelemetryKind;
    public const string HeartbeatFilter = Root + "/+/" + HeartbeatKind;
    public const string AlarmFilter = Root + "/+/" + AlarmKind;
    public const string AckFilter = Root + "/+/" + AckKind;

    public static string Command(string amrId) => Build(amrId, CommandKind);
    public static string Telemetry(string amrId) => Build(amrId, TelemetryKind);
    public static string Heartbeat(string amrId) => Build(amrId, HeartbeatKind);
    public static string Alarm(string amrId) => Build(amrId, AlarmKind);
    public static string Ack(string amrId) => Build(amrId, AckKind);

    private static string Build(string amrId, string kind) => $"{Root}/{amrId}/{kind}";
}
