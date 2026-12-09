namespace Amr.Communication.Mqtt;

/// <summary>재접속 정책 표준화 및 안전성 확보</summary>
public sealed record ReconnectOptions
{
    public TimeSpan Delay { get; init; } = TimeSpan.FromSeconds(5);
    public int MaxAttempts { get; init; } = 5;

    public void Validate()
    {
        if (Delay < TimeSpan.FromMilliseconds(1) || Delay > TimeSpan.FromHours(1))
            throw new ArgumentOutOfRangeException(nameof(Delay));
        if (MaxAttempts is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(MaxAttempts));
    }
}

/// <summary>
/// 재접속 상태 전파
/// </summary>
/// <param name="Attempt"></param>
/// <param name="Maximum"></param>
/// <param name="DelaySeconds"></param>
/// <param name="Reason"></param>
public sealed record ReconnectNotice(int Attempt, int Maximum, double DelaySeconds, string Reason);
