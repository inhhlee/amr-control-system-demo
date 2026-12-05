using System.Text.Json.Serialization;

namespace Amr.Contracts.Messages;

public sealed record AckMessage(
    [property: JsonPropertyName("cmdId")] string CommandId,
    [property: JsonPropertyName("result")] string Result,
    [property: JsonPropertyName("ts")] long Timestamp,
    [property: JsonPropertyName("id"), JsonPropertyOrder(-1), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Id = null,
    [property: JsonPropertyName("reason"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Reason = null);
