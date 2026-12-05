using System.Text.Json.Serialization;

namespace Amr.Contracts.Messages;

public sealed record CommandMessage(
    [property: JsonPropertyName("cmdId")] string CommandId,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("ts")] long Timestamp,
    [property: JsonPropertyName("param")] CommandParameters Parameters);

public sealed record CommandParameters(
    [property: JsonPropertyName("x"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? X = null,
    [property: JsonPropertyName("y"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? Y = null);
