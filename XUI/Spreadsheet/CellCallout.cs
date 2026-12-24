using System.ComponentModel;
using XUI.Controls;
using XUI.Theming;

namespace XUI.Spreadsheet;

internal sealed class CellCallout : XControl
{
    private readonly bool _note;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Title { get; set; } = "";

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Body { get; set; } = "";

    private Color Back
    {
        get
        {
            Color result;
            if (_note)
            {
                result = (XControl.Theme.IsDark ? Color.FromArgb(74, 68, 42) : Color.FromArgb(255, 248, 214));
            }
            else
            {
                result = XControl.Theme.MenuBack;
            }

            return result;
        }
    }

    public CellCallout(bool note)
    {
        _note = note;
        SetStyle(ControlStyles.Selectable, value: false);
    }

    public Size Measure(int maxWidth)
    {
        int num = S(8);
        Size size = TextRenderer.MeasureText(
            Body,
            Font,
            new Size(maxWidth - 2 * num, int.MaxValue),
            TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
        return new Size(Math.Min(maxWidth, size.Width + 2 * num + S(2)), size.Height + 2 * num);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        XTheme theme = XControl.Theme;
        using (SolidBrush brush = new SolidBrush(Back))
        {
            graphics.FillRectangle(brush, ClientRectangle);
        }

        using (Pen pen = new Pen(_note ? ColorUtil.Blend(Back, theme.Text, 0.35f) : theme.MenuBorder))
        {
            graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        if (!_note)
        {
            using SolidBrush brush2 = new SolidBrush(theme.Accent);
            graphics.FillRectangle(brush2, 0, 0, S(3), Height);
        }

        int num = S(8);
        TextRenderer.DrawText(
            graphics,
            Body,
            Font,
            Rectangle.FromLTRB(num, num, Width - num, Height - num),
            theme.Text,
            TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
    }
}
