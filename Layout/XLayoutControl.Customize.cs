using System.ComponentModel;
using XUI.Controls;

namespace XUI.Layout;

public partial class XLayoutControl
{
    internal const string DragFormat = "XUI.LayoutElement";

    private CustomizeOverlay? _overlay;
    private LayoutCustomizationForm? _custForm;
    private TextBox? _inline;
    private bool _allowCustomization = true;
    private readonly List<string> _custUndo = [];
    private readonly List<string> _custRedo = [];

    /// <summary>
    /// Raised when customization mode starts or ends.
    /// </summary>
    public event EventHandler? CustomizationModeChanged;

    [Category("Behavior"), DefaultValue(true), Description("Users can open customization from the right-click menu.")]
    public bool AllowCustomization
    {
        get => _allowCustomization;
        set => _allowCustomization = value;
    }

    /// <summary>
    /// Customization: the form is shown as a picture with every element outlined. Drag an element to any side of
    /// another (or into a group / tab page), drop it on the panel to hide it, drag hidden ones or new elements
    /// (empty space, separator, splitter, label, group, tabs) back in. Double-click a label to rename it, right-click
    /// for label position, size mode, group frame and caption, ungroup, required; Delete hides, Ctrl+Z undoes, Esc ends.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CustomizationMode
    {
        get => _overlay != null;
        set
        {
            if (value)
            {
                BeginCustomization();
            }
            else
            {
                EndCustomization();
            }
        }
    }

    /// <summary>
    /// Whether the floating panel opens with customization (off for embedding your own UI).
    /// </summary>
    [Category("Behavior"), DefaultValue(true)]
    public bool ShowCustomizationPanel { get; set; } = true;

    [Browsable(false)]
    public bool CanUndoCustomization => _custUndo.Count > 0;

    [Browsable(false)]
    public bool CanRedoCustomization => _custRedo.Count > 0;

    public void BeginCustomization()
    {
        if (_overlay != null)
        {
            return;
        }

        CancelRename();
        _custUndo.Clear();
        _custRedo.Clear();
        EnsureLayout();
        _overlay = new CustomizeOverlay(this) { Bounds = OverlayBounds };
        _adding = true;
        try
        {
            Controls.Add(_overlay);
        }
        finally
        {
            _adding = false;
        }

        _overlay.BringToFront();
        _overlay.Capture();
        _overlay.Focus();
        if (ShowCustomizationPanel && FindForm() is { } owner && !DesignMode)
        {
            _custForm = new LayoutCustomizationForm(this) { Owner = owner };
            var r = RectangleToScreen(ClientRectangle);
            var wa = Screen.FromControl(this).WorkingArea;
            int x = r.Right + 8 + _custForm.Width <= wa.Right ? r.Right + 8 : Math.Max(wa.Left, r.Left - 8 - _custForm.Width);
            _custForm.StartPosition = FormStartPosition.Manual;
            _custForm.Location = new Point(x, Math.Clamp(r.Top, wa.Top, Math.Max(wa.Top, wa.Bottom - _custForm.Height)));
            _custForm.FormClosed += (_, _) =>
            {
                if (_custForm != null)
                {
                    _custForm = null;
                    EndCustomization();
                }
            };
            _custForm.Show(owner);
        }

        CustomizationModeChanged?.Invoke(this, EventArgs.Empty);
    }

    public void EndCustomization()
    {
        CancelRename();
        var form = _custForm;
        _custForm = null;
        form?.Close();
        if (_overlay == null)
        {
            return;
        }

        var o = _overlay;
        _overlay = null;
        Controls.Remove(o);
        o.Dispose();
        Relayout();
        CustomizationModeChanged?.Invoke(this, EventArgs.Empty);
        if (DesignMode)
        {
            NotifyDesigner();
        }
    }

    /// <summary>
    /// Tells Visual Studio the layout changed so it re-saves LayoutXml.
    /// </summary>
    internal void NotifyDesigner()
    {
        if (Site?.GetService(typeof(System.ComponentModel.Design.IComponentChangeService)) is System.ComponentModel.Design.IComponentChangeService svc)
        {
            var pd = TypeDescriptor.GetProperties(this)[nameof(LayoutXml)];
            svc.OnComponentChanging(this, pd);
            svc.OnComponentChanged(this, pd, null, null);
        }
    }

    /// <summary>
    /// The overlay covers the form but not its scroll bars (they keep working while customizing).
    /// </summary>
    private Rectangle OverlayBounds => new(0, 0, Width - (_vbar.Visible ? BarW : 0), Height - (_hbar.Visible ? BarW : 0));

