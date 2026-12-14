#nullable disable

namespace XUI.Layout;

partial class LayoutCustomizationForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _list = new LayoutElementList();
        _buttons = new FlowLayoutPanel();
        _undo = new XUI.Controls.XButton();
        _redo = new XUI.Controls.XButton();
        _reset = new XUI.Controls.XButton();
        _save = new XUI.Controls.XButton();
        _load = new XUI.Controls.XButton();
        _done = new XUI.Controls.XButton();
        _content.SuspendLayout();
        _buttons.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_list);
        _content.Controls.Add(_buttons);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _list
        // 
        _list.Dock = DockStyle.Fill;
        _list.Name = "_list";
        _list.TabIndex = 0;
        // 
        // _buttons
        // 
        _buttons.BackColor = Color.Transparent;
        _buttons.Controls.Add(_done);
        _buttons.Controls.Add(_load);
        _buttons.Controls.Add(_redo);
        _buttons.Controls.Add(_reset);
        _buttons.Controls.Add(_save);
        _buttons.Controls.Add(_undo);
        _buttons.Dock = DockStyle.Bottom;
        _buttons.Location = new Point(0, 372);
        _buttons.Name = "_buttons";
        _buttons.Padding = new Padding(8, 6, 8, 6);
        _buttons.Size = new Size(280, 88);
        _buttons.TabIndex = 1;
        // 
        // _undo
        // 
        _undo.AutoSize = false;
        _undo.Margin = new Padding(0, 0, 6, 6);
        _undo.Name = "_undo";
        _undo.Size = new Size(80, 32);
        _undo.Style = XUI.Controls.ButtonStyle.Subtle;
        _undo.TabIndex = 2;
        _undo.Text = "Undo";
        _undo.Click += UndoButton_Click;
        // 
        // _redo
        // 
        _redo.AutoSize = false;
        _redo.Margin = new Padding(0, 0, 6, 6);
        _redo.Name = "_redo";
        _redo.Size = new Size(80, 32);
        _redo.Style = XUI.Controls.ButtonStyle.Subtle;
        _redo.TabIndex = 3;
        _redo.Text = "Redo";
        _redo.Click += RedoButton_Click;
        // 
        // _reset
        // 
        _reset.AutoSize = false;
        _reset.Margin = new Padding(0, 0, 6, 6);
        _reset.Name = "_reset";
        _reset.Size = new Size(80, 32);
        _reset.Style = XUI.Controls.ButtonStyle.Subtle;
        _reset.TabIndex = 4;
        _reset.Text = "Reset";
        _reset.Click += ResetButton_Click;
        // 
        // _save
        // 
        _save.AutoSize = false;
        _save.Margin = new Padding(0, 0, 6, 6);
        _save.Name = "_save";
        _save.Size = new Size(80, 32);
        _save.Style = XUI.Controls.ButtonStyle.Subtle;
        _save.TabIndex = 5;
        _save.Text = "Save…";
        _save.Click += SaveButton_Click;
        // 
        // _load
        // 
        _load.AutoSize = false;
        _load.Margin = new Padding(0, 0, 6, 6);
        _load.Name = "_load";
        _load.Size = new Size(80, 32);
        _load.Style = XUI.Controls.ButtonStyle.Subtle;
        _load.TabIndex = 6;
        _load.Text = "Load…";
        _load.Click += LoadButton_Click;
        // 
        // _done
        // 
        _done.AutoSize = false;
        _done.Margin = new Padding(0, 0, 6, 6);
        _done.Name = "_done";
        _done.Size = new Size(80, 32);
        _done.Style = XUI.Controls.ButtonStyle.Primary;
        _done.TabIndex = 7;
        _done.Text = "Done";
        _done.Click += DoneButton_Click;
        // 
        // LayoutCustomizationForm
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(282, 494);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "LayoutCustomizationForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.WindowsDefaultLocation;
        Text = "Customize layout";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        _buttons.ResumeLayout(false);
        _buttons.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private LayoutElementList _list;
    private FlowLayoutPanel _buttons;
    private XUI.Controls.XButton _undo;
    private XUI.Controls.XButton _redo;
    private XUI.Controls.XButton _reset;
    private XUI.Controls.XButton _save;
    private XUI.Controls.XButton _load;
    private XUI.Controls.XButton _done;
}
