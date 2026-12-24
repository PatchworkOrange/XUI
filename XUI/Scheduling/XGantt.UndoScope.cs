namespace XUI.Scheduling;

public partial class XGantt
{
    private readonly struct UndoScope(XGantt owner) : IDisposable
    {
        public void Dispose() => owner.EndUndoGroup();
    }
}