    internal void WheelScroll(int delta)
    {
        if (!_vbar.Visible)
        {
            return;
        }

        _scrollY = Math.Clamp(_scrollY - Math.Sign(delta) * S(60), 0, Math.Max(0, _vbar.Maximum - _vbar.LargeChange));
        Relayout();
    }

    partial void OnArrangedPartial()
    {
        if (_overlay != null)
        {
            _overlay.Bounds = OverlayBounds;
            BeginInvoke(() => _overlay?.Capture());
        }

        _custForm?.RefreshLists();
    }

    /// <summary>
    /// Remembers the layout before a customization step (Undo goes back to it).
    /// </summary>
    internal void PushUndo()
    {
        _custUndo.Add(SaveLayout());
        _custRedo.Clear();
        if (_custUndo.Count > 100)
        {
            _custUndo.RemoveAt(0);
        }

        _custForm?.RefreshLists();
    }

    public bool UndoCustomization() => StepUndo(_custUndo, _custRedo);
    public bool RedoCustomization() => StepUndo(_custRedo, _custUndo);

    private bool StepUndo(List<string> from, List<string> to)
    {
        if (from.Count == 0)
        {
            return false;
        }

        to.Add(SaveLayout());
        var xml = from[^1];
        from.RemoveAt(from.Count - 1);
        RestoreLayout(xml);
        if (_overlay != null)
        {
            _overlay.Selected = null;
        }

        _custForm?.RefreshLists();
        return true;
    }

    #region Drop targets

    /// <summary>
    /// Where a dragged element would land at a point: next to the leaf under it (the nearest edge picks the side),
    /// into an empty group or tab page, or at the end of the layout below everything.
    /// </summary>
    internal (LayoutElement Target, LayoutDropSide Side)? DropTargetAt(Point p, LayoutElement? dragged)
    {
        bool Allowed(LayoutElement e) => dragged == null || e != dragged && !e.IsDescendantOf(dragged);
        var all = Root.Descendants().Where(e => !e.Bounds.IsEmpty && Allowed(e)).ToList();
        var leaf = all
            .Where(e => e is not LayoutGroup && e.Bounds.Contains(p))
            .OrderBy(e => e.Bounds.Width * e.Bounds.Height)
            .FirstOrDefault();
        if (leaf != null)
        {
            return (leaf, Side(leaf.Bounds, p));
        }

        var group = all
            .OfType<LayoutGroup>()
            .Where(g => g.Bounds.Contains(p))
            .OrderBy(g => g.Bounds.Width * g.Bounds.Height)
            .FirstOrDefault();
        if (group != null)
        {
            if (group is LayoutTabbedGroup tg && p.Y > group.Bounds.Top + TabH)
            {
                return (tg.SelectedPage is { } page ? page : tg, LayoutDropSide.Inside);
            }

            if (group.Children.Count == 0 || group.Children.All(c => c.Bounds.IsEmpty))
            {
                return (group, LayoutDropSide.Inside);
            }

            // between the children of a group: next to the closest child
            var near = group.Children.Where(c => !c.Bounds.IsEmpty && Allowed(c)).OrderBy(c => Distance(c.Bounds, p)).FirstOrDefault();
            if (near != null)
            {
                return (near, Side(near.Bounds, p));
            }

            return (group, LayoutDropSide.Inside);
        }

        var last = Root.Children.LastOrDefault(c => Allowed(c) && !c.Bounds.IsEmpty);
        return last == null ? (Root, LayoutDropSide.Inside) : (last, LayoutDropSide.Bottom);
    }

    private static LayoutDropSide Side(Rectangle r, Point p)
    {
        float x = (p.X - r.Left) / (float)Math.Max(1, r.Width);
        float y = (p.Y - r.Top) / (float)Math.Max(1, r.Height);
        // edges weighted by shape so wide items still offer left / right near their ends
        float left = x * r.Width / 3f;
        float right = (1 - x) * r.Width / 3f;
        float top = y * r.Height;
        float bottom = (1 - y) * r.Height;
        float min = Math.Min(Math.Min(left, right), Math.Min(top, bottom));
        return min == top
            ? LayoutDropSide.Top
            : min == bottom ? LayoutDropSide.Bottom : min == left ? LayoutDropSide.Left : LayoutDropSide.Right;
    }

    private static int Distance(Rectangle r, Point p)
    {
        int dx = Math.Max(0, Math.Max(r.Left - p.X, p.X - r.Right));
        int dy = Math.Max(0, Math.Max(r.Top - p.Y, p.Y - r.Bottom));
        return dx * dx + dy * dy;
    }

    /// <summary>
    /// Drops an element (from the layout, the hidden list or the palette) at a target.
    /// </summary>
    internal bool Drop(LayoutElement e, LayoutElement target, LayoutDropSide side)
    {
        PushUndo();
        if (MoveElement(e, target, side))
        {
            return true;
        }

        _custUndo.RemoveAt(_custUndo.Count - 1);
        return false;
    }

