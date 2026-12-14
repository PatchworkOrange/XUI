#nullable disable

namespace XUI.Spreadsheet;

partial class DataValidationForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _allowLabel = new XUI.Controls.XLabel();
        _type = new XUI.Controls.XComboBox();
        _dataLabel = new XUI.Controls.XLabel();
        _op = new XUI.Controls.XComboBox();
        _l1 = new XUI.Controls.XLabel();
        _v1 = new XUI.Controls.XTextBox();
        _l2 = new XUI.Controls.XLabel();
        _v2 = new XUI.Controls.XTextBox();
        _blank = new XUI.Controls.XCheckBox();
        _drop = new XUI.Controls.XCheckBox();
        _inputLabel = new XUI.Controls.XLabel();
        _input = new XUI.Controls.XTextBox();
        _onErrorLabel = new XUI.Controls.XLabel();
        _errTitle = new XUI.Controls.XTextBox();
        _errText = new XUI.Controls.XTextBox();
        _error = new XUI.Controls.XLabel();
        _clear = new XUI.Controls.XButton();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_allowLabel);
        _content.Controls.Add(_type);
        _content.Controls.Add(_dataLabel);
        _content.Controls.Add(_op);
        _content.Controls.Add(_l1);
        _content.Controls.Add(_v1);
        _content.Controls.Add(_l2);
        _content.Controls.Add(_v2);
        _content.Controls.Add(_blank);
        _content.Controls.Add(_drop);
        _content.Controls.Add(_inputLabel);
        _content.Controls.Add(_input);
        _content.Controls.Add(_onErrorLabel);
        _content.Controls.Add(_errTitle);
        _content.Controls.Add(_errText);
        _content.Controls.Add(_error);
        _content.Controls.Add(_clear);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _allowLabel
        // 
        _allowLabel.AutoSize = true;
        _allowLabel.Location = new Point(20, 21);
        _allowLabel.Name = "_allowLabel";
        _allowLabel.Style = XUI.Controls.LabelStyle.Muted;
        _allowLabel.Text = "Allow";
        // 
        // _type
        // 
        _type.DropDownStyle = ComboBoxStyle.DropDownList;
        _type.Location = new Point(130, 14);
        _type.Name = "_type";
        _type.Size = new Size(170, 32);
        _type.TabIndex = 1;
        _type.SelectedIndexChanged += Rule_SelectedIndexChanged;
        // 
        // _dataLabel
        // 
        _dataLabel.AutoSize = true;
        _dataLabel.Location = new Point(20, 61);
        _dataLabel.Name = "_dataLabel";
        _dataLabel.Style = XUI.Controls.LabelStyle.Muted;
        _dataLabel.Text = "Data";
        // 
        // _op
        // 
        _op.DropDownStyle = ComboBoxStyle.DropDownList;
        _op.Location = new Point(130, 54);
        _op.Name = "_op";
        _op.Size = new Size(170, 32);
        _op.TabIndex = 3;
        _op.SelectedIndexChanged += Rule_SelectedIndexChanged;
        // 
        // _l1
        // 
        _l1.AutoSize = true;
        _l1.Location = new Point(20, 101);
        _l1.Name = "_l1";
        _l1.Style = XUI.Controls.LabelStyle.Muted;
        _l1.Text = "Minimum";
        // 
        // _v1
        // 
        _v1.Location = new Point(130, 94);
        _v1.Name = "_v1";
        _v1.Size = new Size(330, 32);
        _v1.TabIndex = 5;
        // 
        // _l2
        // 
        _l2.AutoSize = true;
        _l2.Location = new Point(20, 141);
        _l2.Name = "_l2";
        _l2.Style = XUI.Controls.LabelStyle.Muted;
        _l2.Text = "Maximum";
        // 
        // _v2
        // 
        _v2.Location = new Point(130, 134);
        _v2.Name = "_v2";
        _v2.Size = new Size(330, 32);
        _v2.TabIndex = 7;
        // 
        // _blank
        // 
        _blank.Checked = true;
        _blank.Location = new Point(130, 174);
        _blank.Name = "_blank";
        _blank.Size = new Size(150, 26);
        _blank.TabIndex = 8;
        _blank.Text = "Ignore blank";
        // 
        // _drop
        // 
        _drop.Checked = true;
        _drop.Location = new Point(290, 174);
        _drop.Name = "_drop";
        _drop.Size = new Size(170, 26);
        _drop.TabIndex = 9;
        _drop.Text = "In-cell drop-down";
        // 
        // _inputLabel
        // 
        _inputLabel.AutoSize = true;
        _inputLabel.Location = new Point(20, 215);
        _inputLabel.Name = "_inputLabel";
        _inputLabel.Style = XUI.Controls.LabelStyle.Muted;
        _inputLabel.Text = "Input message";
        // 
        // _input
        // 
        _input.Location = new Point(130, 208);
        _input.Name = "_input";
        _input.PlaceholderText = "Shown when the cell is selected";
        _input.Size = new Size(330, 32);
        _input.TabIndex = 11;
        // 
        // _onErrorLabel
        // 
        _onErrorLabel.AutoSize = true;
        _onErrorLabel.Location = new Point(20, 255);
        _onErrorLabel.Name = "_onErrorLabel";
        _onErrorLabel.Style = XUI.Controls.LabelStyle.Muted;
        _onErrorLabel.Text = "On error";
        // 
        // _errTitle
        // 
        _errTitle.Location = new Point(130, 248);
        _errTitle.Name = "_errTitle";
        _errTitle.PlaceholderText = "Error title";
        _errTitle.Size = new Size(330, 32);
        _errTitle.TabIndex = 13;
        // 
        // _errText
        // 
        _errText.Location = new Point(130, 288);
        _errText.Name = "_errText";
        _errText.PlaceholderText = "Error message";
        _errText.Size = new Size(330, 32);
        _errText.TabIndex = 14;
        // 
        // _error
        // 
        _error.AutoSize = false;
        _error.Location = new Point(20, 328);
        _error.Name = "_error";
        _error.Size = new Size(440, 22);
        // 
        // _clear
        // 
        _clear.Location = new Point(20, 354);
        _clear.Name = "_clear";
        _clear.Size = new Size(90, 34);
        _clear.TabIndex = 16;
        _clear.Text = "Clear all";
        _clear.Click += ClearButton_Click;
        // 
        // _ok
        // 
        _ok.Location = new Point(272, 354);
        _ok.Name = "_ok";
        _ok.Size = new Size(90, 34);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 17;
        _ok.Text = "OK";
        _ok.Click += OkButton_Click;
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(370, 354);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(90, 34);
        _cancel.TabIndex = 18;
        _cancel.Text = "Cancel";
        // 
        // DataValidationForm
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(482, 438);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "DataValidationForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Data validation";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XLabel _allowLabel;
    private XUI.Controls.XComboBox _type;
    private XUI.Controls.XLabel _dataLabel;
    private XUI.Controls.XComboBox _op;
    private XUI.Controls.XLabel _l1;
    private XUI.Controls.XTextBox _v1;
    private XUI.Controls.XLabel _l2;
    private XUI.Controls.XTextBox _v2;
    private XUI.Controls.XCheckBox _blank;
    private XUI.Controls.XCheckBox _drop;
    private XUI.Controls.XLabel _inputLabel;
    private XUI.Controls.XTextBox _input;
    private XUI.Controls.XLabel _onErrorLabel;
    private XUI.Controls.XTextBox _errTitle;
    private XUI.Controls.XTextBox _errText;
    private XUI.Controls.XLabel _error;
    private XUI.Controls.XButton _clear;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
