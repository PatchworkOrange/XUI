namespace XUI.Ribbon;

public class RibbonItemEventArgs(XRibbonItem item) : EventArgs
{
    public XRibbonItem Item { get; } = item;
}