    /// <summary>
    /// The element under a point in customization (leaf first, then group captions / frames).
    /// </summary>
    internal LayoutElement? ElementAt(Point p)
    {
        var all = Root.Descendants().Where(e => !e.Bounds.IsEmpty).ToList();
        return all.Where(e => e is not LayoutGroup && e.Bounds.Contains(p)).OrderBy(e => e.Bounds.Width * e.Bounds.Height).FirstOrDefault()
            ?? all
                .OfType<LayoutGroup>()
                .Where(g => g.Bounds.Contains(p)
                    && (g.ShowBorder || g.ShowCaption || g is LayoutTabbedGroup || g.Parent is LayoutTabbedGroup))
                .OrderBy(g => g.Bounds.Width * g.Bounds.Height)
                .FirstOrDefault()
            ?? all.OfType<LayoutGroup>().Where(g => g.Bounds.Contains(p)).OrderBy(g => g.Bounds.Width * g.Bounds.Height).FirstOrDefault();
    }

    #endregion

    #region Rename

    internal void BeginRename(LayoutElement e)
    {
        CancelRename();
        var r = e is LayoutItem i && _labelRects.TryGetValue(i, out var lr)
            ? lr
            : e is LayoutGroup g
                ? new Rectangle(g.Bounds.Left + S(10), g.Bounds.Top + S(2), Math.Min(g.Bounds.Width - S(20), S(260)), CaptionH - S(4))
                : e.Bounds;
        var tb = _inline = new TextBox
        {
            Text = e.Text,
            Font = Font,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Theme.InputBack,
            ForeColor = Theme.Text
        };
        tb.KeyDown += (_, k) =>
        {
            if (k.KeyCode == Keys.Enter)
            {
                k.SuppressKeyPress = true;
                CommitRename(e);
            }
            else if (k.KeyCode == Keys.Escape)
            {
                k.SuppressKeyPress = true;
                CancelRename();
            }
        };
        tb.LostFocus += (_, _) => BeginInvoke(() =>
        {
            if (_inline == tb)
            {
                CommitRename(e);
            }
        });
        _adding = true;
        try
        {
            Controls.Add(tb);
        }
        finally
        {
            _adding = false;
        }

        tb.SetBounds(r.Left, r.Top + (r.Height - tb.PreferredHeight) / 2, Math.Max(S(120), r.Width + S(30)), tb.PreferredHeight);
        tb.BringToFront();
        tb.Focus();
        tb.SelectAll();
    }

