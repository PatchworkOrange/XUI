namespace XUI.Docking;

public partial class XDockPanel
{
    internal readonly record struct GuideHit(GuideKind Kind, Group? Group);
}
