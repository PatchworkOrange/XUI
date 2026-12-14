using System.ComponentModel;
using XUI.Controls;
using XUI.Design;

namespace XUI.Ribbon;

[ToolboxItem(false)]
[DesignTimeVisible(true)]
[DefaultEvent("ValueCommitted")]
[DefaultProperty("Value")]
[Designer(typeof(XComponentSmartTagDesigner))]
[SmartTag(new string[] { "Text", "Value", "PlaceholderText", "EditWidth", "ShowCaption" })]
public class XRibbonTextBox : XRibbonEditItem
{
    private string _value = "";

    private string _placeholder = "";

    private bool _syncing;

    [Category("Data")]
    [DefaultValue("")]
    [Localizable(true)]
    public string Value
    {
        get
        {
            return _value;
        }
        set
        {
            if (value == null)
            {
                value = "";
            }

            if (!(_value == value))
            {
                _value = value;
                if (_editor is XTextBox xTextBox && !_syncing)
                {
                    xTextBox.Text = value;
                }

                ChangedPublic();
            }
        }
    }

    [Category("Appearance")]
    [DefaultValue("")]
    [Localizable(true)]
    public string PlaceholderText
    {
        get
        {
            return _placeholder;
        }
        set
        {
            _placeholder = value ?? "";
            if (_editor is XTextBox xTextBox)
            {
                xTextBox.PlaceholderText = _placeholder;
            }

            ChangedPublic();
        }
    }

    public override string DisplayValue => _value;

    public event EventHandler? ValueCommitted;

    internal override Control CreateEditor()
    {
        XTextBox tb = new XTextBox
        {
            Text = _value,
            PlaceholderText = _placeholder
        };
        tb.TextChanged += (object? _, EventArgs _) =>
        {
            if (!(tb.Text == _value))
            {
                _syncing = true;
                _value = tb.Text;
                _syncing = false;
                RaiseValueChanged();
            }
        };
        tb.KeyDown += (object? _, KeyEventArgs e) =>
        {
            if (e.KeyCode == Keys.Return)
            {
                e.SuppressKeyPress = true;
                ValueCommitted?.Invoke(this, EventArgs.Empty);
            }
        };
        return tb;
    }
}
