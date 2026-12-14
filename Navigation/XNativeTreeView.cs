using System.ComponentModel;
using System.Runtime.InteropServices;

namespace XUI.Navigation;

/// <summary>
/// WinForms-native TreeView with XUI-like dark skinning. Keeps TreeView/TreeNode compatibility.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Nodes))]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(SelectedBackColor), nameof(SelectedForeColor), nameof(ItemHeight), nameof(Indent))]
[Description("Native WinForms TreeView skinned to match XUI.")]
public class XNativeTreeView : TreeView
{
    private Color _selectedBackColor = Color.FromArgb(45, 85, 110);
    private Color _selectedForeColor = Color.FromArgb(240, 248, 250);

    [Category("XUI")]
    [DefaultValue(typeof(Color), "45, 85, 110")]
    public Color SelectedBackColor
    {
        get => _selectedBackColor;
        set
        {
            _selectedBackColor = value;
            Invalidate();
        }
    }

    [Category("XUI")]
    [DefaultValue(typeof(Color), "240, 248, 250")]
    public Color SelectedForeColor
    {
        get => _selectedForeColor;
        set
        {
            _selectedForeColor = value;
            Invalidate();
        }
    }

    public XNativeTreeView()
    {
        DrawMode = TreeViewDrawMode.OwnerDrawText;
        FullRowSelect = true;
        HideSelection = false;
        HotTracking = false;
        ShowLines = false;
        ShowRootLines = false;
        ShowPlusMinus = true;
        BorderStyle = BorderStyle.None;
        BackColor = Color.FromArgb(14, 26, 34);
        ForeColor = Color.FromArgb(230, 237, 240);
        LineColor = Color.FromArgb(100, 140, 160);
        ItemHeight = 22;
        Indent = 18;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        DoubleBuffered = true;
    }

    /// <summary>
    /// No focus rectangles anywhere (matches XControl).
    /// </summary>
    protected override bool ShowFocusCues => false;

    protected override bool ShowKeyboardCues => false;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            SetWindowTheme(Handle, "Explorer", null);
        }
        catch
        {
        }

        SendMessage(Handle, TVM_SETEXTENDEDSTYLE, (IntPtr)TVS_EX_DOUBLEBUFFER, (IntPtr)TVS_EX_DOUBLEBUFFER);
        SendMessage(Handle, TVM_SETBKCOLOR, IntPtr.Zero, (IntPtr)ColorToWin32(BackColor));
        SendMessage(Handle, TVM_SETTEXTCOLOR, IntPtr.Zero, (IntPtr)ColorToWin32(ForeColor));
    }

    protected override void OnDrawNode(DrawTreeNodeEventArgs e)
    {
        if (e.Node == null || e.Bounds.Width <= 0 || e.Bounds.Height <= 0)
        {
            e.DrawDefault = true;
            return;
        }

        var g = e.Graphics;
        int rowHeight = Math.Max(e.Bounds.Height, ItemHeight);
        var row = new Rectangle(0, e.Bounds.Top, ClientSize.Width, rowHeight);
        bool selected = (e.State & TreeNodeStates.Selected) != 0 || SelectedNode == e.Node;
        Color back = selected ? _selectedBackColor : BackColor;
        Color fore = selected ? _selectedForeColor : ForeColor;

        using (var b = new SolidBrush(back))
        {
            g.FillRectangle(b, row);
        }

        var textRect = new Rectangle(e.Bounds.Left, row.Top, Math.Max(0, ClientSize.Width - e.Bounds.Left - 2), row.Height);
        TextRenderer.DrawText(g, e.Node.Text, Font, textRect, fore,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        if (selected && Focused)
        {
            using var pen = new Pen(Color.FromArgb(90, _selectedForeColor), 1);
            g.DrawRectangle(pen, new Rectangle(0, row.Top, Math.Max(0, ClientSize.Width - 1), Math.Max(0, row.Height - 1)));
        }
        // Native plus/minus glyphs are still drawn by Explorer theme; do not draw default text.
    }

    protected override void OnAfterExpand(TreeViewEventArgs e)
    {
        base.OnAfterExpand(e);
        Invalidate();
    }

    protected override void OnAfterCollapse(TreeViewEventArgs e)
    {
        base.OnAfterCollapse(e);
        Invalidate();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0014) // WM_ERASEBKGND
        {
            m.Result = (IntPtr)1;
            return;
        }

        base.WndProc(ref m);
    }

    private static int ColorToWin32(Color c) => c.R | (c.G << 8) | (c.B << 16);

    private const int TVM_SETBKCOLOR = 0x1100 + 29;
    private const int TVM_SETTEXTCOLOR = 0x1100 + 30;
    private const int TVM_SETEXTENDEDSTYLE = 0x1100 + 44;
    private const int TVS_EX_DOUBLEBUFFER = 0x0004;

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string? appName, string? idList);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
