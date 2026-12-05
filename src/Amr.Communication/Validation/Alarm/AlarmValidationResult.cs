
using Amr.Contracts.Messages;

namespace Amr.Communication.Validation;

public sealed class AlarmValidationResult
{
    private AlarmValidationResult(AlarmMessage? message, DateTimeOffset? receivedAtUtc, ValidationError? error)
    {
        Message = message;
        ReceivedAtUtc = receivedAtUtc;
        Error = error;
    }

    public bool IsValid => Message is not null;
    public AlarmMessage? Message { get; }
    public DateTimeOffset? ReceivedAtUtc { get; }
    public ValidationError? Error { get; }

    internal static AlarmValidationResult Success(AlarmMessage message, DateTimeOffset receivedAtUtc) => new(message, receivedAtUtc, null);
    internal static AlarmValidationResult Failure(ValidationError error) => new(null, null, error);
}

