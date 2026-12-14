using XUI.Diagrams;

namespace XUI.Design;

public sealed class XDiagramDesigner : XDataDesigner
{
    protected override string DataProperty => "DiagramData";

    protected override string EditVerb => "Edit diagram…";

    protected override string FileFilter => "Diagram XML|*.xml";

    protected override (Control, Func<string>, string) CreateEditor(string data)
    {
        XDiagram xDiagram = (XDiagram)Control;
        Panel panel = new Panel
        {
            BackColor = Color.Transparent
        };
        XDiagram diagram = new XDiagram
        {
            Dock = DockStyle.Fill,
            ShowGrid = xDiagram.ShowGrid,
            SnapToGrid = xDiagram.SnapToGrid,
            GridSize = xDiagram.GridSize,
            DefaultRouting = xDiagram.DefaultRouting,
            DefaultEndArrow = xDiagram.DefaultEndArrow
        };
        XDiagramToolbox value = new XDiagramToolbox
        {
            Dock = DockStyle.Left,
            Width = 180,
            Diagram = diagram
        };
        panel.Controls.Add(diagram);
        panel.Controls.Add(value);
        if (data.Length > 0)
        {
            diagram.DiagramData = data;
        }

        return (panel, () => (diagram.Shapes.Count == 0)
            ? ""
            : diagram.SaveXml(), "Drag shapes in from the left; drag from a shape's dots to connect; double-click to type; right-click for colors, routing, arrows and Arrange.");
    }

    protected override string ImportFile(string path)
    {
        return File.ReadAllText(path);
    }
}
