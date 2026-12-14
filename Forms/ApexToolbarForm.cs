using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Reflection;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Forms;

/// <summary>
/// A form whose title bar doubles as a toolbar: add <see cref="XTitleBarItem"/>s (buttons, toggles,
/// drop-downs, separators) left or right of the caption. Taller title bar by default.
/// <para>
/// Set <see cref="TitleBarMenu"/> to a <see cref="MenuStrip"/> and its top-level items become a real menu bar inside
/// the title bar, between the icon and the toolbar items: click to open, slide the mouse across to switch menus,
/// Alt or F10 to enter the menu from the keyboard, Alt+letter mnemonics, Left/Right to move between menus, and the
/// items' ShortcutKeys work while the strip itself is never shown.
/// </para>
/// </summary>
[ToolboxItem(false)]
public partial class XToolbarForm : XForm
{
    protected override int DefaultTitleBarHeight => 40;

    /// <summary>
    /// Adds a title bar button in code.
    /// </summary>
    public XTitleBarItem AddToolbarButton(string text, Image? image = null, EventHandler? click = null,
        TitleBarItemAlignment alignment = TitleBarItemAlignment.Left, TitleBarItemStyle style = TitleBarItemStyle.Button, string? toolTip = null)
    {
        var item = new XTitleBarItem
        {
            Text = text,
            Image = image,
            Alignment = alignment,
            Style = style,
            ToolTipText = toolTip ?? ""
        };
        if (click != null)
        {
            item.Click += click;
        }

        item.Form = this;
        return item;
    }

    public XTitleBarItem AddToolbarSeparator(TitleBarItemAlignment alignment = TitleBarItemAlignment.Left)
        => new()
        {
            Style = TitleBarItemStyle.Separator,
            Alignment = alignment,
            Form = this
        };

    #region Title bar menu

    private const int WM_SYSCOMMAND = 0x0112;

    private const int SC_KEYMENU = 0xF100;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;

    private MenuStrip? _menu;
    private readonly List<(ToolStripMenuItem Item, Rectangle Bounds)> _heads = [];
    private Controls.XContextMenuStrip? _popup;
    private int _hotMenu = -1;
    private int _openMenu = -1;
    private int _closedIndex = -1;
    private long _closedTick;
    private bool _switching;
    private bool _showCues;
    private MenuKeyFilter? _keyFilter;
    private AltClickFilter? _altClickFilter;
    private bool _altUsedWithMouse;

