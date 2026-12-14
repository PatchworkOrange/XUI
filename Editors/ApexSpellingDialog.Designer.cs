#nullable disable

namespace XUI.Editors;

partial class XSpellingDialog
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _notIn = new XUI.Controls.XLabel();
        _context = new SpellingContextView();
        _changeTo = new XUI.Controls.XTextBox();
        _suggLabel = new XUI.Controls.XLabel();
        _suggestions = new XUI.Navigation.XListView();
        _ignore = new XUI.Controls.XButton();
        _ignoreAll = new XUI.Controls.XButton();
        _add = new XUI.Controls.XButton();
        _change = new XUI.Controls.XButton();
        _changeAll = new XUI.Controls.XButton();
        _close = new XUI.Controls.XButton();
        _lang = new XUI.Controls.XLabel();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_notIn);
        _content.Controls.Add(_context);
        _content.Controls.Add(_changeTo);
        _content.Controls.Add(_suggLabel);
        _content.Controls.Add(_suggestions);
        _content.Controls.Add(_ignore);
        _content.Controls.Add(_ignoreAll);
        _content.Controls.Add(_add);
        _content.Controls.Add(_change);
        _content.Controls.Add(_changeAll);
        _content.Controls.Add(_close);
        _content.Controls.Add(_lang);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _notIn
        // 
        _notIn.AutoSize = true;
        _notIn.Location = new Point(16, 12);
        _notIn.Name = "_notIn";
        _notIn.Style = XUI.Controls.LabelStyle.Muted;
        _notIn.Text = "Not in dictionary:";
        // 
        // _context
        // 
        _context.Location = new Point(16, 36);
        _context.Name = "_context";
        _context.Size = new Size(380, 84);
        _context.TabIndex = 1;
        // 
        // _changeTo
        // 
        _changeTo.Location = new Point(16, 130);
        _changeTo.Name = "_changeTo";
        _changeTo.PlaceholderText = "Change to";
        _changeTo.Size = new Size(380, 32);
        _changeTo.TabIndex = 2;
        // 
        // _suggLabel
        // 
        _suggLabel.AutoSize = true;
        _suggLabel.Location = new Point(16, 172);
        _suggLabel.Name = "_suggLabel";
        _suggLabel.Style = XUI.Controls.LabelStyle.Muted;
        _suggLabel.Text = "Suggestions:";
        // 
        // _suggestions
        // 
        _suggestions.Location = new Point(16, 196);
        _suggestions.Name = "_suggestions";
        _suggestions.RowHeight = 26;
        _suggestions.Size = new Size(380, 150);
        _suggestions.TabIndex = 4;
        _suggestions.View = XUI.Navigation.ListViewMode.Details;
        _suggestions.ItemActivate += Suggestions_ItemActivate;
        _suggestions.SelectedIndexChanged += Suggestions_SelectedIndexChanged;
        // 
        // _ignore
        // 
        _ignore.Location = new Point(410, 36);
        _ignore.Name = "_ignore";
        _ignore.Size = new Size(150, 32);
        _ignore.TabIndex = 5;
        _ignore.Text = "Ignore Once";
        _ignore.Click += IgnoreButton_Click;
        // 
        // _ignoreAll
        // 
        _ignoreAll.Location = new Point(410, 76);
        _ignoreAll.Name = "_ignoreAll";
        _ignoreAll.Size = new Size(150, 32);
        _ignoreAll.TabIndex = 6;
        _ignoreAll.Text = "Ignore All";
        _ignoreAll.Click += IgnoreAllButton_Click;
        // 
        // _add
        // 
        _add.Location = new Point(410, 116);
        _add.Name = "_add";
        _add.Size = new Size(150, 32);
        _add.TabIndex = 7;
        _add.Text = "Add to Dictionary";
        _add.Click += AddButton_Click;
        // 
        // _change
        // 
        _change.Location = new Point(410, 170);
        _change.Name = "_change";
        _change.Size = new Size(150, 32);
        _change.Style = XUI.Controls.ButtonStyle.Primary;
        _change.TabIndex = 8;
        _change.Text = "Change";
        _change.Click += ChangeButton_Click;
        // 
        // _changeAll
        // 
        _changeAll.Location = new Point(410, 210);
        _changeAll.Name = "_changeAll";
        _changeAll.Size = new Size(150, 32);
        _changeAll.TabIndex = 9;
        _changeAll.Text = "Change All";
        _changeAll.Click += ChangeAllButton_Click;
        // 
        // _close
        // 
        _close.DialogResult = DialogResult.Cancel;
        _close.Location = new Point(410, 350);
        _close.Name = "_close";
        _close.Size = new Size(150, 32);
        _close.TabIndex = 10;
        _close.Text = "Close";
        _close.Click += CloseButton_Click;
        // 
        // _lang
        // 
        _lang.AutoSize = false;
        _lang.Location = new Point(16, 354);
        _lang.Name = "_lang";
        _lang.Size = new Size(380, 24);
        _lang.Style = XUI.Controls.LabelStyle.Muted;
        _lang.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // XSpellingDialog
        // 
        AcceptButton = _change;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _close;
        ClientSize = new Size(578, 424);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "XSpellingDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Spelling";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XLabel _notIn;
    private SpellingContextView _context;
    private XUI.Controls.XTextBox _changeTo;
    private XUI.Controls.XLabel _suggLabel;
    private XUI.Navigation.XListView _suggestions;
    private XUI.Controls.XButton _ignore;
    private XUI.Controls.XButton _ignoreAll;
    private XUI.Controls.XButton _add;
    private XUI.Controls.XButton _change;
    private XUI.Controls.XButton _changeAll;
    private XUI.Controls.XButton _close;
    private XUI.Controls.XLabel _lang;
}
