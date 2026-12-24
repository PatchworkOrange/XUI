using System.Collections.Specialized;
using System.ComponentModel;
using XUI.Controls;
using XUI.Design;

namespace XUI.Ribbon;

[ToolboxItem(false)]
[DesignTimeVisible(true)]
[DefaultEvent("SelectedIndexChanged")]
[DefaultProperty("Items")]
[Designer("XUI.Design.XComponentSmartTagDesigner, XUI")]
[SmartTag("Text", "Items", "DropDownStyle", "Value", "EditWidth", "ShowCaption")]
public class XRibbonComboBox : XRibbonEditItem
{
    private readonly StringCollection _items = new StringCollection();

    private ComboBoxStyle _style = ComboBoxStyle.DropDownList;

    private string _value = "";

    private bool _syncing;

    [Category("Data")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [MergableProperty(false)]
    [Localizable(true)]
    [Editor("System.Windows.Forms.Design.StringCollectionEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    public StringCollection Items => _items;

    [Category("Behavior")]
    [DefaultValue(ComboBoxStyle.DropDownList)]
    [Description("DropDownList picks from the list; DropDown also lets you type (a font size, say).")]
    public ComboBoxStyle DropDownStyle
    {
        get
        {
            return _style;
        }
        set
        {
            _style = ((value == ComboBoxStyle.Simple) ? ComboBoxStyle.DropDown : value);
            if (_editor is XComboBox xComboBox)
            {
                xComboBox.DropDownStyle = _style;
            }
        }
    }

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

            if (_value == value)
            {
                return;
            }

            _value = value;
            if (_editor is XComboBox xComboBox && !_syncing)
            {
                _syncing = true;
                int num = _items.IndexOf(value);
                if (num >= 0)
                {
                    xComboBox.SelectedIndex = num;
                }
                else if (_style == ComboBoxStyle.DropDown)
                {
                    xComboBox.Text = value;
                }

                _syncing = false;
            }

            ChangedPublic();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get
        {
            return _items.IndexOf(_value);
        }
        set
        {
            Value = ((value >= 0 && value < _items.Count) ? _items[value] ?? "" : "");
        }
    }

    public override string DisplayValue => _value;

    public event EventHandler? SelectedIndexChanged;

    public void SetItems(IEnumerable<string> items)
    {
        _items.Clear();
        foreach (string item in items)
        {
            _items.Add(item);
        }

        if (_editor is XComboBox cb)
        {
            Fill(cb);
        }
    }

    private void Fill(XComboBox cb)
    {
        _syncing = true;
        cb.BeginUpdate();
        try
        {
            cb.Items.Clear();
            foreach (string? item in _items)
            {
                cb.Items.Add(item ?? string.Empty);
            }

            int index = _items.IndexOf(_value);
            if (index >= 0)
            {
                cb.SelectedIndex = index;
            }
            else if (_style == ComboBoxStyle.DropDown)
            {
                cb.Text = _value;
            }
        }
        finally
        {
            _syncing = false;
            cb.EndUpdate();
        }
    }

    internal override Control CreateEditor()
    {
        XComboBox cb = new XComboBox
        {
            DropDownStyle = _style
        };
        Fill(cb);
        cb.HandleCreated += (object? _, EventArgs _) =>
        {
            cb.BeginInvoke(() =>
            {
                if (cb.DropDownStyle == ComboBoxStyle.DropDown && !cb.Focused)
                {
                    cb.SelectionLength = 0;
                }
            });
        };
        cb.SelectedIndexChanged += (object? _, EventArgs _) =>
        {
            if (!_syncing && cb.SelectedIndex >= 0)
            {
                _syncing = true;
                _value = cb.Items[cb.SelectedIndex]?.ToString() ?? "";
                _syncing = false;
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                RaiseValueChanged();
            }
        };
        cb.TextChanged += (object? _, EventArgs _) =>
        {
            if (!_syncing && _style == ComboBoxStyle.DropDown && !(cb.Text == _value))
            {
                _value = cb.Text;
                RaiseValueChanged();
            }
        };
        return cb;
    }
}
