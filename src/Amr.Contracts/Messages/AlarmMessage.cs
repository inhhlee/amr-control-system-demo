using System.Text.Json.Serialization;

namespace Amr.Contracts.Messages;

public sealed record AlarmMessage(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("ts")] long Timestamp,
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("level")] string Level,
    [property: JsonPropertyName("alarmState")] string AlarmState,
    [property: JsonPropertyName("message"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Message = null);