    private static readonly MethodInfo? OnDropDownShowMethod =
        typeof(ToolStripDropDownItem).GetMethod("OnDropDownShow", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly MethodInfo? OnDropDownHideMethod =
        typeof(ToolStripDropDownItem).GetMethod("OnDropDownHide", BindingFlags.Instance | BindingFlags.NonPublic);

    /// <summary>
    /// A menu whose top-level items are drawn as a menu bar in the title bar. The strip itself is never shown (if it was
    /// added to a form it is taken off again); its items, drop-downs, click handlers and shortcut keys are used as they are.
    /// </summary>
    [Category("Behavior"), DefaultValue(null)]
    [Description("A MenuStrip whose top-level items are shown as a menu bar in the title bar (the strip itself stays hidden).")]
    public MenuStrip? TitleBarMenu
    {
        get => _menu;
        set
        {
            if (_menu == value)
            {
                return;
            }

            if (_menu != null)
            {
                CloseTitleBarMenu();
                _menu.ItemAdded -= Menu_ItemsChanged;
                _menu.ItemRemoved -= Menu_ItemsChanged;
            }

            _menu = value;
            if (_menu != null)
            {
                if (_menu.Parent != null && !DesignMode)
                {
                    _menu.Parent.Controls.Remove(_menu);
                }

                _menu.ItemAdded += Menu_ItemsChanged;
                _menu.ItemRemoved += Menu_ItemsChanged;
            }

            RefreshTitleBar();
        }
    }

    /// <summary>
    /// True while one of the title bar menus is open.
    /// </summary>
    [Browsable(false)]
    public bool IsTitleBarMenuOpen => _openMenu >= 0;

    /// <summary>
    /// Re-measures the menu bar (call after renaming, hiding or disabling a top-level item).
    /// </summary>
    public void RefreshTitleBarMenu() => RefreshTitleBar();

    private void Menu_ItemsChanged(object? sender, ToolStripItemEventArgs e) => RefreshTitleBar();

    private IEnumerable<ToolStripMenuItem> TopItems =>
        _menu == null ? [] : _menu.Items.OfType<ToolStripMenuItem>().Where(i => i.Available);

    private static TextFormatFlags HeadFlags => TextFormatFlags.SingleLine
        | TextFormatFlags.VerticalCenter
        | TextFormatFlags.HorizontalCenter
        | TextFormatFlags.NoPadding;

    protected override int LayoutTitleBarLeadingContent(Rectangle available)
    {
        _heads.Clear();
        int left = available.Left;
        if (_menu == null || available.Height == 0)
        {
            return left;
        }

        int ih = Math.Min(available.Height - S(6), S(30));
        int iy = available.Top + (available.Height - ih) / 2;
        var font = TitleBar.Font;
        using (var g = CreateGraphics())
        {
            foreach (var item in TopItems)
            {
                int w = TextRenderer.MeasureText(g, item.Text, font, Size.Empty, HeadFlags).Width + S(16);
                if (left + w > available.Right)
                {
                    break;
                }

                _heads.Add((item, new Rectangle(left, iy, w, ih)));
                left += w;
            }
        }

        if (_openMenu >= _heads.Count)
        {
            _openMenu = -1;
        }

        return _heads.Count > 0 ? left + S(6) : left;
    }

    protected override void PaintTitleBarContent(Graphics g)
    {
        base.PaintTitleBarContent(g);
        if (_heads.Count == 0)
        {
            return;
        }

        var fore = TitleForeColor;
        var oldSm = g.SmoothingMode;
        for (int i = 0; i < _heads.Count; i++)
        {
            var (item, r) = _heads[i];
            bool open = i == _openMenu;
            bool hot = i == _hotMenu && item.Enabled;
            if (open || hot)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var c = open
                    ? TitleBar.ButtonPressedColor.Or(Theme.CaptionButtonPressed)
                    : TitleBar.ItemHoverColor.Or(Theme.CaptionButtonHover);
                Painter.FillShape(g, c, r, S(4f), CornerShape);
                g.SmoothingMode = oldSm;
            }

            var color = item.Enabled ? fore : ColorUtil.WithAlpha(fore, 100);
            var flags = HeadFlags | (_showCues ? 0 : TextFormatFlags.HidePrefix);
            TextRenderer.DrawText(g, item.Text, TitleBar.Font, r, color, flags);
        }
    }

    protected override bool IsTitleBarInteractive(Point client) => HitMenu(client) >= 0 || base.IsTitleBarInteractive(client);

