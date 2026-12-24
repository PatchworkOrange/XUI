using System.ComponentModel;

namespace XUI.Editors;

/// <summary>
/// Themed masked text box (phone numbers, dates, IDs...). Wraps the native MaskedTextBox.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(TextChanged)), DefaultProperty(nameof(Mask))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Mask), nameof(PromptChar), nameof(HidePromptOnLeave))]
[Description("Themed masked text box.")]
public class XMaskedTextBox : XEditBase
{
    private MaskedTextBox M => (MaskedTextBox)Box;

    public XMaskedTextBox()
    {
        M.MaskInputRejected += (s, e) => MaskInputRejected?.Invoke(this, e);
    }

    protected override TextBoxBase CreateBox() => new MaskedTextBox();

    protected override void OnBoxTextChanged()
    {
        if (!IsSettingText)
        {
            OnTextChanged(EventArgs.Empty);
        }
    }

    public event MaskInputRejectedEventHandler? MaskInputRejected;

    [Category("Behavior"), DefaultValue(""), Localizable(true), Description("e.g. (999) 000-0000, 00/00/0000, >LL-0000")]
    public string Mask
    {
        get => M.Mask;
        set => M.Mask = value ?? "";
    }

    [Category("Behavior"), DefaultValue('_')]
    public char PromptChar
    {
        get => M.PromptChar;
        set => M.PromptChar = value;
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool HidePromptOnLeave
    {
        get => M.HidePromptOnLeave;
        set => M.HidePromptOnLeave = value;
    }

    [Category("Behavior"), DefaultValue(MaskFormat.IncludeLiterals)]
    public MaskFormat TextMaskFormat
    {
        get => M.TextMaskFormat;
        set => M.TextMaskFormat = value;
    }

    [Browsable(false)]
    public bool MaskCompleted => M.MaskCompleted;

    [Browsable(false)]
    public bool MaskFull => M.MaskFull;

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible), Category("Appearance")]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => Box.Text;
        set => Box.Text = value;
    }
}
