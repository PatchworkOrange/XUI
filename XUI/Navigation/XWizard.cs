using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Navigation;

/// <summary>
/// Wizard: drop <see cref="XWizardPage"/>s on it. A stepper (top or left) shows progress, each page gets a title and
/// description, pages slide in, and the footer has Back / Next / Finish / Cancel (+ Skip on skippable pages).
/// SelectedPageChanging can cancel a move (validation); Finished / Cancelled report the outcome.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(Finished)), DefaultProperty(nameof(Style))]
[Designer("XUI.Design.XWizardDesigner, XUI")]
[Description("Wizard with a stepper, page headers, sliding pages and Back / Next / Finish / Cancel.")]
public class XWizard : XControl
{
    private readonly XStepper _stepper = new() { StepClickMode = StepClickMode.VisitedOnly };
    private readonly XButton _back = new() { Text = "Back" };

    private readonly XButton _next = new()
    {
        Text = "Next",
        Style = ButtonStyle.Primary
    };

    private readonly XButton _cancel = new() { Text = "Cancel" };

    private readonly XButton _skip = new()
    {
        Text = "Skip",
        Style = ButtonStyle.Subtle
    };

    private XWizardPage? _selected;
    private WizardStyle _style = WizardStyle.StepperTop;
    private bool _showHeader = true;
    private bool _showCancel = true;
    private bool _closeForm;
    private string _backText = "Back";
    private string _nextText = "Next";
    private string _finishText = "Finish";
    private string _cancelText = "Cancel";
    private string _skipText = "Skip";
    private int _pendingIndex = -1;
    private readonly AnimatedValue _slide;
    private bool _syncingStepper;

    public XWizard()
    {
        SetStyle(ControlStyles.ContainerControl, true);
        _slide = CreateAnimation(0);
        AnimationDuration = 0;
        _back.Click += (_, _) => GoBack();
        _next.Click += (_, _) => GoNext();
        _cancel.Click += (_, _) => Cancel();
        _skip.Click += (_, _) => GoNext(skip: true);
        _stepper.StepClick += (_, e) =>
        {
            e.Cancel = true; // the wizard moves (it may refuse)
            if (!_syncingStepper && e.Index < Pages.Count)
            {
                MoveTo(Pages[e.Index], e.Index > SelectedIndex ? WizardDirection.Jump : WizardDirection.Back);
            }
        };
        Controls.AddRange([_stepper, _back, _next, _cancel, _skip]);
    }

    protected override Size DefaultSize => new(720, 480);

    public event EventHandler<WizardPageChangingEventArgs>? SelectedPageChanging;
    public event EventHandler? SelectedPageChanged;

    /// <summary>
    /// Finish was clicked on the last page; set Cancel to stay.
    /// </summary>
    public event CancelEventHandler? Finished;

    public event EventHandler? Cancelled;

    #region Properties

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<XWizardPage> Pages => Controls.OfType<XWizardPage>().Reverse().ToList();

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XWizardPage? SelectedPage
    {
        get => _selected;
        set
        {
            if (value?.Parent == this)
            {
                SelectPage(value);
            }
        }
    }

    [Category("Behavior"), DefaultValue(-1)]
    public int SelectedIndex
    {
        get => _selected == null ? -1 : Pages.ToList().IndexOf(_selected);
        set
        {
            var p = Pages;
            if (value >= 0 && value < p.Count)
            {
                SelectPage(p[value]);
            }
            else
            {
                _pendingIndex = value;
            }
        }
    }

