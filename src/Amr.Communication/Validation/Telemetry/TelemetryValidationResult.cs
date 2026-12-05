using Amr.Contracts.Messages;

namespace Amr.Communication.Validation;

public sealed class TelemetryValidationResult
{
    private TelemetryValidationResult(TelemetryMessage? message, DateTimeOffset? receivedAtUtc, ValidationError? error)
    {
        Message = message;
        ReceivedAtUtc = receivedAtUtc;
        Error = error;
    }

    public bool IsValid => Message is not null;
    public TelemetryMessage? Message { get; }
    public DateTimeOffset? ReceivedAtUtc { get; }
    public ValidationError? Error { get; }

    internal static TelemetryValidationResult Success(TelemetryMessage message, DateTimeOffset receivedAtUtc) => new(message, receivedAtUtc, null);
    internal static TelemetryValidationResult Failure(ValidationError error) => new(null, null, error);
}
