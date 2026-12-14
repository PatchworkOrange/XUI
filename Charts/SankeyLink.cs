using System.Data;

namespace XUI.Charts;

/// <summary>
/// A flow of a Sankey diagram.
/// </summary>
public readonly record struct SankeyLink(string Source, string Target, double Value);
