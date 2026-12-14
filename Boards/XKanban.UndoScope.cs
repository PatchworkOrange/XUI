namespace XUI.Boards;

public partial class XKanban
{
    private readonly struct UndoScope(XKanban k) : IDisposable
    {
        public void Dispose() => k.EndUndoGroup();
    }
}
