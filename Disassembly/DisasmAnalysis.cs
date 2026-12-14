namespace XUI.Disassembly;

/// <summary>
/// Function-start detection and cross-reference counting over a linear sweep.
/// </summary>
public static class DisasmAnalysis
{
    /// <returns>
    /// Function starts (entry point plus direct call targets that land on instruction
    /// boundaries) and a per-target reference count for direct call/jump targets.
    /// </returns>
    public static (HashSet<ulong> Functions, Dictionary<ulong, int> Xrefs) Analyze(
        IReadOnlyList<DisasmInstruction> instructions, ulong rangeStart, ulong rangeEnd, ulong entryPoint)
    {
        var boundaries = new HashSet<ulong>(instructions.Count);
        foreach (var ins in instructions)
        {
            boundaries.Add(ins.Address);
        }

        var functions = new HashSet<ulong>();
        if (entryPoint >= rangeStart && entryPoint < rangeEnd && boundaries.Contains(entryPoint))
        {
            functions.Add(entryPoint);
        }

        var xrefs = new Dictionary<ulong, int>();
        foreach (var ins in instructions)
        {
            if (ins.BranchTarget is not { } target)
            {
                continue;
            }

            if (target < rangeStart || target >= rangeEnd || !boundaries.Contains(target))
            {
                continue;
            }

            xrefs[target] = xrefs.GetValueOrDefault(target) + 1;
            if (ins.IsCall)
            {
                functions.Add(target);
            }
        }

        return (functions, xrefs);
    }
}
