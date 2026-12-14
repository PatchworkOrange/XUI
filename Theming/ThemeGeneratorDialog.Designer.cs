#nullable disable

namespace XUI.Theming;

partial class ThemeGeneratorDialog
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _nameLabel = new XUI.Controls.XLabel();
        _name = new XUI.Controls.XTextBox();
        _backLabel = new XUI.Controls.XLabel();
        _back = new XUI.Editors.XColorPicker();
        _accentLabel = new XUI.Controls.XLabel();
        _accent = new XUI.Editors.XColorPicker();
        _textLabel = new XUI.Controls.XLabel();
        _text = new XUI.Editors.XColorPicker();
        _accent2Label = new XUI.Controls.XLabel();
        _accent2 = new XUI.Editors.XColorPicker();
        _accentTitle = new XUI.Controls.XCheckBox();
        _derivedLabel = new XUI.Controls.XLabel();
        _preview = new XThemePreview();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_nameLabel);
        _content.Controls.Add(_name);
        _content.Controls.Add(_backLabel);
        _content.Controls.Add(_back);
        _content.Controls.Add(_accentLabel);
        _content.Controls.Add(_accent);
        _content.Controls.Add(_textLabel);
        _content.Controls.Add(_text);
        _content.Controls.Add(_accent2Label);
        _content.Controls.Add(_accent2);
        _content.Controls.Add(_accentTitle);
        _content.Controls.Add(_derivedLabel);
        _content.Controls.Add(_preview);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _nameLabel
        // 
        _nameLabel.AutoSize = true;
        _nameLabel.Location = new Point(16, 23);
        _nameLabel.Name = "_nameLabel";
        _nameLabel.Style = XUI.Controls.LabelStyle.Muted;
        _nameLabel.Text = "Name";
        // 
        // _name
        // 
        _name.Location = new Point(130, 16);
        _name.Name = "_name";
        _name.Size = new Size(190, 32);
        _name.TabIndex = 0;
        _name.Text = "My Theme";
        _name.TextChanged += Input_Changed;
        // 
        // _backLabel
        // 
        _backLabel.AutoSize = true;
        _backLabel.Location = new Point(16, 65);
        _backLabel.Name = "_backLabel";
        _backLabel.Style = XUI.Controls.LabelStyle.Muted;
        _backLabel.Text = "Background";
        // 
        // _back
        // 
        _back.Location = new Point(130, 58);
        _back.Name = "_back";
        _back.Size = new Size(190, 32);
        _back.TabIndex = 1;
        _back.ColorChanged += Input_Changed;
        // 
        // _accentLabel
        // 
        _accentLabel.AutoSize = true;
        _accentLabel.Location = new Point(16, 107);
        _accentLabel.Name = "_accentLabel";
        _accentLabel.Style = XUI.Controls.LabelStyle.Muted;
        _accentLabel.Text = "Accent";
        // 
        // _accent
        // 
        _accent.Location = new Point(130, 100);
        _accent.Name = "_accent";
        _accent.Size = new Size(190, 32);
        _accent.TabIndex = 2;
        _accent.ColorChanged += Input_Changed;
        // 
        // _textLabel
        // 
        _textLabel.AutoSize = true;
        _textLabel.Location = new Point(16, 149);
        _textLabel.Name = "_textLabel";
        _textLabel.Style = XUI.Controls.LabelStyle.Muted;
        _textLabel.Text = "Text (optional)";
        // 
        // _text
        // 
        _text.Location = new Point(130, 142);
        _text.Name = "_text";
        _text.Size = new Size(190, 32);
        _text.TabIndex = 3;
        _text.AllowEmpty = true;
        _text.ColorChanged += Input_Changed;
        // 
        // _accent2Label
        // 
        _accent2Label.AutoSize = true;
        _accent2Label.Location = new Point(16, 191);
        _accent2Label.Name = "_accent2Label";
        _accent2Label.Style = XUI.Controls.LabelStyle.Muted;
        _accent2Label.Text = "Accent 2 (gradient)";
        // 
        // _accent2
        // 
        _accent2.Location = new Point(130, 184);
        _accent2.Name = "_accent2";
        _accent2.Size = new Size(190, 32);
        _accent2.TabIndex = 4;
        _accent2.AllowEmpty = true;
        _accent2.ColorChanged += Input_Changed;
        // 
        // _accentTitle
        // 
        _accentTitle.AutoSize = true;
        _accentTitle.Location = new Point(130, 230);
        _accentTitle.Name = "_accentTitle";
        _accentTitle.TabIndex = 5;
        _accentTitle.Text = "Accent title bar";
        _accentTitle.CheckedChanged += Input_Changed;
        // 
        // _derivedLabel
        // 
        _derivedLabel.AutoSize = true;
        _derivedLabel.Location = new Point(16, 266);
        _derivedLabel.Name = "_derivedLabel";
        _derivedLabel.Style = XUI.Controls.LabelStyle.Muted;
        _derivedLabel.Text = "The rest is derived and contrast-checked.";
        // 
        // _preview
        // 
        _preview.Location = new Point(340, 16);
        _preview.Name = "_preview";
        _preview.Size = new Size(464, 350);
        _preview.TabIndex = 6;
        // 
        // _ok
        // 
        _ok.Location = new Point(600, 382);
        _ok.Name = "_ok";
        _ok.Size = new Size(96, 34);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 7;
        _ok.Text = "Create";
        _ok.Click += CreateButton_Click;
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(708, 382);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(96, 34);
        _cancel.TabIndex = 8;
        _cancel.Text = "Cancel";
        // 
        // ThemeGeneratorDialog
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(822, 464);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "ThemeGeneratorDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "New theme from colors";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XLabel _nameLabel;
    private XUI.Controls.XTextBox _name;
    private XUI.Controls.XLabel _backLabel;
    private XUI.Editors.XColorPicker _back;
    private XUI.Controls.XLabel _accentLabel;
    private XUI.Editors.XColorPicker _accent;
    private XUI.Controls.XLabel _textLabel;
    private XUI.Editors.XColorPicker _text;
    private XUI.Controls.XLabel _accent2Label;
    private XUI.Editors.XColorPicker _accent2;
    private XUI.Controls.XCheckBox _accentTitle;
    private XUI.Controls.XLabel _derivedLabel;
    private XThemePreview _preview;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
