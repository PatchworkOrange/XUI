using System.ComponentModel;
using XUI.Disassembly;

namespace XUI.Controls;

/// <summary>
/// Virtualized assembly listing: address, bytes, mnemonic and operands per row,
/// function-start markers, selection with keyboard navigation, and double-click
/// activation (follow-branch) via <see cref="AddressActivated"/>.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(SelectedAddress))]
[Description("Virtualized linear-sweep disassembly listing with selection and follow-branch activation.")]
public class XDisassemblyView : XControl
{
    private readonly XScrollBar _scroll;
    private IReadOnlyList<DisasmInstruction> _instructions = [];
    private readonly Dictionary<ulong, int> _indexByAddress = [];
    private IReadOnlySet<ulong>? _functionStarts;
    private int _topIndex;
    private int _selectedIndex = -1;
    private ulong? _selectedAddress;
    private int _charW = 8;
    private int _rowH = 16;
    private int _addrChars = 10;
    private bool _syncingScroll;

    public event EventHandler? SelectionChanged;

    /// <summary>
    /// Raised on double-click with the clicked instruction address (handlers typically follow BranchTarget).
    /// </summary>
    public event EventHandler<ulong>? AddressActivated;

    public XDisassemblyView()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        var w = Theme.Window;
        if (!w.IsEmpty)
        {
            BackColor = w;
        }

