using System.ComponentModel;

namespace XUI.Navigation;

public class StepClickEventArgs(int index) : CancelEventArgs
{
    public int Index { get; } = index;
}
