namespace XUI.Design;

internal interface IOutlineSpec
{
    string Title
    { get; }

    int MaxDepth
    { get; }

    OutlineModel NewModel();

    List<ONode> Parse(string outline);

    string Serialize(List<ONode> roots);
}
