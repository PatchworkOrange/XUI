#nullable disable

namespace XUI.Editors;

partial class XFindReplaceDialog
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
        _word = new XUI.Controls.XCheckBox();
        _regex = new XUI.Controls.XCheckBox();
        _up = new XUI.Controls.XCheckBox();
        _wrap = new XUI.Controls.XCheckBox();
        _status = new XUI.Controls.XLabel();
        _next = new XUI.Controls.XButton();
        _replaceOne = new XUI.Controls.XButton();
        _replaceAll = new XUI.Controls.XButton();
        _toggle = new XUI.Controls.XButton();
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
        _content.Controls.Add(_word);
        _content.Controls.Add(_regex);
        _content.Controls.Add(_up);
        _content.Controls.Add(_wrap);
        _content.Controls.Add(_status);
        _content.Controls.Add(_next);
        _content.Controls.Add(_replaceOne);
        _content.Controls.Add(_replaceAll);
        _content.Controls.Add(_toggle);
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
        _find.Size = new Size(300, 32);
        _find.TabIndex = 0;
        _find.TextChanged += Option_Changed;
        // 
        // _replace
        // 
        _replace.Location = new Point(16, 54);
        _replace.Name = "_replace";
        _replace.PlaceholderText = "Replace with";
        _replace.Size = new Size(300, 32);
        _replace.TabIndex = 1;
        // 
        // _case
        // 
        _case.AutoSize = true;
        _case.Location = new Point(16, 98);
        _case.Name = "_case";
        _case.TabIndex = 2;
        _case.Text = "Match case";
        _case.CheckedChanged += Option_Changed;
        // 
        // _word
        // 
        _word.AutoSize = true;
        _word.Location = new Point(166, 98);
        _word.Name = "_word";
        _word.TabIndex = 3;
        _word.Text = "Whole word";
        _word.CheckedChanged += Option_Changed;
        // 
        // _regex
        // 
        _regex.AutoSize = true;
        _regex.Location = new Point(16, 126);
        _regex.Name = "_regex";
        _regex.TabIndex = 4;
        _regex.Text = "Regular expressions";
        _regex.CheckedChanged += Option_Changed;
        // 
        // _up
        // 
        _up.AutoSize = true;
        _up.Location = new Point(166, 126);
        _up.Name = "_up";
        _up.TabIndex = 5;
        _up.Text = "Search up";
        _up.CheckedChanged += Option_Changed;
        // 
        // _wrap
        // 
        _wrap.AutoSize = true;
        _wrap.Checked = true;
        _wrap.Location = new Point(16, 154);
        _wrap.Name = "_wrap";
        _wrap.TabIndex = 6;
        _wrap.Text = "Wrap around";
        _wrap.CheckedChanged += Option_Changed;
        // 
        // _status
        // 
        _status.AutoSize = false;
        _status.Location = new Point(16, 186);
        _status.Name = "_status";
        _status.Size = new Size(300, 22);
        _status.Style = XUI.Controls.LabelStyle.Muted;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _next
        // 
        _next.Location = new Point(330, 14);
        _next.Name = "_next";
        _next.Size = new Size(118, 32);
        _next.Style = XUI.Controls.ButtonStyle.Primary;
        _next.TabIndex = 8;
        _next.Text = "Find Next";
        _next.Click += NextButton_Click;
        // 
        // _replaceOne
        // 
        _replaceOne.Location = new Point(330, 54);
        _replaceOne.Name = "_replaceOne";
        _replaceOne.Size = new Size(118, 32);
        _replaceOne.TabIndex = 9;
        _replaceOne.Text = "Replace";
        _replaceOne.Click += ReplaceOneButton_Click;
        // 
        // _replaceAll
        // 
        _replaceAll.Location = new Point(330, 94);
        _replaceAll.Name = "_replaceAll";
        _replaceAll.Size = new Size(118, 32);
        _replaceAll.TabIndex = 10;
        _replaceAll.Text = "Replace All";
        _replaceAll.Click += ReplaceAllButton_Click;
        // 
        // _toggle
        // 
        _toggle.Location = new Point(330, 134);
        _toggle.Name = "_toggle";
        _toggle.Size = new Size(118, 32);
        _toggle.Style = XUI.Controls.ButtonStyle.Subtle;
        _toggle.TabIndex = 11;
        _toggle.Text = "Find only";
        _toggle.Click += ToggleButton_Click;
        // 
        // _close
        // 
        _close.DialogResult = DialogResult.Cancel;
        _close.Location = new Point(330, 174);
        _close.Name = "_close";
        _close.Size = new Size(118, 32);
        _close.TabIndex = 12;
        _close.Text = "Close";
        _close.Click += CloseButton_Click;
        // 
        // XFindReplaceDialog
        // 
        AcceptButton = _next;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _close;
        ClientSize = new Size(466, 256);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        KeyPreview = true;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "XFindReplaceDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Text = "Find and Replace";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XTextBox _find;
    private XUI.Controls.XTextBox _replace;
    private XUI.Controls.XCheckBox _case;
    private XUI.Controls.XCheckBox _word;
    private XUI.Controls.XCheckBox _regex;
    private XUI.Controls.XCheckBox _up;
    private XUI.Controls.XCheckBox _wrap;
    private XUI.Controls.XLabel _status;
    private XUI.Controls.XButton _next;
    private XUI.Controls.XButton _replaceOne;
    private XUI.Controls.XButton _replaceAll;
    private XUI.Controls.XButton _toggle;
    private XUI.Controls.XButton _close;
}
