using System.Diagnostics;

namespace XUI.Controls;

public partial class XConnectionList
{
    // ---------------------------------------------------------------- table parsing

    private sealed record RawConn(string Local, string Remote, string State, int Pid);
}
