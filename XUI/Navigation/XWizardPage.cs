using System.ComponentModel;

namespace XUI.Navigation;

/// <summary>
/// A page of <see cref="XWizard"/>. Drop controls on it.
/// </summary>
[ToolboxItem(false)]
[Designer("XUI.Design.XWizardPageDesigner, XUI")]
[DefaultProperty(nameof(Text))]
public class XWizardPage : Panel
{
    private string _description = "";
    private string _glyph = "";
    private bool _allowNext = true;
    private bool _allowBack = true;
    private bool _skippable;
    private StepState _state;

    public XWizardPage()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Padding = new Padding(24, 8, 24, 8);
    }

    public XWizardPage(string title, string description = "") : this()
    {
        Text = title;
        _description = description;
    }

    private XWizard? Wizard => Parent as XWizard;

    private void Notify() => Wizard?.OnPageChanged(this);

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Category("Appearance"), Localizable(true), System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            base.Text = value;
            Notify();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true), Description("Shown under the page title and in the stepper.")]
    public string Description
    {
        get => _description;
        set
        {
            _description = value ?? "";
            Notify();
        }
    }

    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    [Category("Appearance"), DefaultValue(""), Description("Glyph shown in the stepper instead of the number.")]
    public string Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value ?? "";
            Notify();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Enables Next (set false until the page is valid).")]
    public bool AllowNext
    {
        get => _allowNext;
        set
        {
            _allowNext = value;
            Notify();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AllowBack
    {
        get => _allowBack;
        set
        {
            _allowBack = value;
            Notify();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Shows a Skip button on this page.")]
    public bool Skippable
    {
        get => _skippable;
        set
        {
            _skippable = value;
            Notify();
        }
    }

    [Category("Appearance"), DefaultValue(StepState.Auto), Description("Error marks the step red in the stepper.")]
    public StepState StepState
    {
        get => _state;
        set
        {
            _state = value;
            Notify();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override DockStyle Dock
    {
        get => base.Dock;
        set => base.Dock = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new Point Location
    {
        get => base.Location;
        set => base.Location = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new Size Size
    {
        get => base.Size;
        set => base.Size = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new bool Visible
    {
        get => base.Visible;
        set => base.Visible = value;
    }

    /// <summary>
    /// Makes this the wizard's current page.
    /// </summary>
    public void SelectThisPage() => Wizard?.SelectPage(this);
}