        Font = new Font("Consolas", 10.5f);
        _scroll = new XScrollBar
        {
            Dock = DockStyle.Right,
            Orientation = Orientation.Vertical,
            AnimationDuration = 0
        };
        _scroll.Scroll += ScrollBar_Scroll;
        Controls.Add(_scroll);
        Measure();
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<DisasmInstruction> Instructions => _instructions;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlySet<ulong>? FunctionStarts
    {
        get => _functionStarts;
        set
        {
            _functionStarts = value;
            Invalidate();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ulong? SelectedAddress
    {
        get => _selectedAddress;
        set
        {
            if (value is { } va && _indexByAddress.TryGetValue(va, out int idx))
            {
                SelectIndex(idx);
            }
            else if (_selectedAddress != value)
            {
                _selectedAddress = value;
                _selectedIndex = -1;
                Invalidate();
            }
        }
    }

    /// <summary>
    /// Disassembles <paramref name="data"/> (linear sweep) and shows the result.
    /// </summary>
    public void SetData(byte[] data, ulong baseVa, bool x64)
    {
        SetInstructions(X86Disassembler.Disassemble(data, 0, data.Length, baseVa, x64));
    }

    public void SetInstructions(IReadOnlyList<DisasmInstruction> instructions)
    {
        _instructions = instructions ?? [];
        _indexByAddress.Clear();
        for (int i = 0; i < _instructions.Count; i++)
        {
            _indexByAddress[_instructions[i].Address] = i;
        }

        _addrChars = _instructions.Count > 0 && _instructions[^1].Address >= 0x1_0000_0000 ? 18 : 10;
        _topIndex = 0;
        _selectedIndex = -1;
        _selectedAddress = null;
        SyncScrollBar();
        Invalidate();
    }

    /// <summary>
    /// Selects the instruction at <paramref name="address"/> if present, scrolling it into view.
    /// </summary>
    public bool GoToAddress(ulong address)
    {
        if (!_indexByAddress.TryGetValue(address, out int idx))
        {
            return false;
        }

        SelectIndex(idx);
        return true;
    }

    private void Measure()
    {
        using var g = CreateGraphics();
        _charW = Math.Max(1, TextRenderer.MeasureText(g, "0", Font, Size.Empty, TextFormatFlags.NoPadding).Width);
        _rowH = Math.Max(14, Font.Height + 2);
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        Measure();
        SyncScrollBar();
        Invalidate();
    }

    private int VisibleRows => Math.Max(1, ClientSize.Height / Math.Max(1, _rowH));

    private void SyncScrollBar()
    {
        _syncingScroll = true;
        try
        {
            _scroll.Maximum = Math.Max(0, _instructions.Count - 1);
            _scroll.LargeChange = Math.Max(1, VisibleRows);
            _scroll.SmallChange = 1;
            _scroll.Value = Math.Clamp(_topIndex, 0, Math.Max(0, _instructions.Count - 1));
        }
        finally
        {
            _syncingScroll = false;
        }
    }

    private void ScrollBar_Scroll(object? sender, ScrollEventArgs e)
    {
        if (_syncingScroll)
        {
            return;
        }

        _topIndex = Math.Clamp(_scroll.Value, 0, Math.Max(0, _instructions.Count - VisibleRows));
        Invalidate();
    }

    private void SelectIndex(int idx)
    {
        if (idx < 0 || idx >= _instructions.Count)
        {
            return;
        }

        bool changed = idx != _selectedIndex;
        _selectedIndex = idx;
        _selectedAddress = _instructions[idx].Address;
        EnsureVisible(idx);
        Invalidate();
        if (changed)
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void EnsureVisible(int idx)
    {
        int vis = VisibleRows;
        if (idx < _topIndex)
        {
            _topIndex = idx;
        }
        else if (idx >= _topIndex + vis)
        {
            _topIndex = idx - vis + 1;
        }

        _topIndex = Math.Clamp(_topIndex, 0, Math.Max(0, _instructions.Count - vis));
        SyncScrollBar();
    }

    private static string FmtAddr(ulong va, int chars) =>
        chars >= 18 ? $"0x{va:X16}" : $"0x{va:X8}";

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        g.Clear(BackColor);
        if (_instructions.Count == 0)
        {
            TextRenderer.DrawText(g, "No disassembly loaded", Font, ClientRectangle, t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        int addrX = 30;
        int bytesX = addrX + _addrChars * _charW + 10;
        int mnemX = bytesX + 31 * _charW;
        int visible = VisibleRows;
        _topIndex = Math.Clamp(_topIndex, 0, Math.Max(0, _instructions.Count - visible));

        for (int row = 0; row < visible; row++)
        {
            int idx = _topIndex + row;
            if (idx >= _instructions.Count)
            {
                break;
            }

            var ins = _instructions[idx];
            int y = row * _rowH;
            bool selected = idx == _selectedIndex;
            bool isFunc = _functionStarts?.Contains(ins.Address) == true;
            if (selected)
            {
                using var b = new SolidBrush(t.Accent);
                g.FillRectangle(b, new Rectangle(0, y, ClientSize.Width, _rowH));
            }

            var point = new Point(0, y + 1);
            if (isFunc)
            {
                TextRenderer.DrawText(g, "fn", Font, new Point(4, y + 1), selected ? t.AccentText : t.Accent,
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }

            var addrColor = selected ? t.AccentText : isFunc ? t.Accent : t.TextMuted;
            var textColor = selected ? t.AccentText : t.Text;
            var byteColor = selected ? t.AccentText : t.TextMuted;
            var mnemColor = selected ? t.AccentText
                : ins.IsCall || ins.IsJump || ins.IsReturn ? t.Accent : t.Text;

            TextRenderer.DrawText(g, FmtAddr(ins.Address, _addrChars), Font, new Point(addrX, y + 1), addrColor,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            string bytesText = ins.Length > 10
                ? string.Join(" ", ins.Bytes.Take(10).Select(bb => bb.ToString("X2"))) + " …"
                : ins.BytesHex;
            TextRenderer.DrawText(g, bytesText, Font, new Point(bytesX, y + 1), byteColor,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, ins.Mnemonic, Font, new Point(mnemX, y + 1), mnemColor,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            if (ins.Operands.Length > 0)
            {
                int mw = TextRenderer.MeasureText(g, ins.Mnemonic + " ", Font, Size.Empty, TextFormatFlags.NoPadding).Width;
                TextRenderer.DrawText(g, ins.Operands, Font, new Point(mnemX + mw, y + 1), textColor,
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }

            _ = point;
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        int idx = _topIndex + e.Y / Math.Max(1, _rowH);
        if (idx < 0 || idx >= _instructions.Count)
        {
            return;
        }

        SelectIndex(idx);
        if (e.Clicks >= 2)
        {
            AddressActivated?.Invoke(this, _instructions[idx].Address);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        int delta = Math.Sign(e.Delta);
        if (delta == 0)
        {
            return;
        }

        _topIndex = Math.Clamp(_topIndex - delta * 3, 0, Math.Max(0, _instructions.Count - VisibleRows));
        SyncScrollBar();
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int vis = VisibleRows;
        int cur = _selectedIndex < 0 ? 0 : _selectedIndex;
        int? next = e.KeyCode switch
        {
            Keys.Down => cur + 1,
            Keys.Up => cur - 1,
            Keys.PageDown => cur + vis,
            Keys.PageUp => cur - vis,
            Keys.Home => 0,
            Keys.End => _instructions.Count - 1,
            _ => null,
        };
        if (next is { } n && _instructions.Count > 0)
        {
            SelectIndex(Math.Clamp(n, 0, _instructions.Count - 1));
            e.Handled = true;
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        SyncScrollBar();
        Invalidate();
    }
}
