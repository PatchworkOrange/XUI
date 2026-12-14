#nullable disable

namespace XUI.Pivot;

partial class PivotFieldListForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _layout = new TableLayoutPanel();
        _search = new XUI.Controls.XTextBox();
        _all = new FieldBox();
        _hint = new XUI.Controls.XLabel();
        _areas = new TableLayoutPanel();
        _filters = new FieldBox();
        _columns = new FieldBox();
        _rows = new FieldBox();
        _values = new FieldBox();
        _content.SuspendLayout();
        _layout.SuspendLayout();
        _areas.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_layout);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.Padding = new Padding(12);
        _content.TabIndex = 0;
        // 
        // _layout
        // 
        _layout.ColumnCount = 1;
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _layout.Controls.Add(_search, 0, 0);
        _layout.Controls.Add(_all, 0, 1);
        _layout.Controls.Add(_hint, 0, 2);
        _layout.Controls.Add(_areas, 0, 3);
        _layout.Dock = DockStyle.Fill;
        _layout.Name = "_layout";
        _layout.RowCount = 4;
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 52F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 48F));
        _layout.TabIndex = 0;
        // 
        // _search
        // 
        _search.Dock = DockStyle.Fill;
        _search.Margin = new Padding(0, 0, 0, 8);
        _search.Name = "_search";
        _search.PlaceholderText = "Search fields";
        _search.ShowClearButton = true;
        _search.TabIndex = 0;
        _search.TextChanged += Search_TextChanged;
        // 
        // _all
        // 
        _all.Dock = DockStyle.Fill;
        _all.Margin = new Padding(0);
        _all.Name = "_all";
        _all.TabIndex = 1;
        // 
        // _hint
        // 
        _hint.AutoSize = true;
        _hint.Margin = new Padding(0, 6, 0, 0);
        _hint.Name = "_hint";
        _hint.Style = XUI.Controls.LabelStyle.Muted;
        _hint.Text = "Drag fields between the areas below.";
        // 
        // _areas
        // 
        _areas.ColumnCount = 2;
        _areas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _areas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _areas.Controls.Add(_filters, 0, 0);
        _areas.Controls.Add(_columns, 1, 0);
        _areas.Controls.Add(_rows, 0, 1);
        _areas.Controls.Add(_values, 1, 1);
        _areas.Dock = DockStyle.Fill;
        _areas.Margin = new Padding(0);
        _areas.Name = "_areas";
        _areas.RowCount = 2;
        _areas.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        _areas.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        _areas.TabIndex = 2;
        // 
        // _filters
        // 
        _filters.Area = PivotArea.Filter;
        _filters.Dock = DockStyle.Fill;
        _filters.Name = "_filters";
        _filters.TabIndex = 0;
        _filters.Title = "Filters";
        // 
        // _columns
        // 
        _columns.Area = PivotArea.Column;
        _columns.Dock = DockStyle.Fill;
        _columns.Name = "_columns";
        _columns.TabIndex = 1;
        _columns.Title = "Columns";
        // 
        // _rows
        // 
        _rows.Area = PivotArea.Row;
        _rows.Dock = DockStyle.Fill;
        _rows.Name = "_rows";
        _rows.TabIndex = 2;
        _rows.Title = "Rows";
        // 
        // _values
        // 
        _values.Area = PivotArea.Data;
        _values.Dock = DockStyle.Fill;
        _values.Name = "_values";
        _values.TabIndex = 3;
        _values.Title = "Values";
        // 
        // PivotFieldListForm
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(382, 594);
        Controls.Add(_content);
        MaximizeBox = false;
        MinimizeBox = false;
        MinimumSize = new Size(320, 440);
        Name = "PivotFieldListForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Text = "Pivot fields";
        Load += PivotFieldListForm_Load;
        _content.ResumeLayout(false);
        _layout.ResumeLayout(false);
        _layout.PerformLayout();
        _areas.ResumeLayout(false);
        ResumeLayout(false);
    }

    private Panel _content;
    private TableLayoutPanel _layout;
    private XUI.Controls.XTextBox _search;
    private FieldBox _all;
    private XUI.Controls.XLabel _hint;
    private TableLayoutPanel _areas;
    private FieldBox _filters;
    private FieldBox _columns;
    private FieldBox _rows;
    private FieldBox _values;
}
