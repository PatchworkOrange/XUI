using System.ComponentModel;

namespace XUI.Diagrams;

/// <summary>
/// A shape the toolbox offers: its kind, starting text, size, color and icon.
/// </summary>
[TypeConverter(typeof(Design.NewObjectConverter<ShapeTemplate>))]
public class ShapeTemplate
{
    public ShapeTemplate()
    {
    }

    public ShapeTemplate(string name, DiagramShapeKind kind, string group, float width = 120, float height = 60, string text = "")
    {
        Name = name;
        Kind = kind;
        Group = group;
        Width = width;
        Height = height;
        Text = text;
    }

    [DefaultValue(""), Localizable(true)]
    public string Name { get; set; } = "";

    [DefaultValue(DiagramShapeKind.Rectangle)]
    public DiagramShapeKind Kind
 { get; set; }

    [DefaultValue(""), Localizable(true), Description("Heading the template is listed under.")]
    public string Group { get; set; } = "";

    [DefaultValue(""), Localizable(true), Description("Text the new shape starts with.")]
    public string Text { get; set; } = "";

    [DefaultValue(120f)]
    public float Width { get; set; } = 120;

    [DefaultValue(60f)]
    public float Height { get; set; } = 60;

    [DefaultValue(-1)]
    public int ColorSlot { get; set; } = -1;

    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    [DefaultValue("")]
    public string Glyph { get; set; } = "";

    public override string ToString() => Name;

    /// <summary>
    /// The built-in palette: basic shapes and the flowchart set.
    /// </summary>
    public static List<ShapeTemplate> Defaults() =>
    [
        new("Rectangle", DiagramShapeKind.Rectangle, "Basic"), new(
            "Rounded",
            DiagramShapeKind.RoundedRectangle,
            "Basic"), new("Ellipse", DiagramShapeKind.Ellipse, "Basic", 100, 70),
        new(
            "Triangle",
            DiagramShapeKind.Triangle,
            "Basic",
            90,
            80), new("Hexagon", DiagramShapeKind.Hexagon, "Basic", 110, 70), new("Star", DiagramShapeKind.Star, "Basic", 80, 80),
        new("Note", DiagramShapeKind.Note, "Basic", 120, 80), new("Text", DiagramShapeKind.Text, "Basic", 120, 40, "Text"),
        new(
            "Start / end",
            DiagramShapeKind.Terminator,
            "Flowchart",
            120,
            50,
            "Start") { ColorSlot = 2 }, new("Process", DiagramShapeKind.Rectangle, "Flowchart", 120, 60, "Process") { ColorSlot = 0 },
        new(
            "Decision",
            DiagramShapeKind.Diamond,
            "Flowchart",
            130,
            80,
            "Decision?") { ColorSlot = 3 }, new("Data", DiagramShapeKind.Parallelogram, "Flowchart", 130, 60, "Data") { ColorSlot = 1 },
        new(
            "Document",
            DiagramShapeKind.Document,
            "Flowchart",
            120,
            70,
            "Document"), new("Database", DiagramShapeKind.Cylinder, "Flowchart", 90, 80, "Database"),
        new(
            "Subprocess",
            DiagramShapeKind.PredefinedProcess,
            "Flowchart",
            130,
            60,
            "Subprocess"), new("Manual input", DiagramShapeKind.ManualInput, "Flowchart", 120, 60, "Input"),
        new("Trapezoid", DiagramShapeKind.Trapezoid, "Flowchart", 120, 60, "Manual"),
    ];
}
