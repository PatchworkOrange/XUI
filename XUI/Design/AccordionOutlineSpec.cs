using System.Text;

namespace XUI.Design;

internal sealed class AccordionOutlineSpec : IOutlineSpec
{
    public string Title => "Accordion Items Editor";

    public int MaxDepth => 2;

    public OutlineModel NewModel()
    {
        return new AccordionModel
        {
            Text = "Item"
        };
    }

    public List<ONode> Parse(string outline)
    {
        List<ONode> list = new List<ONode>();
        ONode? oNode = null;
        string[] array = (outline ?? "").Replace("\r\n", "\n").Split('\n');
        foreach (string text in array)
        {
            if (text.Trim().Length != 0)
            {
                bool flag = text.StartsWith(' ') || text.StartsWith('\t');
                string[] array2 = text.Trim().Split('|');
                AccordionModel model = new AccordionModel
                {
                    Text = array2[0].Trim(),
                    Glyph = ((array2.Length > 1) ? array2[1].Trim() : ""),
                    Badge = ((array2.Length > 2) ? array2[2].Trim() : "")
                };
                if (!flag || oNode == null)
                {
                    oNode = new ONode(model);
                    list.Add(oNode);
                }
                else
                {
                    oNode.Children.Add(new ONode(model));
                }
            }
        }

        return list;
    }

    public string Serialize(List<ONode> roots)
    {
        StringBuilder stringBuilder = new StringBuilder();
        foreach (ONode root in roots)
        {
            stringBuilder.Append(OutlineGrammar.Join(root.Model.Text, root.Model.Glyph)).Append('\n');
            foreach (ONode child in root.Children)
            {
                AccordionModel accordionModel = (AccordionModel)child.Model;
                stringBuilder
                    .Append("  ")
                    .Append(OutlineGrammar.Join(accordionModel.Text, accordionModel.Glyph, accordionModel.Badge))
                    .Append('\n');
            }
        }

        return stringBuilder.ToString().TrimEnd('\n');
    }
}
