namespace XUI.Design;

internal sealed class ONode(OutlineModel model)
{
    public OutlineModel Model { get; } = model;

    public List<ONode> Children { get; } = new List<ONode>();
}
