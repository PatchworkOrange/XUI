using System.Text;

namespace XUI.Design;

internal sealed class ListItemsOutlineSpec : IOutlineSpec
{
    public string Title => "ListView Items Editor";

    public int MaxDepth => 1;

    public OutlineModel NewModel()
    {
        return new ListItemModel
        {
            Text = "Item"
        };
    }

    public List<ONode> Parse(string outline)
    {
        List<ONode> list = new List<ONode>();
        foreach (string item in from l in (outline ?? "").Split('\n')
                                select l.TrimEnd('\r') into l
                                where l.Trim().Length > 0
                                select l)
        {
            string[] array = item.Split('|');
            list.Add(new ONode(new ListItemModel
            {
                Text = array[0].Trim(),
                Glyph = ((array.Length > 1) ? array[1].Trim() : ""),
                Description = ((array.Length > 2) ? array[2].Trim() : ""),
                Group = ((array.Length > 3) ? array[3].Trim() : ""),
                SubItems = ((array.Length > 4) ? array[4].Trim() : "")
            }));
        }

        return list;
    }

    public string Serialize(List<ONode> roots)
    {
        StringBuilder stringBuilder = new StringBuilder();
        foreach (ONode root in roots)
        {
            ListItemModel listItemModel = (ListItemModel)root.Model;
            stringBuilder
                .Append(OutlineGrammar.Join(
                    listItemModel.Text,
                    listItemModel.Glyph,
                    listItemModel.Description,
                    listItemModel.Group,
                    listItemModel.SubItems))
                .Append('\n');
        }

        return stringBuilder.ToString().TrimEnd('\n');
    }
}
