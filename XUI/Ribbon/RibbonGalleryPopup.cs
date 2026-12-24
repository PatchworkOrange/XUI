using XUI.Controls;
using XUI.Drawing;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Ribbon;

internal sealed class RibbonGalleryPopup : XControl
{
    private readonly XRibbon _ribbon;

    private readonly XRibbonGallery _gallery;

    private readonly XGallery _view = new XGallery
    {
        Dock = DockStyle.Fill,
        SelectionMode = GallerySelectionMode.Single,
        ShowDescriptions = false
    };

    private readonly XTextBox? _filter;

    private readonly List<(ToolStripItem Item, Rectangle Bounds)> _commands = new List<(ToolStripItem, Rectangle)>();

    private readonly Panel _commandPanel = new Panel
    {
        Dock = DockStyle.Bottom,
        BackColor = Color.Transparent
    };

    private int _hotCommand = -1;

    private Point? _gripFrom;

    private Size _gripSize;

    internal ToolStripDropDown? Host;

    internal XGallery View => _view;

    private Rectangle GripRect => new Rectangle(_commandPanel.Width - S(16), _commandPanel.Height - S(14), S(14), S(14));

    public RibbonGalleryPopup(XRibbon ribbon, XRibbonGallery gallery)
    {
        _ribbon = ribbon;
        _gallery = gallery;
        Font = ribbon.Font;
        AnimationDuration = 0;
        Padding = new Padding(S(1));
        _view.Font = ribbon.Font;
        _view.ItemSize = gallery.ItemSize;
        _view.ShowGroups = gallery.ShowGroups && gallery.Items.Any((RibbonGalleryItem i) => i.Group.Length > 0);
        _view.ShowCaptions = gallery.ShowDropDownCaptions;
        _view.ItemSpacing = 4;
        foreach (RibbonGalleryItem visibleItem in gallery.VisibleItems)
        {
            XGalleryItem xGalleryItem = _view.Items.Add(
                visibleItem.Caption,
                visibleItem.Glyph,
                visibleItem.Description,
                visibleItem.Group,
                visibleItem.Image);
            xGalleryItem.Enabled = visibleItem.Enabled && gallery.Enabled;
            xGalleryItem.ToolTip = ((visibleItem.ToolTip.Length > 0)
                ? visibleItem.ToolTip
                : (gallery.ShowDropDownCaptions ? "" : visibleItem.Caption));
            xGalleryItem.Tag = visibleItem;
            if (gallery.AllowSelection && gallery.SelectedItem == visibleItem)
            {
                _view.SelectedItem = xGalleryItem;
            }
        }

        _view.ItemClick += (object? _, GalleryItemEventArgs e) =>
        {
            if (e.Item.Tag is RibbonGalleryItem item && e.Item.Enabled)
            {
                Host?.Close();
                _gallery.PerformItemClick(item);
            }
        };
        _view.HotItemChanged += (object? _, GalleryHotItemEventArgs e) =>
        {
            _gallery.RaiseHover(e.Item?.Tag as RibbonGalleryItem);
        };
        _view.KeyDown += (object? _, KeyEventArgs e) =>
        {
            if (e.KeyCode == Keys.Return && _view.FocusedItem?.Tag is RibbonGalleryItem item)
            {
                e.Handled = true;
                Host?.Close();
                _gallery.PerformItemClick(item);
            }
        };
        int num = 0;
        ContextMenuStrip? dropDownMenu = gallery.DropDownMenu;
        if (dropDownMenu != null)
        {
            ToolStripItemCollection items = dropDownMenu.Items;
            if (items != null && items.Count > 0)
            {
                foreach (ToolStripItem item2 in dropDownMenu.Items)
                {
                    if (item2.Available)
                    {
                        int num2 = ((item2 is ToolStripSeparator) ? S(9) : S(30));
                        _commands.Add((item2, new Rectangle(0, num + S(4), 0, num2)));
                        num += num2;
                    }
                }

                num += S(8);
            }
        }

        _commandPanel.Height = num + S(14);
        _commandPanel.Paint += PaintCommands;
        _commandPanel.MouseMove += CommandsMouseMove;
        _commandPanel.MouseLeave += (object? _, EventArgs _) =>
        {
            _hotCommand = -1;
            _commandPanel.Invalidate();
        };
        _commandPanel.MouseDown += CommandsMouseDown;
        _commandPanel.MouseUp += CommandsMouseUp;
        Controls.Add(_view);
        Controls.Add(_commandPanel);
        if (gallery.ShowFilter)
        {
            _filter = new XTextBox
            {
                Dock = DockStyle.Top,
                PlaceholderText = "Search",
                Height = S(32)
            };
            _filter.TextChanged += (object? _, EventArgs _) =>
            {
                _view.FilterText = _filter.Text;
            };
            _filter.KeyDown += (object? _, KeyEventArgs e) =>
            {
                if (e.KeyCode == Keys.Down)
                {
                    e.Handled = true;
                    _view.Focus();
                }
            };
            Panel panel = new Panel
            {
                Dock = DockStyle.Top,
                Height = S(40),
                Padding = new Padding(S(6), S(6), S(6), S(2)),
                BackColor = Color.Transparent
            };
            panel.Controls.Add(_filter);
            Controls.Add(panel);
        }

        int cols = ((gallery.DropDownColumns > 0) ? gallery.DropDownColumns : gallery.MaxColumns);
        int num3 = S(_view.ItemSpacing);
        int num4 = S(8);
        int num5 = S(14);
        int num6 = S(gallery.ItemSize.Width) + S(12);
        int num7 = S(gallery.ItemSize.Height) + S(12) + (gallery.ShowDropDownCaptions ? (Font.Height + S(6)) : 0);
        IReadOnlyList<RibbonGalleryItem> visibleItems = gallery.VisibleItems;
        int num8 = (_view.ShowGroups ? visibleItems.Select((RibbonGalleryItem i) => i.Group).Distinct().Count() : 0);
        int val = num4 * 2 + ((num8 > 0) ? (from i in visibleItems
                                            group i by i.Group).Sum((IGrouping<string, RibbonGalleryItem> g) => (g.Count() + cols - 1) / cols) : ((visibleItems.Count + cols - 1) / Math.Max(
                                                1,
                                                cols))) * (num7 + num3) + num8 * (S(34) + S(8));
        int width = Math.Max(S(180), num4 * 2 + cols * num6 + (cols - 1) * num3 + num5 + S(4));
        int val2 = Math.Min(S(gallery.DropDownMaxHeight), val) + _commandPanel.Height + ((_filter != null) ? S(40) : 0) + S(2);
        Size = new Size(width, Math.Max(S(120), val2));
    }

