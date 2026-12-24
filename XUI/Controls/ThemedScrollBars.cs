using System.Runtime.CompilerServices;

namespace XUI.Controls;

/// <summary>
/// Replaces the native (gray, unthemable) scroll bars of standard WinForms controls with themed
/// <see cref="XScrollBar"/>s: multiline TextBox / RichTextBox, auto-scrolling panels (Panel, FlowLayoutPanel,
/// TableLayoutPanel, UserControl, TabPage…), ListBox, TreeView, ListView, print previews — any window with
/// WS_VSCROLL / WS_HSCROLL. A themed bar is laid exactly over the native one (read with GetScrollBarInfo), mirrors
/// its range (GetScrollInfo) and scrolls the control back. <see cref="Forms.XForm"/> applies this to everything
/// it contains automatically; call <see cref="Apply"/> for other forms or dialogs.
/// </summary>
public static partial class ThemedScrollBars
{
    private static readonly ConditionalWeakTable<Control, Skin> s_skins = [];
    private static readonly ConditionalWeakTable<Control, object> s_watched = [];

    /// <summary>
    /// Themes the scroll bars of <paramref name="root"/> and every control inside it, now and when added later.
    /// </summary>
    public static void Apply(Control root)
    {
        if (root.IsDisposed)
        {
            return;
        }

        if (IsCandidate(root))
        {
            Attach(root);
        }

        foreach (Control c in root.Controls)
        {
            Apply(c);
        }

        if (!s_watched.TryGetValue(root, out _))
        {
            s_watched.Add(root, new object());
            root.ControlAdded += (_, e) =>
            {
                if (e.Control != null && !IsOverlay(e.Control))
                {
                    Apply(e.Control);
                }
            };
        }
    }

    /// <summary>
    /// Themes one control's own scroll bars (no-op when already themed).
    /// </summary>
    public static void Attach(Control control)
    {
        if (control.IsDisposed || s_skins.TryGetValue(control, out _))
        {
            return;
        }

        var skin = new Skin(control);
        s_skins.Add(control, skin);
        Track(skin);
    }

    /// <summary>
    /// Whether a control's scroll bars are themed.
    /// </summary>
    public static bool IsAttached(Control control) => s_skins.TryGetValue(control, out _);

    /// <summary>
    /// The themed bar over a control's native vertical / horizontal scroll bar (null while that bar is hidden).
    /// </summary>
    public static XScrollBar? GetOverlay(Control control, Orientation orientation) =>
        s_skins.TryGetValue(control, out var s)
            ? (orientation == Orientation.Vertical ? s.V : s.H) is { Visible: true } b ? b : null
            : null;

    /// <summary>
    /// Re-reads a control's native scroll state (call after scrolling it in code, if a bar looks stale).
    /// </summary>
    public static void Refresh(Control control)
    {
        if (s_skins.TryGetValue(control, out var s))
        {
            s.Sync();
        }
    }

    private static bool IsOverlay(Control c) => c.Tag is Skin;

    // Scrolling from code (ScrollToCaret, AutoScrollPosition…) sends the control no message of its own, and a covered
    // window may not repaint: every skin re-reads its bars once the message queue goes idle (no timers).
    private static readonly List<WeakReference<Skin>> s_live = [];

    private static bool s_idleHooked;

    private static void Track(Skin s)
    {
        s_live.Add(new WeakReference<Skin>(s));
        if (s_idleHooked)
        {
            return;
        }

        s_idleHooked = true;
        Application.Idle += (_, _) =>
        {
            for (int i = s_live.Count - 1; i >= 0; i--)
            {
                if (!s_live[i].TryGetTarget(out var skin) || skin.IsDead)
                {
                    s_live.RemoveAt(i);
                    continue;
                }

                skin.IdleSync();
            }
        };
    }

    private static bool IsCandidate(Control c) => c switch
    {
        Form => false,                                   // top-level windows have nowhere to host an overlay
        XControl => false,                            // ours already draw themed bars
        ToolStrip => false,
        TextBoxBase tb => tb.Multiline || tb is RichTextBox,
        ScrollableControl => true,                       // bars appear lazily when AutoScroll needs them
        ListBox or TreeView or ListView or PrintPreviewControl or MdiClient => true,
        _ => false,
    };
}
