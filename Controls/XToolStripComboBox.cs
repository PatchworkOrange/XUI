using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing.Design;
using System.Windows.Forms.Design;

namespace XUI.Controls;

[ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.All), Description("Themed combo box for menus, tool bars and status bars.")]
public class XToolStripComboBox : XToolStripHost<XComboBox>
{
    protected override string[] SmartTagProperties => ["Items", "DropDownStyle", "Text", "Width"];

    public XToolStripComboBox()
    {
        HostedControl.SelectedIndexChanged += (_, _) => SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? SelectedIndexChanged;

    public XComboBox ComboBox => HostedControl;

    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content), Localizable(true)]
    [Editor("System.Windows.Forms.Design.ListControlStringCollectionEditor, System.Design, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", typeof(UITypeEditor))]
    public ComboBox.ObjectCollection Items => HostedControl.Items;

    [Category("Behavior"), DefaultValue(ComboBoxStyle.DropDown)]
    public ComboBoxStyle DropDownStyle
    {
        get => HostedControl.DropDownStyle;
        set => HostedControl.DropDownStyle = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => HostedControl.SelectedIndex;
        set => HostedControl.SelectedIndex = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedItem
    {
        get => HostedControl.SelectedItem;
        set => HostedControl.SelectedItem = value;
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    [AllowNull]
    public override string Text
    {
        get => HostedControl.Text;
        set => HostedControl.Text = value ?? "";
    }
}
