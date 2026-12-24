using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace XUI.Docking;

/// <summary>
/// A dockable window for <see cref="XDockPanel"/>: tool window or document. Drop controls on it.
/// Its position is entirely described by DockState / DockGroup / DockOrder, so designed layouts serialize.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Text))]
[Designer("XUI.Design.XDockPaneDesigner, XUI")]
[Description("A dockable tool window or document for XDockPanel.")]
public class XDockPane : Panel
{
    private DockState _state = DockState.DockLeft;
    private DockState _lastDocked = DockState.DockLeft;
    private int _group;
    private int _order;
    private int _lastGroup;
    private string _glyph = "";
    private Image? _image;
    private bool _allowClose = true;
    private bool _allowFloat = true;
    private bool _allowAutoHide = true;
    private bool _modified;
    private Rectangle _floatBounds = Rectangle.Empty;
    private string _toolTip = "";

    public XDockPane()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Text = "Pane";
    }

    public XDockPane(string text, DockState state = DockState.DockLeft) : this()
    {
        Text = text;
        _state = state;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal XDockPanel? Owner { get; set; }

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Category("Appearance"), Localizable(true), AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            base.Text = value;
            Owner?.OnPaneChanged(this);
        }
    }

    [Category("Docking"), DefaultValue(DockState.DockLeft), Description("Where the pane lives.")]
    public DockState DockState
    {
        get => _state;
        set
        {
            if (_state == value)
            {
                return;
            }

            var old = _state;
            if (old.IsDocked() || old.IsAutoHide() || old == DockState.Document)
            {
                _lastDocked = old.ToDocked();
                if (!_floatPrepared)
                {
                    _lastGroup = _group;
                }
            }

            _floatPrepared = false;
            _state = value;
            Owner?.OnPaneStateChanged(this, old);
        }
    }

    /// <summary>
    /// Panes with the same DockState and DockGroup are tabs of one group; groups are ordered by this number.
    /// </summary>
    [Category("Docking"), DefaultValue(0)]
    public int DockGroup
    {
        get => _group;
        set
        {
            _group = value;
            Owner?.OnPaneChanged(this);
        }
    }

    [Category("Docking"), DefaultValue(0), Description("Tab order inside the group.")]
    public int DockOrder
    {
        get => _order;
        set
        {
            _order = value;
            Owner?.OnPaneChanged(this);
        }
    }

    [Category("Docking"), Description("Size and position when floating (empty = automatic).")]
    public Rectangle FloatBounds
    {
        get => _floatBounds;
        set => _floatBounds = value;
    }

    private bool ShouldSerializeFloatBounds() => !_floatBounds.IsEmpty;
    private void ResetFloatBounds() => _floatBounds = Rectangle.Empty;

    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    [Category("Appearance"), DefaultValue(""), Description("Icon-font glyph (e.g. E8B7).")]
    public string Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value ?? "";
            Owner?.OnPaneChanged(this);
        }
    }

    [Category("Appearance"), DefaultValue(null)]
    public Image? Image
    {
        get => _image;
        set
        {
            _image = value;
            Owner?.OnPaneChanged(this);
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("Shows a dot on the document tab (unsaved changes).")]
    public bool IsModified
    {
        get => _modified;
        set
        {
            _modified = value;
            Owner?.OnPaneChanged(this);
        }
    }

    /// <summary>
    /// A pinned document tab stays at the front of its group, shows a pin instead of the close button, and survives "Close All But Pinned".
    /// </summary>
    [Category("Behavior"), DefaultValue(false), Description("Pinned document tab: kept at the front, not closed by Close All But Pinned.")]
    public bool IsPinned
    {
        get => _pinned;
        set
        {
            if (_pinned == value)
            {
                return;
            }

            _pinned = value;
            Owner?.OnPaneChanged(this);
            Owner?.OnPinnedChanged(this);
        }
    }

    private bool _pinned;

    [Category("Behavior"), DefaultValue(""), Localizable(true)]
    public string ToolTipText
    {
        get => _toolTip;
        set => _toolTip = value ?? "";
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AllowClose
    {
        get => _allowClose;
        set
        {
            _allowClose = value;
            Owner?.OnPaneChanged(this);
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AllowFloat
    {
        get => _allowFloat;
        set => _allowFloat = value;
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AllowAutoHide
    {
        get => _allowAutoHide;
        set
        {
            _allowAutoHide = value;
            Owner?.OnPaneChanged(this);
        }
    }

    internal void SetGroupSilently(int group) => _group = group;

    private bool _floatPrepared;

    /// <summary>
    /// Remembers the docked group, then moves to a floating-window group (before DockState = Float).
    /// </summary>
    internal void PrepareFloat(int floatGroup)
    {
        if (_state.IsDocked() || _state.IsAutoHide() || _state == DockState.Document)
        {
            _lastGroup = _group;
            _floatPrepared = true;
        }

        _group = floatGroup;
    }

    /// <summary>
    /// The docked state to return to (used by Show after Hidden/Float).
    /// </summary>
    [Browsable(false)]
    public DockState LastDockedState => _lastDocked;

    /// <summary>
    /// The DockGroup it had in LastDockedState.
    /// </summary>
    [Browsable(false)]
    public int LastDockedGroup => _lastGroup;

    [Browsable(false)]
    public bool IsDocument => _state == DockState.Document;

    /// <summary>
    /// A document in a floating document window.
    /// </summary>
    [Browsable(false)]
    public bool IsFloatingDocument => _state == DockState.Float && _lastDocked == DockState.Document;

    // Positioned by the dock panel.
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

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override AnchorStyles Anchor
    {
        get => base.Anchor;
        set => base.Anchor = value;
    }

    /// <summary>
    /// Makes this pane visible and active (restores it if hidden or auto-hidden).
    /// </summary>
    public void Activate() => Owner?.ActivatePane(this);

    /// <summary>
    /// Closes (hides) the pane; raises PaneClosing.
    /// </summary>
    public bool Close() => Owner?.ClosePane(this) ?? false;

    public override string ToString() => $"{Text} ({_state})";
}
