using System.Data;

namespace XUI.Charts;

public sealed class FunnelStageEventArgs(int index, FunnelStage stage) : EventArgs
{
    public int Index { get; } = index;
    public FunnelStage Stage { get; } = stage;
}
