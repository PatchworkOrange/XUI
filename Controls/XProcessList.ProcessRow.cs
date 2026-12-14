using System.Diagnostics;

namespace XUI.Controls;

public partial class XProcessList
{
    private sealed record ProcessRow(int Pid, string Name, long MemoryBytes, int Threads, TimeSpan CpuTime);
}
