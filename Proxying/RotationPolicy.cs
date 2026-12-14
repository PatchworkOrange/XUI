namespace XUI.Proxying;

/// <summary>
/// Rotation triggers: every <see cref="IntervalMinutes"/> minutes and/or every
/// <see cref="RequestsPerProxy"/> uses (whichever comes first; 0 disables that
/// trigger). Uses are counted by the caller via <see cref="ProxyRotator.RecordUse"/>.
/// </summary>
public sealed record RotationPolicy(
    int IntervalMinutes = 0,
    int RequestsPerProxy = 0,
    RotationStrategy Strategy = RotationStrategy.Sequential)
{
    public bool TimeEnabled => IntervalMinutes > 0;
    public bool CountEnabled => RequestsPerProxy > 0;
}
