using Amr.Contracts.Messages;

namespace Amr.Communication.Validation;

public sealed class HeartbeatValidationResult
{
    private HeartbeatValidationResult(HeartbeatMessage? message, DateTimeOffset? receivedAtUtc, ValidationError? error)
    {
        Message = message;
        ReceivedAtUtc = receivedAtUtc;
        Error = error;
    }

    public bool IsValid => Message is not null;
    public HeartbeatMessage? Message { get; }
    public DateTimeOffset? ReceivedAtUtc { get; }
    public ValidationError? Error { get; }

    internal static HeartbeatValidationResult Success(HeartbeatMessage message, DateTimeOffset receivedAtUtc) => new(message, receivedAtUtc, null);
    internal static HeartbeatValidationResult Failure(ValidationErrorCode code, string field, string reason) =>
        new(null, null, new ValidationError(code, field, reason));
}
