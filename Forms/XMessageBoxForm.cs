using System.ComponentModel;
using XUI.Controls;
using XUI.Theming;

namespace XUI.Forms;

/// <summary>
/// The window behind <see cref="XMessageBox"/>. The designer holds the three-button layout; unused buttons are
/// hidden and the window is sized to the message.
/// </summary>
[ToolboxItem(false)]
internal sealed partial class XMessageBoxForm : XForm
{
    private readonly MessageBoxIcon _icon;

    public XMessageBoxForm()
    {
        InitializeComponent();
    }

    public XMessageBoxForm(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        : this()
    {
        _icon = icon;
        Text = caption;
        Font = SystemFonts.MessageBoxFont ?? Font;
        _bar.BackColor = ThemeManager.Current.SurfaceAlt;

        int iconW = icon == MessageBoxIcon.None ? 0 : S(48);
        var textSize = TextRenderer.MeasureText(text, Font, new Size(S(460), 0), TextFormatFlags.WordBreak);
        var specs = buttons switch
        {
            MessageBoxButtons.OKCancel => new[] { ("OK", DialogResult.OK), ("Cancel", DialogResult.Cancel) },
            MessageBoxButtons.YesNo => [("Yes", DialogResult.Yes), ("No", DialogResult.No)],
            MessageBoxButtons.YesNoCancel => [("Yes", DialogResult.Yes), ("No", DialogResult.No), ("Cancel", DialogResult.Cancel)],
            MessageBoxButtons.RetryCancel => [("Retry", DialogResult.Retry), ("Cancel", DialogResult.Cancel)],
            MessageBoxButtons.AbortRetryIgnore => [
                ("Abort", DialogResult.Abort),
                ("Retry", DialogResult.Retry),
                ("Ignore", DialogResult.Ignore)],
            _ => [("OK", DialogResult.OK)],
        };

        // The rightmost buttons are used; the designer spaces them for the three-button case.
        XButton[] all = [_button1, _button2, _button3];
        int first = all.Length - specs.Length;
        for (int i = 0; i < all.Length; i++)
        {
            var b = all[i];
            if (i < first)
            {
                b.Visible = false;
                continue;
            }

            var (buttonText, result) = specs[i - first];
            b.Text = buttonText;
            b.DialogResult = result;
            b.Style = i == first ? ButtonStyle.Primary : ButtonStyle.Standard;
            if (i == first)
            {
                AcceptButton = b;
            }

            if (result is DialogResult.Cancel or DialogResult.No && i == all.Length - 1)
            {
                CancelButton = b;
            }
        }

        if (CancelButton == null && specs.Length == 1)
        {
            CancelButton = all[^1];
        }

        // wide enough for the text and for the button row (16 px margins, 8 px gaps)
        int contentW = Math.Max(Math.Max(S(280), textSize.Width + iconW + S(40)), specs.Length * S(96) + (specs.Length - 1) * S(8) + S(32));
        int titleH = TitleBar.Height * DeviceDpi / 96;
        _message.Text = text;
        _message.Location = new Point(S(20) + iconW, titleH + S(20));
        _message.Size = new Size(textSize.Width + S(4), Math.Max(textSize.Height, iconW > 0 ? S(32) : 0));

        // size the area below the title bar (a ClientSize set here would come out a caption too tall)
        SetDialogContentSize(new Size(contentW, _message.Bottom - titleH + S(24) + _bar.Height));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_icon == MessageBoxIcon.None)
        {
            return;
        }

        var t = ThemeManager.Current;
        var (color, glyph) = _icon switch
        {
            MessageBoxIcon.Error => (t.Danger, "✕"),
            MessageBoxIcon.Warning => (t.Warning, "!"),
            MessageBoxIcon.Question => (t.Accent, "?"),
            _ => (t.Accent, "i"),
        };
        int s = S(32);
        var r = new Rectangle(S(20), TitleBar.Height * DeviceDpi / 96 + S(20), s, s);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var b = new SolidBrush(color))
        {
            e.Graphics.FillEllipse(b, r);
        }

        using var f = new Font(Font.FontFamily, Font.Size * 1.5f, FontStyle.Bold);
        TextRenderer.DrawText(e.Graphics, glyph, f, r, ColorUtil.Luminance(color) > 0.55 ? Color.Black : Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
