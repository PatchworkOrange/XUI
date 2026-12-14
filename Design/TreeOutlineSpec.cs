using System.Text;
using XUI.Navigation;

namespace XUI.Design;

internal sealed class TreeOutlineSpec : IOutlineSpec
{
    public string Title => "TreeNode Editor";

    public int MaxDepth => int.MaxValue;

    public OutlineModel NewModel()
    {
        return new TreeNodeModel
        {
            Text = "Node"
        };
    }

    public List<ONode> Parse(string outline)
    {
        List<ONode> list = new List<ONode>();
        List<ONode> list2 = new List<ONode>();
        foreach (var item5 in GlyphPainter.ParseOutline(outline))
        {
            int item = item5.Level;
            string item2 = item5.Text;
            string item3 = item5.Glyph;
            ONode item4 = new ONode(new TreeNodeModel
            {
                Text = item2,
                Glyph = item3
            });
            int num = Math.Min(item, list2.Count);
            if (num == 0)
            {
                list.Add(item4);
            }
            else
            {
                list2[num - 1].Children.Add(item4);
            }

            if (list2.Count > num)
            {
                list2.RemoveRange(num, list2.Count - num);
            }

            list2.Add(item4);
        }

        return list;
    }

    public string Serialize(List<ONode> roots)
    {
        StringBuilder sb = new StringBuilder();
        Walk(roots, 0);
        return sb.ToString().TrimEnd('\n');
        void Walk(List<ONode> nodes, int level)
        {
            foreach (ONode node in nodes)
            {
                sb.Append(' ', level * 2).Append(OutlineGrammar.Join(node.Model.Text, node.Model.Glyph)).Append('\n');
                Walk(node.Children, level + 1);
            }
        }
    }
}
