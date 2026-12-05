using System.Text.Json.Serialization;

namespace Amr.Contracts.Messages;

public sealed record TelemetryMessage(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("ts")] long Timestamp,
    [property: JsonPropertyName("pos")] TelemetryPosition Position,
    [property: JsonPropertyName("sp")] double Speed,
    [property: JsonPropertyName("state")] string State);

public sealed record TelemetryPosition(
    [property: JsonPropertyName("x")] double X,
    [property: JsonPropertyName("y")] double Y);
