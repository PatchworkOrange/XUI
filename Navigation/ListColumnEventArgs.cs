namespace XUI.Navigation;

public class ListColumnEventArgs(XListColumn column) : EventArgs
{
    public XListColumn Column { get; } = column;
}