    private void CommitRename(LayoutElement e)
    {
        if (_inline == null)
        {
            return;
        }

        var text = _inline.Text.Trim();
        CancelRename();
        if (text == e.Text)
        {
            return;
        }

        PushUndo();
        e.Text = text;
        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    private void CancelRename()
    {
        var tb = _inline;
        _inline = null;
        if (tb == null)
        {
            return;
        }

        _adding = true;
        try
        {
            Controls.Remove(tb);
        }
        finally
        {
            _adding = false;
        }

        tb.Dispose();
        _overlay?.Focus();
    }

    #endregion

    #region Customization menu

    internal void ShowCustomizeMenu(LayoutElement? e, Point p, Control on)
    {
        var menu = new XContextMenuStrip();
        void Do(string text, Action a, bool enabled = true, bool check = false) =>
            menu.Items.Add(new ToolStripMenuItem(text, null, (_, _) =>
            {
                PushUndo();
                a();
                LayoutChanged?.Invoke(this, EventArgs.Empty);
            })
            {
                Enabled = enabled,
                Checked = check
            });
        if (e != null && e != Root)
        {
            menu.Items.Add(new ToolStripMenuItem("Rename", null, (_, _) => BeginRename(e))
            {
                ShortcutKeyDisplayString = "F2",
                Enabled = e is LayoutItem or LayoutGroup or LayoutLabel
            });
            Do("Hide", () => HideElement(e));
            if (e is LayoutItem item)
            {
                var label = new ToolStripMenuItem("Label");
                foreach (var lp in Enum.GetValues<LayoutLabelPosition>())
                {
                    label.DropDownItems.Add(new ToolStripMenuItem(lp.ToString(), null, (_, _) =>
                    {
                        PushUndo();
                        item.LabelPosition = lp;
                    })
                    {
                        Checked = item.LabelPosition == lp
                    });
                }

                menu.Items.Add(label);
                var size = new ToolStripMenuItem("Height");
                foreach (var sm in Enum.GetValues<LayoutSizeMode>())
                {
                    size.DropDownItems.Add(new ToolStripMenuItem(sm switch
                    {
                        LayoutSizeMode.Auto => "Automatic",
                        LayoutSizeMode.Fixed => "Fixed",
                        _ => "Fill"
                    }, null, (_, _) =>
                    {
                        PushUndo();
                        item.SizeMode = sm;
                    })
                    {
                        Checked = item.SizeMode == sm
                    });
                }

                menu.Items.Add(size);
                Do("Required", () => item.Required = !item.Required, check: item.Required);
            }

            if (e is LayoutGroup g and not LayoutTabbedGroup)
            {
                Do("Show caption", () => g.ShowCaption = !g.ShowCaption, check: g.ShowCaption);
                Do("Show frame", () => g.ShowBorder = !g.ShowBorder, check: g.ShowBorder);
                Do("Collapsible", () => g.Collapsible = !g.Collapsible, check: g.Collapsible);
                Do(
                    g.Direction == LayoutDirection.Vertical ? "Arrange in a row" : "Arrange in a column",
                    () => g.Direction = g.Direction == LayoutDirection.Vertical ? LayoutDirection.Horizontal : LayoutDirection.Vertical);
                Do("Ungroup", () => Ungroup(g), g.Parent != null && g.Parent is not LayoutTabbedGroup);
            }

            if (e is LayoutTabbedGroup tg)
            {
                Do("Add page", () => tg.AddPage("Page " + (tg.Children.Count + 1)));
            }

            menu.Items.Add(new ToolStripSeparator());
            Do("Put in a group", () => WrapInGroup(e, framed: true), e.Parent != null);
            Do("Reset size", () =>
            {
                e.FixedWidth = 0;
                e.FixedHeight = 0;
                e.Weight = 1;
            }, e.FixedWidth > 0 || e.FixedHeight > 0 || e.Weight != 1);
        }

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Undo", null, (_, _) => UndoCustomization())
        {
            Enabled = CanUndoCustomization,
            ShortcutKeyDisplayString = "Ctrl+Z"
        });
        menu.Items.Add(new ToolStripMenuItem("Redo", null, (_, _) => RedoCustomization())
        {
            Enabled = CanRedoCustomization,
            ShortcutKeyDisplayString = "Ctrl+Y"
        });
        menu.Items.Add(new ToolStripMenuItem("Reset layout", null, (_, _) =>
        {
            PushUndo();
            ResetLayout();
        })
        {
            Enabled = _defaultXml != null
        });
        menu.Items.Add(new ToolStripMenuItem("Done", null, (_, _) => EndCustomization()) { ShortcutKeyDisplayString = "Esc" });
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(on, p);
    }

    /// <summary>
    /// Moves a group's elements into its parent (where the group was) and removes the group.
    /// </summary>
    public void Ungroup(LayoutGroup g)
    {
        if (g.Parent is not { } parent || parent is LayoutTabbedGroup)
        {
            return;
        }

        int i = parent._children.IndexOf(g);
        parent._children.RemoveAt(i);
        var kids = g._children.ToList();
        g._children.Clear();
        foreach (var k in kids)
        {
            k.Parent = parent;
            parent._children.Insert(i++, k);
        }

        g.Parent = null;
        Relayout();
    }

    /// <summary>
    /// Puts an element inside a new (framed, captioned) group in its place.
    /// </summary>
    public LayoutGroup WrapInGroup(LayoutElement e, bool framed)
    {
        var parent = e.Parent ?? Root;
        int i = parent._children.IndexOf(e);
        var g = new LayoutGroup(LayoutDirection.Vertical, framed ? "Group" : "")
        {
            Owner = this,
            Name = "Group" + Guid.NewGuid().ToString("N")[..6]
        };
        g.ShowBorder = g.ShowCaption = framed;
        parent._children[i] = g;
        g.Parent = parent;
        e.Parent = g;
        g._children.Add(e);
        Relayout();
        return g;
    }

    /// <summary>
    /// Right-click outside customization offers "Customize layout…".
    /// </summary>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right && _allowCustomization && _overlay == null && !DesignMode)
        {
            var menu = new XContextMenuStrip();
            menu.Items.Add(new ToolStripMenuItem("Customize layout…", null, (_, _) => BeginCustomization()));
            menu.Items.Add(new ToolStripMenuItem("Reset layout", null, (_, _) => ResetLayout()) { Enabled = _defaultXml != null });
            menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
            menu.Show(this, e.Location);
        }

        if (_splitDrag != null)
        {
            _splitDrag = null;
            _splitTarget = null;
            Invalidate();
            LayoutChanged?.Invoke(this, EventArgs.Empty);
        }

        base.OnMouseUp(e);
    }

    #endregion
}
