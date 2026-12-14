using System.Diagnostics;

namespace XUI.Controls;

public partial class XConnectionList
{
    private sealed record ConnRow(string Protocol, string Local, string Remote, string State, int Pid, string Process);
}