    private int HitMenu(Point p)
    {
        for (int i = 0; i < _heads.Count; i++)
        {
            if (_heads[i].Bounds.Contains(p))
            {
                return i;
            }
        }

        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hit = HitMenu(e.Location);
        if (hit != _hotMenu)
        {
            _hotMenu = hit;
            Invalidate(TitleBarBounds);
        }

        // slide across the bar while a menu is open: the menu under the mouse opens instead
        if (_openMenu >= 0 && hit >= 0 && hit != _openMenu)
        {
            OpenTitleBarMenu(hit, keyboard: false);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hotMenu >= 0)
        {
            _hotMenu = -1;
            Invalidate(TitleBarBounds);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        int hit = HitMenu(e.Location);
        if (hit < 0)
        {
            return;
        }

        // the click that closed this same menu (the drop-down closes itself on any outside click) must not reopen it
        if (hit == _closedIndex && Environment.TickCount64 - _closedTick < 300)
        {
            _closedIndex = -1;
            return;
        }

        if (hit == _openMenu)
        {
            CloseTitleBarMenu();
            return;
        }

        OpenTitleBarMenu(hit, keyboard: false);
    }

    /// <summary>
    /// Opens the top-level menu at <paramref name="index"/> (0 = first visible item).
    /// </summary>
    public void OpenTitleBarMenu(int index, bool keyboard = true)
    {
        if (index < 0 || index >= _heads.Count || !IsHandleCreated)
        {
            return;
        }

        var item = _heads[index].Item;
        if (!item.Enabled)
        {
            return;
        }

        if (_popup != null)
        {
            _switching = true;
            try
            {
                _popup.Close(ToolStripDropDownCloseReason.CloseCalled);
            }
            finally
            {
                _switching = false;
            }
        }

        // let the application update its items first (DropDownOpening)
        try
        {
            OnDropDownShowMethod?.Invoke(item, [EventArgs.Empty]);
        }
        catch (TargetInvocationException)
        {
        }

        _openMenu = index;
        _showCues = keyboard;
        _hotMenu = index;
        Invalidate(TitleBarBounds);
        Update();

        if (!item.HasDropDownItems)
        {
            // a top-level item with no drop-down behaves like a button
            EndMenuMode();
            item.PerformClick();
            return;
        }

        // The items are shown in a themed context menu (a stand-alone drop-down, so no hidden menu bar takes over the
        // keyboard) and handed back to their menu item when it closes.
        var popup = new Controls.XContextMenuStrip();
        var items = item.DropDownItems.Cast<ToolStripItem>().ToArray();
        popup.Items.AddRange(items);
        ThemeDropDown(popup);
        popup.Closed += (_, e) => Popup_Closed(popup, item, e.CloseReason);
        _popup = popup;
        if (_keyFilter == null)
        {
            _keyFilter = new MenuKeyFilter(this);
            Application.AddMessageFilter(_keyFilter);
        }

        var b = _heads[index].Bounds;
        popup.Show(this, new Point(b.Left, b.Bottom));
        if (keyboard)
        {
            var first = popup.Items.Cast<ToolStripItem>().FirstOrDefault(i => i.Available && i.Enabled && i is not ToolStripSeparator);
            first?.Select();
        }
    }

    /// <summary>
    /// Closes the open title bar menu, if any.
    /// </summary>
    public void CloseTitleBarMenu()
    {
        if (_popup != null)
        {
            _popup.Close(ToolStripDropDownCloseReason.CloseCalled);
        }
        else
        {
            EndMenuMode();
        }
    }

    private void Popup_Closed(ToolStripDropDown popup, ToolStripMenuItem item, ToolStripDropDownCloseReason reason)
    {
        if (_popup == popup)
        {
            _popup = null;
        }

        // give the items back once the drop-down has finished closing (an item's Click runs right after this)
        BeginInvoke(() =>
        {
            var items = popup.Items.Cast<ToolStripItem>().ToArray();
            item.DropDownItems.AddRange(items);
            try
            {
                OnDropDownHideMethod?.Invoke(item, [EventArgs.Empty]);
            }
            catch (TargetInvocationException)
            {
            }

            popup.Dispose();
        });
        if (_switching)
        {
            return;
        }

        if (reason == ToolStripDropDownCloseReason.AppClicked && IsHandleCreated)
        {
            int under = HitMenu(PointToClient(Cursor.Position));
            if (under >= 0 && under == _openMenu)
            {
                _closedIndex = under;
                _closedTick = Environment.TickCount64;
            }
        }

        EndMenuMode();
    }

    private void EndMenuMode()
    {
        if (_keyFilter != null && _popup == null)
        {
            Application.RemoveMessageFilter(_keyFilter);
            _keyFilter = null;
        }

        bool changed = _openMenu >= 0 || _showCues;
        _openMenu = -1;
        _showCues = false;
        if (IsHandleCreated && !IsDisposed)
        {
            _hotMenu = HitMenu(PointToClient(Cursor.Position));
            if (changed)
            {
                Invalidate(TitleBarBounds);
            }
        }
    }

    /// <summary>
    /// Gives drop-downs (and their submenus) the themed renderer of an XMenuStrip.
    /// </summary>
    private void ThemeDropDown(ToolStripDropDown dd)
    {
        var r = (_popup ?? dd).Renderer as XUI.Controls.XToolStripRenderer ?? _menu?.Renderer as XUI.Controls.XToolStripRenderer;
        if (r == null)
        {
            return;
        }

        if (dd.Renderer is not XUI.Controls.XToolStripRenderer)
        {
            dd.Renderer = r;
        }

        foreach (var sub in dd.Items.OfType<ToolStripDropDownItem>())
        {
            if (sub.HasDropDownItems)
            {
                ThemeDropDown(sub.DropDown);
            }
        }
    }

    /// <summary>
    /// The innermost open drop-down under <paramref name="dd"/> and how deep it is (0 = dd itself).
    /// </summary>
    private static (ToolStripDropDown Drop, int Depth) Deepest(ToolStripDropDown dd)
    {
        int depth = 0;
        while (dd.Items.OfType<ToolStripDropDownItem>().FirstOrDefault(i => i.HasDropDownItems && i.DropDown.Visible) is { } open)
        {
            dd = open.DropDown;
            depth++;
        }

        return (dd, depth);
    }

    private int NextEnabled(int from, int step)
    {
        for (int k = 1; k <= _heads.Count; k++)
        {
            int i = ((from + step * k) % _heads.Count + _heads.Count) % _heads.Count;
            if (_heads[i].Item.Enabled)
            {
                return i;
            }
        }

        return from;
    }

    /// <summary>
    /// Left / Right while a menu is open move to the neighbouring menu (unless a submenu takes the key).
    /// </summary>
    private bool HandleMenuKey(Keys key)
    {
        if (_popup == null || _openMenu < 0 || _openMenu >= _heads.Count)
        {
            return false;
        }

        if (key == Keys.Menu || key == Keys.F10)
        {
            BeginInvoke(CloseTitleBarMenu);
            return true;
        }

        if (key != Keys.Left && key != Keys.Right)
        {
            return false;
        }

        var (drop, depth) = Deepest(_popup);
        if (key == Keys.Left && depth > 0)
        {
            return false; // closes the submenu
        }

        if (key == Keys.Right)
        {
            var selected = drop.Items.Cast<ToolStripItem>().FirstOrDefault(i => i.Selected);
            if (selected is ToolStripDropDownItem { HasDropDownItems: true, Enabled: true })
            {
                return false; // opens the submenu
            }
        }

        int target = NextEnabled(_openMenu, key == Keys.Right ? 1 : -1);
        if (target == _openMenu)
        {
            return true;
        }

        BeginInvoke(() => OpenTitleBarMenu(target, keyboard: true));
        return true;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_altClickFilter == null && !DesignMode)
        {
            _altClickFilter = new AltClickFilter(this);
            Application.AddMessageFilter(_altClickFilter);
        }
    }

