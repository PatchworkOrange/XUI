using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace XUI.Controls;

/// <summary>
/// Tear-off menus: a dashed strip at the top of a drop-down menu. Click it (or drag it away) and the menu becomes a
/// small floating palette that stays open, with live check marks / enabled states, shortcuts and submenus. Turn it on
/// with <see cref="XContextMenuStrip.AllowTearOff"/>, <see cref="XMenuStrip.AllowTearOff"/> or
/// <see cref="Attach(ToolStripDropDown)"/> for any drop-down.
/// </summary>
public static partial class TearOffMenus
{
    private static readonly ConditionalWeakTable<ToolStripDropDown, Tag> s_dropDowns = new();
    private static readonly ConditionalWeakTable<ToolStripDropDownItem, Tag> s_items = new();
    private static readonly ConditionalWeakTable<ToolStripDropDown, Tag> s_disabled = new();
    private static readonly List<XTearOffWindow> s_windows = [];

    /// <summary>
    /// Raised after a menu is torn off (the new or re-activated window is the sender).
    /// </summary>
    public static event EventHandler? TornOff;

    /// <summary>
    /// Floating windows currently open.
    /// </summary>
    public static IReadOnlyList<XTearOffWindow> OpenWindows => s_windows;

    /// <summary>
    /// Adds the tear strip to this drop-down (and, as they open, its submenus). Safe to call repeatedly.
    /// </summary>
    public static void Attach(ToolStripDropDown dropDown)
    {
        s_disabled.Remove(dropDown);
        if (s_dropDowns.TryGetValue(dropDown, out _))
        {
            return;
        }

        s_dropDowns.Add(dropDown, new Tag());
        dropDown.Opening += OnOpening;
        dropDown.Closed += OnClosed;
    }

    /// <summary>
    /// Tears-off support for the drop-down of a menu item (attached lazily the first time it opens).
    /// </summary>
    public static void Attach(ToolStripDropDownItem item)
    {
        if (s_items.TryGetValue(item, out _))
        {
            return;
        }

        s_items.Add(item, new Tag());
        item.DropDownOpening += (_, _) =>
        {
            if (!s_disabled.TryGetValue(item.DropDown, out _))
            {
                Attach(item.DropDown);
            }
        };
    }

    /// <summary>
    /// Removes the tear strip from this drop-down.
    /// </summary>
    public static void Detach(ToolStripDropDown dropDown)
    {
        if (s_dropDowns.TryGetValue(dropDown, out _))
        {
            dropDown.Opening -= OnOpening;
            dropDown.Closed -= OnClosed;
            s_dropDowns.Remove(dropDown);
        }

        s_disabled.AddOrUpdate(dropDown, new Tag());
        RemoveStrip(dropDown);
    }

    public static bool IsAttached(ToolStripDropDown dropDown) => s_dropDowns.TryGetValue(dropDown, out _);

    private static void OnOpening(object? sender, CancelEventArgs e)
    {
        if (sender is not ToolStripDropDown dd || e.Cancel)
        {
            return;
        }

        if (!dd.Items.OfType<TearOffStripItem>().Any())
        {
            dd.Items.Insert(0, new TearOffStripItem());
        }

        foreach (var child in dd.Items.OfType<ToolStripDropDownItem>())
        {
            if (child is not TearOffStripItem)
            {
                Attach(child);
            }
        }
    }

    private static void OnClosed(object? sender, ToolStripDropDownClosedEventArgs e)
    {
        if (sender is ToolStripDropDown dd)
        {
            dd.BeginInvoke(() => RemoveStrip(dd));
        }
    }

    private static void RemoveStrip(ToolStripDropDown dd)
    {
        if (dd.IsDisposed || dd.Visible)
        {
            return;
        }

        foreach (var s in dd.Items.OfType<TearOffStripItem>().ToList())
        {
            dd.Items.Remove(s);
            s.Dispose();
        }
    }

    /// <summary>
    /// The menu's title for its floating window: the owner item's text, else "Menu".
    /// </summary>
    public static string TitleOf(ToolStripDropDown dd) =>
        dd.OwnerItem?.Text is { Length: > 0 } t
            ? t.Replace("&&", "\u0001").Replace("&", "").Replace("\u0001", "&")
            : dd.Text is { Length: > 0 } x ? x : "Menu";

    /// <summary>
    /// Opens (or re-activates) the floating window for a drop-down at <paramref name="screenLocation"/>.
    /// </summary>
    public static XTearOffWindow TearOff(ToolStripDropDown dropDown, Point? screenLocation = null)
    {
        var win = s_windows.FirstOrDefault(w => w.Source == dropDown);
        var at = screenLocation ?? dropDown.Bounds.Location;
        if (win == null)
        {
            win = new XTearOffWindow(dropDown) { Location = at };
            s_windows.Add(win);
            win.FormClosed += (_, _) => s_windows.Remove(win);
            var owner = OwnerForm(dropDown);
            if (owner != null)
            {
                win.Show(owner);
            }
            else
            {
                win.Show();
            }
        }
        else
        {
            win.Location = at;
            win.Activate();
        }

        TornOff?.Invoke(win, EventArgs.Empty);
        return win;
    }

    internal static Form? OwnerForm(ToolStripDropDown dd)
    {
        ToolStripItem? item = dd.OwnerItem;
        ToolStrip? strip = dd;
        while (item != null)
        {
            strip = item.Owner;
            item = (strip as ToolStripDropDown)?.OwnerItem;
        }

        return strip switch
        {
            ContextMenuStrip cms => cms.SourceControl?.FindForm() ?? Form.ActiveForm,
            ToolStripDropDown => Form.ActiveForm,
            { } s => s.FindForm(),
            _ => Form.ActiveForm,
        };
    }

    /// <summary>
    /// Closes the drop-down and every parent drop-down it was opened from.
    /// </summary>
    internal static void CloseChain(ToolStripDropDown dd)
    {
        ToolStripDropDown? cur = dd;
        while (cur != null)
        {
            var parent = cur.OwnerItem?.Owner as ToolStripDropDown;
            cur.Close(ToolStripDropDownCloseReason.ItemClicked);
            cur = parent;
        }
    }
}