    internal void FocusGallery()
    {
        if (_filter != null)
        {
            _filter.Focus();
        }
        else
        {
            _view.Focus();
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        XTheme theme = XControl.Theme;
        using (SolidBrush brush = new SolidBrush(theme.MenuBack))
        {
            e.Graphics.FillRectangle(brush, ClientRectangle);
        }

        using Pen pen = new Pen(theme.MenuBorder);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    private void PaintCommands(object? sender, PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.HighQuality();
        XTheme theme = XControl.Theme;
        int width = _commandPanel.Width;
        using (Pen pen = new Pen(theme.MenuSeparator))
        {
            graphics.DrawLine(pen, S(4), 0, width - S(4), 0);
        }

        for (int i = 0; i < _commands.Count; i++)
        {
            (ToolStripItem Item, Rectangle Bounds) tuple = _commands[i];
            ToolStripItem item = tuple.Item;
            Rectangle item2 = tuple.Bounds;
            Rectangle rectangle = new Rectangle(S(4), item2.Top, width - S(8), item2.Height);
            if (item is ToolStripSeparator)
            {
                using (Pen pen2 = new Pen(theme.MenuSeparator))
                {
                    graphics.DrawLine(
                        pen2,
                        rectangle.Left + S(28),
                        rectangle.Top + rectangle.Height / 2,
                        rectangle.Right,
                        rectangle.Top + rectangle.Height / 2);
                }

                continue;
            }

            if (i == _hotCommand && item.Enabled)
            {
                Painter.FillShape(graphics, theme.MenuHover, rectangle, S(4f), CornerShape);
            }

            if (item.Image != null)
            {
                Painter.DrawImage(
                    graphics,
                    item.Image,
                    new Rectangle(rectangle.Left + S(6), rectangle.Top + (rectangle.Height - S(16)) / 2, S(16), S(16)),
                    item.Enabled);
            }

            TextRenderer.DrawText(
                graphics,
                item.Text,
                Font,
                Rectangle.FromLTRB(rectangle.Left + S(32), rectangle.Top, rectangle.Right - S(8), rectangle.Bottom),
                item.Enabled ? theme.Text : theme.TextDisabled,
                TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
        }

        Rectangle gripRect = GripRect;
        using SolidBrush brush = new SolidBrush(theme.TextMuted);
        for (int j = 0; j < 3; j++)
        {
            for (int k = 0; k <= j; k++)
            {
                graphics.FillRectangle(brush, gripRect.Right - S(4) - (j - k) * S(4), gripRect.Bottom - S(4) - k * S(4), S(2), S(2));
            }
        }
    }

    private int CommandAt(Point p)
    {
        for (int i = 0; i < _commands.Count; i++)
        {
            if (!(_commands[i].Item is ToolStripSeparator) && p.Y >= _commands[i].Bounds.Top && p.Y < _commands[i].Bounds.Bottom)
            {
                return i;
            }
        }

        return -1;
    }

    private void CommandsMouseMove(object? sender, MouseEventArgs e)
    {
        Point? gripFrom = _gripFrom;
        if (gripFrom.HasValue)
        {
            Point valueOrDefault = gripFrom.GetValueOrDefault();
            if (Host != null)
            {
                Size size = (Size = new Size(
                    Math.Max(S(160), _gripSize.Width + System.Windows.Forms.Cursor.Position.X - valueOrDefault.X),
                    Math.Max(S(120), _gripSize.Height + System.Windows.Forms.Cursor.Position.Y - valueOrDefault.Y)));
                Host.Size = size;
                if (Host.Items.Count > 0)
                {
                    Host.Items[0].Size = size;
                }

                return;
            }
        }

        _commandPanel.Cursor = (GripRect.Contains(e.Location) ? Cursors.SizeNWSE : Cursors.Default);
        int num = CommandAt(e.Location);
        if (num != _hotCommand)
        {
            _hotCommand = num;
            _commandPanel.Invalidate();
        }
    }

    private void CommandsMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && GripRect.Contains(e.Location))
        {
            _gripFrom = System.Windows.Forms.Cursor.Position;
            _gripSize = Size;
            _commandPanel.Capture = true;
        }
    }

    private void CommandsMouseUp(object? sender, MouseEventArgs e)
    {
        if (_gripFrom.HasValue)
        {
            _gripFrom = null;
            _commandPanel.Capture = false;
            return;
        }

        int num = CommandAt(e.Location);
        if (num >= 0 && _commands[num].Item.Enabled)
        {
            ToolStripItem item = _commands[num].Item;
            Host?.Close();
            item.PerformClick();
        }
    }
}
