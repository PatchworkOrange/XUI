using XUI.Forms;

namespace XUI.Spreadsheet;

internal sealed partial class PromptForm : XForm
{
    public PromptForm()
    {
        InitializeComponent();
    }

    private PromptForm(string title, string label, string initial, bool multiline, Font font)
        : this()
    {
        Text = title;
        Font = font;
        _label.Text = label;
        _box.Text = initial.Replace("\r\n", "\n").Replace("\n", "\r\n");
        if (multiline)
        {
            // The multi-line variant is the designed layout with a taller box; Enter then makes new lines.
            int extra = LogicalToDeviceUnits(110) - _box.Height;
            _box.Multiline = true;
            _box.ScrollBars = ScrollBars.Vertical;
            _box.Height += extra;
            _ok.Top += extra;
            _cancel.Top += extra;
            ClientSize = new Size(ClientSize.Width, ClientSize.Height + extra);
            AcceptButton = null;
        }
    }

    public static string? Ask(IWin32Window? owner, string title, string label, string initial, bool multiline, Font font)
    {
        using PromptForm promptForm = new PromptForm(title, label, initial, multiline, font);
        return promptForm.ShowDialog(owner) == DialogResult.OK ? promptForm._box.Text.Replace("\r\n", "\n") : null;
    }
}
