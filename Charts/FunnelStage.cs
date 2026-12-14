using System.Data;

namespace XUI.Charts;

/// <summary>
/// One step of a funnel.
/// </summary>
public readonly record struct FunnelStage(string Name, double Value);
