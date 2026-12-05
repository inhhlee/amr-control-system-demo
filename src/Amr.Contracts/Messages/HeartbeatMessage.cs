using System.Text.Json.Serialization;

namespace Amr.Contracts.Messages;

public sealed record HeartbeatMessage(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("ts")] long Timestamp,
    [property: JsonPropertyName("status")] string Status);
