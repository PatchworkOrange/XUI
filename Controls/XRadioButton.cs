using System.ComponentModel;
using XUI.Drawing;

namespace XUI.Controls;

/// <summary>
/// Themed radio button. Radios with the same parent (and GroupName) are mutually exclusive.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(CheckedChanged)), DefaultProperty(nameof(Checked))]
[Designer(typeof(XUI.Design.XCheckControlDesigner))]
[Description("Themed radio button with animated dot.")]
public class XRadioButton : XCheckControlBase
{
    private string _group = "";

    public XRadioButton()
    {
        Text = "Radio button";
    }

    [Category("Behavior"), DefaultValue(""), Description("Radios in the same container and group are exclusive.")]
    public string GroupName
    {
        get => _group;
        set => _group = value ?? "";
    }

    protected override void OnClick(EventArgs e)
    {
        Checked = true;
        base.OnClick(e);
    }

    protected override void OnCheckedChanged(EventArgs e)
    {
        if (Checked && Parent != null)
        {
            foreach (var r in Parent.Controls.OfType<XRadioButton>())
            {
                if (r != this && r._group == _group)
                {
                    r.Checked = false;
                }
            }
        }

        base.OnCheckedChanged(e);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var (box, text) = LayoutParts();
        float p = CheckProgress.Value;
        float h = HoverProgress.Value;
        var rf = new RectangleF(box.X, box.Y, box.Width, box.Height);
        var fill = Enabled ? CheckedFill : Theme.TextDisabled;
        if (Checked || p > 0)
        {
            Painter.FillShape(g, fill, rf, rf.Width / 2, CornerShape);
            float dot = rf.Width * (0.22f + 0.12f * h) * Math.Clamp(p, 0, 1.2f) * 2;
            var dr = new RectangleF(rf.X + (rf.Width - dot) / 2, rf.Y + (rf.Height - dot) / 2, dot, dot);
            Painter.FillShape(g, MarkColor, dr, dot / 2, CornerShape);
        }
        else
        {
            Painter.FillShape(g, BoxFill(State, h), rf, rf.Width / 2, CornerShape);
            Painter.DrawShape(g, BoxBorder(State, h), S(1.2f), rf, rf.Width / 2, CornerShape);
        }

        PaintText(g, text);
    }
}
