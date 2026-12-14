using XUI.Forms;

namespace XUI.Theming;

/// <summary>
/// "New theme from colors": background, accent, optional text and second accent, with a live preview.
/// </summary>
internal sealed partial class ThemeGeneratorDialog : XForm
{
    public XTheme? Result
 { get; private set; }

    public ThemeGeneratorDialog()
    {
        InitializeComponent();
    }

    public ThemeGeneratorDialog(XTheme start)
        : this()
    {
        _back.Color = start.Window;
        _accent.Color = start.Accent;
        _text.Color = Color.Empty;
        _accent2.Color = start.AccentGradientEnd;
        Refresh();
    }

    private void CreateButton_Click(object? sender, EventArgs e)
    {
        Result = Build();
        DialogResult = DialogResult.OK;
        Close();
    }

    private void Input_Changed(object? sender, EventArgs e)
    {
        Refresh();
    }

    private XTheme Build() => ThemeGenerator.Generate(_name.Text.Trim().Length > 0
        ? _name.Text.Trim()
        : "My Theme", _back.Color, _accent.Color,
        _text.Color.IsEmpty ? null : _text.Color, _accent2.Color.IsEmpty ? null : _accent2.Color, _accentTitle.Checked);

    public override void Refresh()
    {
        if (_preview == null)
        {
            // Called before InitializeComponent has created the controls.
            base.Refresh();
            return;
        }

        _preview.PreviewTheme = Build();
        base.Refresh();
    }
}
