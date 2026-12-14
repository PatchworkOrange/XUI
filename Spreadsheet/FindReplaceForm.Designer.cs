#nullable disable

namespace XUI.Spreadsheet;

partial class FindReplaceForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _find = new XUI.Controls.XTextBox();
        _replace = new XUI.Controls.XTextBox();
        _case = new XUI.Controls.XCheckBox();
        _whole = new XUI.Controls.XCheckBox();
        _values = new XUI.Controls.XCheckBox();
        _all = new XUI.Controls.XCheckBox();
        _status = new XUI.Controls.XLabel();
        _next = new XUI.Controls.XButton();
        _prev = new XUI.Controls.XButton();
        _one = new XUI.Controls.XButton();
        _every = new XUI.Controls.XButton();
        _close = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_find);
        _content.Controls.Add(_replace);
        _content.Controls.Add(_case);
        _content.Controls.Add(_whole);
        _content.Controls.Add(_values);
        _content.Controls.Add(_all);
        _content.Controls.Add(_status);
        _content.Controls.Add(_next);
        _content.Controls.Add(_prev);
        _content.Controls.Add(_one);
        _content.Controls.Add(_every);
        _content.Controls.Add(_close);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _find
        // 
        _find.Location = new Point(16, 14);
        _find.Name = "_find";
        _find.PlaceholderText = "Find what";
        _find.Size = new Size(380, 32);
        _find.TabIndex = 0;
        _find.KeyDown += Find_KeyDown;
        // 
        // _replace
        // 
        _replace.Location = new Point(16, 54);
        _replace.Name = "_replace";
        _replace.PlaceholderText = "Replace with";
        _replace.Size = new Size(380, 32);
        _replace.TabIndex = 1;
        _replace.KeyDown += Replace_KeyDown;
        // 
        // _case
        // 
        _case.Location = new Point(16, 94);
        _case.Name = "_case";
        _case.Size = new Size(150, 26);
        _case.TabIndex = 2;
        _case.Text = "Match case";
        // 
        // _whole
        // 
        _whole.Location = new Point(186, 94);
        _whole.Name = "_whole";
        _whole.Size = new Size(150, 26);
        _whole.TabIndex = 3;
        _whole.Text = "Entire cell";
        // 
        // _values
        // 
        _values.Location = new Point(16, 124);
        _values.Name = "_values";
        _values.Size = new Size(230, 26);
        _values.TabIndex = 4;
        _values.Text = "Search values, not formulas";
        // 
        // _all
        // 
        _all.Location = new Point(266, 124);
        _all.Name = "_all";
        _all.Size = new Size(120, 26);
        _all.TabIndex = 5;
        _all.Text = "All sheets";
        // 
        // _status
        // 
        _status.AutoSize = false;
        _status.Location = new Point(16, 158);
        _status.Name = "_status";
        _status.Size = new Size(380, 22);
        _status.Style = XUI.Controls.LabelStyle.Muted;
        // 
        // _next
        // 
        _next.Location = new Point(410, 14);
        _next.Name = "_next";
        _next.Size = new Size(110, 32);
        _next.Style = XUI.Controls.ButtonStyle.Primary;
        _next.TabIndex = 7;
        _next.Text = "Find next";
        _next.Click += NextButton_Click;
        // 
        // _prev
        // 
        _prev.Location = new Point(410, 54);
        _prev.Name = "_prev";
        _prev.Size = new Size(110, 32);
        _prev.TabIndex = 8;
        _prev.Text = "Previous";
        _prev.Click += PreviousButton_Click;
        // 
        // _one
        // 
        _one.Location = new Point(410, 94);
        _one.Name = "_one";
        _one.Size = new Size(110, 32);
        _one.TabIndex = 9;
        _one.Text = "Replace";
        _one.Click += ReplaceButton_Click;
        // 
        // _every
        // 
        _every.Location = new Point(410, 134);
        _every.Name = "_every";
        _every.Size = new Size(110, 32);
        _every.TabIndex = 10;
        _every.Text = "Replace all";
        _every.Click += ReplaceAllButton_Click;
        // 
        // _close
        // 
        _close.Location = new Point(410, 174);
        _close.Name = "_close";
        _close.Size = new Size(110, 32);
        _close.TabIndex = 11;
        _close.Text = "Close";
        _close.Click += CloseButton_Click;
        // 
        // FindReplaceForm
        // 
        AcceptButton = _next;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(538, 254);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        FormClosing += FindReplaceForm_FormClosing;
        KeyDown += FindReplaceForm_KeyDown;
        KeyPreview = true;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "FindReplaceForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Find and replace";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XTextBox _find;
    private XUI.Controls.XTextBox _replace;
    private XUI.Controls.XCheckBox _case;
    private XUI.Controls.XCheckBox _whole;
    private XUI.Controls.XCheckBox _values;
    private XUI.Controls.XCheckBox _all;
    private XUI.Controls.XLabel _status;
    private XUI.Controls.XButton _next;
    private XUI.Controls.XButton _prev;
    private XUI.Controls.XButton _one;
    private XUI.Controls.XButton _every;
    private XUI.Controls.XButton _close;
}
