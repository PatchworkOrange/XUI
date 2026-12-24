namespace XUI.Layout;

public class LayoutElementEventArgs(LayoutElement element) : EventArgs
{
    public LayoutElement Element { get; } = element;
}
