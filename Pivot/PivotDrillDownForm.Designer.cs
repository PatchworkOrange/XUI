#nullable disable

namespace XUI.Pivot;

partial class PivotDrillDownForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _grid = new XUI.Grid.XGrid();
        _summary = new XUI.Controls.XLabel();
        _bottom = new Panel();
        _close = new XUI.Controls.XButton();
        _content.SuspendLayout();
        _bottom.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_grid);
        _content.Controls.Add(_summary);
        _content.Controls.Add(_bottom);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _grid
        // 
        _grid.Dock = DockStyle.Fill;
        _grid.Name = "_grid";
        _grid.TabIndex = 0;
        // 
        // _summary
        // 
        _summary.AutoSize = false;
        _summary.Dock = DockStyle.Top;
        _summary.Name = "_summary";
        _summary.Padding = new Padding(12, 6, 0, 0);
        _summary.Size = new Size(820, 30);
        _summary.Style = XUI.Controls.LabelStyle.Muted;
        // 
        // _bottom
        // 
        _bottom.BackColor = Color.Transparent;
        _bottom.Controls.Add(_close);
        _bottom.Dock = DockStyle.Bottom;
        _bottom.Location = new Point(0, 408);
        _bottom.Name = "_bottom";
        _bottom.Size = new Size(820, 52);
        _bottom.TabIndex = 1;
        // 
        // _close
        // 
        _close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _close.DialogResult = DialogResult.OK;
        _close.Location = new Point(712, 9);
        _close.Name = "_close";
        _close.Size = new Size(96, 34);
        _close.TabIndex = 0;
        _close.Text = "Close";
        // 
        // PivotDrillDownForm
        // 
        AcceptButton = _close;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _close;
        ClientSize = new Size(822, 494);
        Controls.Add(_content);
        MinimizeBox = false;
        Name = "PivotDrillDownForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Rows";
        _content.ResumeLayout(false);
        _bottom.ResumeLayout(false);
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Grid.XGrid _grid;
    private XUI.Controls.XLabel _summary;
    private Panel _bottom;
    private XUI.Controls.XButton _close;
}