    [Category("Appearance"), DefaultValue(WizardStyle.StepperTop)]
    public WizardStyle Style
    {
        get => _style;
        set
        {
            _style = value;
            _stepper.Orientation = value == WizardStyle.StepperLeft ? Orientation.Vertical : Orientation.Horizontal;
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Page title and description above the content.")]
    public bool ShowPageHeader
    {
        get => _showHeader;
        set
        {
            _showHeader = value;
            Relayout();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool ShowCancelButton
    {
        get => _showCancel;
        set
        {
            _showCancel = value;
            Relayout();
        }
    }

    [Category("Behavior"), DefaultValue(StepClickMode.VisitedOnly), Description("Which stepper steps can be clicked to jump.")]
    public StepClickMode StepClickMode
    {
        get => _stepper.StepClickMode;
        set => _stepper.StepClickMode = value;
    }

    [Category("Behavior"), DefaultValue(false), Description("Finish / Cancel close the parent form with DialogResult OK / Cancel.")]
    public bool CloseFormOnFinish
    {
        get => _closeForm;
        set => _closeForm = value;
    }

    [Category("Text"), DefaultValue("Back"), Localizable(true)]
    public string BackText
    {
        get => _backText;
        set
        {
            _backText = value ?? "";
            SyncButtons();
        }
    }

    [Category("Text"), DefaultValue("Next"), Localizable(true)]
    public string NextText
    {
        get => _nextText;
        set
        {
            _nextText = value ?? "";
            SyncButtons();
        }
    }

    [Category("Text"), DefaultValue("Finish"), Localizable(true)]
    public string FinishText
    {
        get => _finishText;
        set
        {
            _finishText = value ?? "";
            SyncButtons();
        }
    }

    [Category("Text"), DefaultValue("Cancel"), Localizable(true)]
    public string CancelText
    {
        get => _cancelText;
        set
        {
            _cancelText = value ?? "";
            SyncButtons();
        }
    }

    [Category("Text"), DefaultValue("Skip"), Localizable(true)]
    public string SkipText
    {
        get => _skipText;
        set
        {
            _skipText = value ?? "";
            SyncButtons();
        }
    }

    /// <summary>
    /// The embedded stepper (colors, indicator size...).
    /// </summary>
    [Browsable(false)]
    public XStepper Stepper => _stepper;

    [Browsable(false)]
    public bool IsLastPage => _selected != null && SelectedIndex == Pages.Count - 1;

    #endregion

    #region Layout

    private int FooterH => S(64);

    private int StepperH => _style == WizardStyle.StepperTop ? _stepper.PreferredLength + S(16) : 0;
    private int SideW => _style == WizardStyle.StepperLeft ? S(230) : 0;
    private int HeaderH => _showHeader && _selected != null ? S(_selected.Description.Length > 0 ? 76 : 54) : 0;

    public override Rectangle DisplayRectangle
    {
        get
        {
            int top = StepperH + HeaderH;
            return new Rectangle(SideW, top, Math.Max(0, Width - SideW), Math.Max(0, Height - top - FooterH));
        }
    }

    private void Relayout()
    {
        if (_style == WizardStyle.StepperTop)
        {
            _stepper.SetBounds(S(16), S(12), Math.Max(0, Width - S(32)), _stepper.PreferredLength);
        }
        else if (_style == WizardStyle.StepperLeft)
        {
            int avail = Math.Max(0, Height - FooterH - S(40));
            int n = Math.Max(1, Pages.Count);
            int spacing = (int)Math.Clamp((avail - S(_stepper.IndicatorSize)) / (float)Math.Max(1, n - 1) * 96f / DeviceDpi, 36, 76);
            _stepper.VerticalSpacing = spacing;
            _stepper.ShowDescriptions = spacing >= 60;
            _stepper.SetBounds(S(16), S(24), SideW - S(24), Math.Max(0, Height - FooterH - S(24)));
        }

        _stepper.Visible = _style != WizardStyle.Classic;
        int bw = S(96);
        int bh = S(34);
        int y = Height - FooterH + (FooterH - bh) / 2;
        int x = Width - S(16);
        if (_showCancel)
        {
            x -= bw;
            _cancel.SetBounds(x, y, bw, bh);
            x -= S(16);
        }

        _cancel.Visible = _showCancel;
        x -= bw;
        _next.SetBounds(x, y, bw, bh);
        x -= S(8);
        x -= bw;
        _back.SetBounds(x, y, bw, bh);
        _skip.SetBounds(SideW + S(16), y, bw, bh);
        PositionPage();
        SyncButtons();
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Relayout();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Relayout();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Relayout();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        Relayout();
    }

    private void PositionPage()
    {
        if (_selected == null)
        {
            return;
        }

        var r = DisplayRectangle;
        int off = (int)Math.Round(_slide.Value);
        _selected.Bounds = r with
        {
            X = r.X + off
        };
    }

    private void SyncButtons()
    {
        var pages = Pages;
        int i = SelectedIndex;
        _back.Text = _backText;
        _cancel.Text = _cancelText;
        _skip.Text = _skipText;
        _next.Text = i >= 0 && i == pages.Count - 1 ? _finishText : _nextText;
        _back.Enabled = i > 0 && (_selected?.AllowBack ?? true);
        _next.Enabled = _selected?.AllowNext ?? false;
        _skip.Visible = _selected?.Skippable == true && i < pages.Count - 1;
        _syncingStepper = true;
        try
        {
            if (_stepper.Steps.Count != pages.Count
                || pages
                    .Where((p, k) => _stepper.Steps[k].Title != p.Text
                        || _stepper.Steps[k].Description != p.Description
                        || _stepper.Steps[k].Glyph != p.Glyph
                        || _stepper.Steps[k].State != p.StepState)
                    .Any())
            {
                int visited = _stepper.MaxVisitedStep;
                _stepper.ClearSteps();
                foreach (var p in pages)
                {
                    var s = _stepper.AddStep(p.Text, p.Description);
                    s.Glyph = p.Glyph;
                    s.State = p.StepState;
                }

                _stepper.MaxVisitedStep = Math.Max(visited, i);
            }

            if (i >= 0)
            {
                _stepper.CurrentStep = i;
            }
        }
        finally
        {
            _syncingStepper = false;
        }
    }

    internal void OnPageChanged(XWizardPage page)
    {
        Relayout();
    }

    #endregion

    #region Navigation

    public XWizardPage AddPage(string title, string description = "")
    {
        var p = new XWizardPage(title, description);
        Controls.Add(p);
        Controls.SetChildIndex(p, 0);
        return p;
    }

    public void SelectPage(XWizardPage page) => MoveTo(page, WizardDirection.Jump, raise: false);

    public bool GoNext(bool skip = false)
    {
        var pages = Pages;
        int i = SelectedIndex;
        if (i < 0)
        {
            return false;
        }

        if (!skip && !(_selected?.AllowNext ?? false))
        {
            return false;
        }

        if (i == pages.Count - 1)
        {
            return Finish();
        }

        return MoveTo(pages[i + 1], WizardDirection.Forward);
    }

    public bool GoBack()
    {
        int i = SelectedIndex;
        if (i <= 0 || !(_selected?.AllowBack ?? true))
        {
            return false;
        }

        return MoveTo(Pages[i - 1], WizardDirection.Back);
    }

    public bool Finish()
    {
        var e = new CancelEventArgs();
        Finished?.Invoke(this, e);
        if (e.Cancel)
        {
            return false;
        }

        if (_closeForm && FindForm() is { } f)
        {
            f.DialogResult = DialogResult.OK;
            f.Close();
        }

        return true;
    }

    public void Cancel()
    {
        Cancelled?.Invoke(this, EventArgs.Empty);
        if (_closeForm && FindForm() is { } f)
        {
            f.DialogResult = DialogResult.Cancel;
            f.Close();
        }
    }

    private bool MoveTo(XWizardPage page, WizardDirection dir, bool raise = true)
    {
        if (page.Parent != this || page == _selected)
        {
            return false;
        }

        if (raise)
        {
            var e = new WizardPageChangingEventArgs(_selected, page, dir);
            SelectedPageChanging?.Invoke(this, e);
            if (e.Cancel)
            {
                return false;
            }
        }

        var pages = Pages.ToList();
        bool forward = _selected == null || pages.IndexOf(page) > pages.IndexOf(_selected);
        _selected = page;
        SuspendLayout();
        foreach (var p in pages)
        {
            p.Visible = p == page;
        }

        // showing a child brings it to the front of the z-order; page order lives in the z-order, so put it back
        for (int k = 0; k < pages.Count; k++)
        {
            Controls.SetChildIndex(pages[k], 0);
        }

        ResumeLayout(false);
        bool animate = IsHandleCreated && !DesignMode && raise;
        _slide.Snap(animate ? S(forward ? 48f : -48f) : 0);
        _slide.AnimateTo(0, animate ? 220 : 0);
        Relayout();
        page.SelectNextControl(null, true, true, true, false);
        SelectedPageChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is not XWizardPage page)
        {
            return;
        }

        var pages = Pages;
        if (_pendingIndex >= 0 && _pendingIndex < pages.Count)
        {
            MoveTo(pages[_pendingIndex], WizardDirection.Jump, false);
            _pendingIndex = -1;
        }
        else if (_selected == null)
        {
            MoveTo(page, WizardDirection.Jump, false);
        }
        else
        {
            page.Visible = false;
        }

        Relayout();
    }

    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        if (e.Control is not XWizardPage page)
        {
            return;
        }

        if (_selected == page)
        {
            _selected = null;
            if (Pages.FirstOrDefault() is { } first)
            {
                MoveTo(first, WizardDirection.Jump, false);
            }
        }

        Relayout();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Alt | Keys.Right:
                GoNext();
                return true;
            case Keys.Alt | Keys.Left:
                GoBack();
                return true;
            case Keys.Escape when _showCancel:
                Cancel();
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    #endregion

    #region Paint

    protected override void PaintControl(PaintEventArgs e)
    {
        if (_slide.IsAnimating)
        {
            PositionPage();
        }

        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(t.Window))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        var side = t.IsDark ? ColorUtil.Darken(t.Window, 0.15f) : ColorUtil.Darken(t.Window, 0.03f);
        using var sep = new Pen(ColorUtil.WithAlpha(t.Text, 28));
        if (_style == WizardStyle.StepperLeft)
        {
            using (var b = new SolidBrush(side))
            {
                g.FillRectangle(b, 0, 0, SideW, Height - FooterH);
            }

            _stepper.BackColor = side;
        }
        else
        {
            _stepper.BackColor = t.Window;
        }

        if (_style == WizardStyle.StepperTop)
        {
            g.DrawLine(sep, 0, StepperH - 1, Width, StepperH - 1);
        }

        if (_showHeader && _selected != null)
        {
            int left = SideW + _selected.Padding.Left;
            int top = StepperH + S(14);
            if (_style == WizardStyle.Classic)
            {
                using var hb = new SolidBrush(side);
                g.FillRectangle(hb, 0, 0, Width, HeaderH);
                g.DrawLine(sep, 0, HeaderH - 1, Width, HeaderH - 1);
            }

            using var hf = new Font(Font.FontFamily, Font.Size * 1.55f, FontStyle.Bold);
            TextRenderer.DrawText(
                g,
                _selected.Text,
                hf,
                new Rectangle(left, top, Width - left - S(16), hf.Height + S(4)),
                t.Text,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (_selected.Description.Length > 0)
            {
                TextRenderer.DrawText(
                    g,
                    _selected.Description,
                    Font,
                    new Rectangle(left, top + hf.Height + S(4), Width - left - S(16), Font.Height + S(4)),
                    t.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        // footer
        using (var b = new SolidBrush(side))
        {
            g.FillRectangle(b, 0, Height - FooterH, Width, FooterH);
        }

        g.DrawLine(sep, 0, Height - FooterH, Width, Height - FooterH);
        if (Pages.Count == 0 && DesignMode)
        {
            TextRenderer.DrawText(
                g,
                "Use the smart tag to add wizard pages",
                Font,
                DisplayRectangle,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        Invalidate(true);
    }

    #endregion

    /// <summary>
    /// Designer support: true when the screen point is on the stepper or a footer button.
    /// </summary>
    internal bool IsDesignInteractive(Point screen)
    {
        var p = PointToClient(screen);
        if (_stepper.Visible && _stepper.Bounds.Contains(p))
        {
            return _stepper.HitStep(_stepper.PointToClient(screen)) >= 0;
        }

        return (_back.Visible && _back.Bounds.Contains(p)) || (_next.Visible && _next.Bounds.Contains(p));
    }

    /// <summary>
    /// Designer: a click on a step or Back/Next selects that page.
    /// </summary>
    internal XWizardPage? DesignPageAt(Point screen)
    {
        var p = PointToClient(screen);
        var pages = Pages;
        if (_stepper.Visible && _stepper.Bounds.Contains(p))
        {
            int i = _stepper.HitStep(_stepper.PointToClient(screen));
            return i >= 0 && i < pages.Count ? pages[i] : null;
        }

        int cur = SelectedIndex;
        if (_back.Bounds.Contains(p) && cur > 0)
        {
            return pages[cur - 1];
        }

        if (_next.Bounds.Contains(p) && cur >= 0 && cur < pages.Count - 1)
        {
            return pages[cur + 1];
        }

        return null;
    }
}
