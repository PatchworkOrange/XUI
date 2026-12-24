using XUI.Controls;
using XUI.Theming;

namespace XUI.Spreadsheet;

internal sealed class SignatureTip : XControl
{
    private string _name = "";

    private string[] _args = Array.Empty<string>();

    private int _arg;

    private Font? _bold;

    public SignatureTip()
    {
        SetStyle(ControlStyles.Selectable, value: false);
    }

    public void Set(string name, string signature, int arg, Font font)
    {
        _name = name;
        _arg = arg;
        Font = font;
        _args = ((signature.Length == 0) ? Array.Empty<string>() : signature.Split(", "));
        if (_bold == null || _bold.Size != font.Size)
        {
            _bold?.Dispose();
            _bold = new Font(font, FontStyle.Bold);
        }

        Text = name + "(" + signature + ")";
        int num = S(16);
        foreach (var item3 in Parts())
        {
            string item = item3.Item1;
            Font item2 = item3.Item2;
            num += TextRenderer.MeasureText(item, item2, Size.Empty, TextFormatFlags.NoPadding).Width;
        }

        Size = new Size(num, Font.Height + S(10));
        Invalidate();
    }

    private IEnumerable<(string, Font)> Parts()
    {
        yield return (_name + "(", Font);
        int hot = ((_args.Length == 0) ? (-1) : Math.Min(_arg, _args.Length - 1));
        if (hot >= 0 && _args[hot] == "…" && hot > 0)
        {
            hot--;
        }

        for (int i = 0; i < _args.Length; i++)
        {
            yield return (((i > 0) ? ", " : "") + _args[i], (i == hot) ? _bold ?? Font : Font);
        }

        yield return (")", Font);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        XTheme theme = XControl.Theme;
        using (SolidBrush brush = new SolidBrush(theme.MenuBack))
        {
            graphics.FillRectangle(brush, ClientRectangle);
        }

        using (Pen pen = new Pen(theme.MenuBorder))
        {
            graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        int num = S(8);
        foreach (var item3 in Parts())
        {
            string item = item3.Item1;
            Font item2 = item3.Item2;
            int width = TextRenderer.MeasureText(graphics, item, item2, Size.Empty, TextFormatFlags.NoPadding).Width;
            TextRenderer.DrawText(
                graphics,
                item,
                item2,
                new Rectangle(num, 0, width + 2, Height),
                (item2 == _bold) ? theme.Text : theme.TextMuted,
                TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            num += width;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _bold?.Dispose();
        }

        base.Dispose(disposing);
    }
}