    private static char Mnemonic(string text)
    {
        for (int i = 0; i < text.Length - 1; i++)
        {
            if (text[i] != '&')
            {
                continue;
            }

            if (text[i + 1] == '&')
            {
                i++;
                continue;
            }

            return char.ToUpperInvariant(text[i + 1]);
        }

        return '\0';
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_SYSCOMMAND && ((int)m.WParam & 0xFFF0) == SC_KEYMENU && _heads.Count > 0 && !DesignMode)
        {
            int ch = (int)m.LParam;
            if (ch == 0 && _altUsedWithMouse)
            {
                // Alt was held for a click or drag (Alt+click is a common modifier): releasing it must not open the menu
                _altUsedWithMouse = false;
                m.Result = IntPtr.Zero;
                return;
            }

            if (ch == 0)
            {
                // Alt pressed and released on its own, or F10
                int first = _heads.FindIndex(h => h.Item.Enabled);
                if (first >= 0)
                {
                    BeginInvoke(() => OpenTitleBarMenu(first, keyboard: true));
                }

                m.Result = IntPtr.Zero;
                return;
            }

            if (ch != ' ')
            {
                char c = char.ToUpperInvariant((char)ch);
#pragma warning disable CS8604 // Possible null reference argument.
                int idx = _heads.FindIndex(h => h.Item.Enabled && Mnemonic(h.Item.Text) == c);
#pragma warning restore CS8604 // Possible null reference argument.
                if (idx >= 0)
                {
                    BeginInvoke(() => OpenTitleBarMenu(idx, keyboard: true));
                    m.Result = IntPtr.Zero;
                    return;
                }
            }
        }

