#nullable disable

namespace XUI.Pdf;

partial class PdfSignatureDialog
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _draw = new XUI.Controls.XButton();
        _type = new XUI.Controls.XButton();
        _image = new XUI.Controls.XButton();
        _black = new XUI.Controls.XButton();
        _blue = new XUI.Controls.XButton();
        _pad = new PdfSignaturePad();
        _name = new XUI.Controls.XTextBox();
        _font = new XUI.Controls.XComboBox();
        _open = new XUI.Controls.XButton();
        _whiteOut = new XUI.Controls.XCheckBox();
        _clear = new XUI.Controls.XButton();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_draw);
        _content.Controls.Add(_type);
        _content.Controls.Add(_image);
        _content.Controls.Add(_black);
        _content.Controls.Add(_blue);
        _content.Controls.Add(_pad);
        _content.Controls.Add(_name);
        _content.Controls.Add(_font);
        _content.Controls.Add(_open);
        _content.Controls.Add(_whiteOut);
        _content.Controls.Add(_clear);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _draw
        // 
        _draw.Checked = true;
        _draw.Glyph = "EE56";
        _draw.IsToggle = true;
        _draw.Location = new Point(16, 16);
        _draw.Name = "_draw";
        _draw.Size = new Size(100, 34);
        _draw.TabIndex = 0;
        _draw.Text = "Draw";
        _draw.Click += DrawButton_Click;
        // 
        // _type
        // 
        _type.Glyph = "E8D2";
        _type.IsToggle = true;
        _type.Location = new Point(122, 16);
        _type.Name = "_type";
        _type.Size = new Size(100, 34);
        _type.TabIndex = 1;
        _type.Text = "Type";
        _type.Click += TypeButton_Click;
        // 
        // _image
        // 
        _image.Glyph = "E91B";
        _image.IsToggle = true;
        _image.Location = new Point(228, 16);
        _image.Name = "_image";
        _image.Size = new Size(100, 34);
        _image.TabIndex = 2;
        _image.Text = "Image";
        _image.Click += ImageButton_Click;
        // 
        // _black
        // 
        _black.Checked = true;
        _black.IsToggle = true;
        _black.Location = new Point(378, 16);
        _black.Name = "_black";
        _black.Size = new Size(80, 34);
        _black.TabIndex = 3;
        _black.Text = "Black";
        _black.Click += BlackButton_Click;
        // 
        // _blue
        // 
        _blue.IsToggle = true;
        _blue.Location = new Point(464, 16);
        _blue.Name = "_blue";
        _blue.Size = new Size(80, 34);
        _blue.TabIndex = 4;
        _blue.Text = "Blue";
        _blue.Click += BlueButton_Click;
        // 
        // _pad
        // 
        _pad.Location = new Point(16, 62);
        _pad.Name = "_pad";
        _pad.Size = new Size(528, 220);
        _pad.TabIndex = 5;
        // 
        // _name
        // 
        _name.Location = new Point(16, 62);
        _name.Name = "_name";
        _name.PlaceholderText = "Your name";
        _name.Size = new Size(328, 34);
        _name.TabIndex = 6;
        _name.TextChanged += Preview_Changed;
        // 
        // _font
        // 
        _font.DropDownStyle = ComboBoxStyle.DropDownList;
        _font.Location = new Point(354, 63);
        _font.Name = "_font";
        _font.Size = new Size(190, 32);
        _font.TabIndex = 7;
        _font.SelectedIndexChanged += Preview_Changed;
        // 
        // _open
        // 
        _open.Glyph = "OpenFile";
        _open.Location = new Point(16, 62);
        _open.Name = "_open";
        _open.Size = new Size(150, 34);
        _open.TabIndex = 8;
        _open.Text = "Open picture…";
        _open.Click += OpenButton_Click;
        // 
        // _whiteOut
        // 
        _whiteOut.AutoSize = true;
        _whiteOut.Checked = true;
        _whiteOut.Location = new Point(178, 69);
        _whiteOut.Name = "_whiteOut";
        _whiteOut.TabIndex = 9;
        _whiteOut.Text = "Remove white background";
        _whiteOut.CheckedChanged += Preview_Changed;
        // 
        // _clear
        // 
        _clear.Location = new Point(16, 294);
        _clear.Name = "_clear";
        _clear.Size = new Size(90, 34);
        _clear.Style = XUI.Controls.ButtonStyle.Subtle;
        _clear.TabIndex = 10;
        _clear.Text = "Clear";
        _clear.Click += ClearButton_Click;
        // 
        // _ok
        // 
        _ok.Location = new Point(296, 294);
        _ok.Name = "_ok";
        _ok.Size = new Size(140, 34);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 11;
        _ok.Text = "Use signature";
        _ok.Click += OkButton_Click;
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(444, 294);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(100, 34);
        _cancel.TabIndex = 12;
        _cancel.Text = "Cancel";
        // 
        // PdfSignatureDialog
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(562, 378);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "PdfSignatureDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Signature";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XButton _draw;
    private XUI.Controls.XButton _type;
    private XUI.Controls.XButton _image;
    private XUI.Controls.XButton _black;
    private XUI.Controls.XButton _blue;
    private PdfSignaturePad _pad;
    private XUI.Controls.XTextBox _name;
    private XUI.Controls.XComboBox _font;
    private XUI.Controls.XButton _open;
    private XUI.Controls.XCheckBox _whiteOut;
    private XUI.Controls.XButton _clear;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