        base.WndProc(ref m);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_menu != null
            && keyData != Keys.None
            && !(IsTextEditingKey(keyData) && TextInputHasFocus())
            && FindShortcut(_menu.Items, keyData) is { } item)
        {
            item.PerformClick();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>
    /// Keys a focused text box needs for itself (menu shortcuts on them would break typing and editing).
    /// </summary>
    private static bool IsTextEditingKey(Keys keyData)
    {
        Keys code = keyData & Keys.KeyCode;
        Keys mods = keyData & Keys.Modifiers;
        if ((mods & Keys.Alt) != 0)
        {
            return false;
        }

        if (code is Keys.Back or Keys.Delete or Keys.Insert or Keys.Home or Keys.End or Keys.Left or Keys.Right or Keys.Up or Keys.Down)
        {
            return true;
        }

        if (mods == Keys.Control && code is Keys.A or Keys.C or Keys.V or Keys.X or Keys.Z or Keys.Y)
        {
            return true;
        }

        if ((mods & Keys.Control) == 0
            && code is >= Keys.Space and <= Keys.OemBackslash or >= Keys.D0 and <= Keys.Z or >= Keys.NumPad0 and <= Keys.Divide)
        {
            return true;
        }

        return false;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
#pragma warning disable SYSLIB1054 // Use 'LibraryImportAttribute' instead of 'DllImportAttribute' to generate P/Invoke marshalling code at compile time
    private static extern IntPtr GetFocus();

#pragma warning restore SYSLIB1054 // Use 'LibraryImportAttribute' instead of 'DllImportAttribute' to generate P/Invoke marshalling code at compile time

    private static bool TextInputHasFocus()
    {
        var c = Control.FromChildHandle(GetFocus());
        return c is TextBoxBase { ReadOnly: false } || c is ComboBox { DropDownStyle: not ComboBoxStyle.DropDownList } || c is UpDownBase;
    }

    private static ToolStripMenuItem? FindShortcut(ToolStripItemCollection items, Keys keys)
    {
        foreach (ToolStripItem i in items)
        {
            if (i is not ToolStripMenuItem mi || !mi.Available || !mi.Enabled)
            {
                continue;
            }

            if (mi.ShortcutKeys == keys)
            {
                return mi;
            }

            if (mi.HasDropDownItems && FindShortcut(mi.DropDownItems, keys) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_keyFilter != null)
            {
                Application.RemoveMessageFilter(_keyFilter);
                _keyFilter = null;
            }

            if (_altClickFilter != null)
            {
                Application.RemoveMessageFilter(_altClickFilter);
                _altClickFilter = null;
            }

            _popup?.Close();
            TitleBarMenu = null;
        }

        base.Dispose(disposing);
    }

    #endregion
}
