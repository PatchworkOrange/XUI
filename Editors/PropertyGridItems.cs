using System.Collections;
using System.ComponentModel;
using System.Drawing.Design;
using System.Globalization;
using System.Windows.Forms.Design;

namespace XUI.Editors;

/// <summary>
/// One property row of <see cref="XPropertyGrid"/>. Top-level items edit the selected objects; child items
/// (expandable values such as Size, Font, Padding or ExpandableObjectConverter types) edit their parent's value,
/// rebuilding immutable value types through the TypeConverter.
/// </summary>
public sealed partial class PropertyGridEntry
{
    private List<PropertyGridEntry>? _children;

    internal PropertyGridEntry(XPropertyGrid grid, PropertyDescriptor descriptor, PropertyGridEntry? parent, object[] owners)
    {
        Grid = grid;
        Descriptor = descriptor;
        Parent = parent;
        Owners = owners;
    }

    internal XPropertyGrid Grid
 { get; }

    public PropertyDescriptor Descriptor
 { get; }

    public PropertyGridEntry? Parent
 { get; }

    /// <summary>
    /// The objects this row reads from: the selected objects, or the parent's value.
    /// </summary>
    internal object[] Owners
 { get; private set; }

    public string Name => Descriptor.Name;
    public string Label => Descriptor.DisplayName;
    public string Category => string.IsNullOrEmpty(Descriptor.Category) ? "Misc" : Descriptor.Category;
    public string Description => Descriptor.Description ?? "";
    public int Level => Parent == null ? 0 : Parent.Level + 1;

    public bool IsExpanded
 { get; set; }

    public Type PropertyType => Descriptor.PropertyType;

    public bool IsReadOnly
    {
        get
        {
            if (Descriptor.IsReadOnly)
            {
                // immutable values (Font, Size...) are edited by rebuilding the parent through its converter
                if (Parent == null || Parent.IsReadOnly)
                {
                    return true;
                }

                try
                {
                    if (!Parent.Converter.GetCreateInstanceSupported(Parent.Context))
                    {
                        return true;
                    }
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    return true;
                }
            }

            // a child of a value type is written back through its parent, so a read-only parent locks it
            for (var p = Parent; p != null; p = p.Parent)
            {
                if (p.Descriptor.IsReadOnly && p.PropertyType.IsValueType)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public TypeConverter Converter => Descriptor.Converter ?? TypeDescriptor.GetConverter(PropertyType);

    public UITypeEditor? Editor => Descriptor.GetEditor(typeof(UITypeEditor)) as UITypeEditor;

    internal EntryContext Context => new(this);

    /// <summary>
    /// True when every owner has the same value.
    /// </summary>
    public bool HasCommonValue
    {
        get
        {
            if (Owners.Length <= 1)
            {
                return true;
            }

            var first = Read(Owners[0]);
            return Owners.Skip(1).All(o => Equals(Read(o), first));
        }
    }

    private object? Read(object owner)
    {
        try
        {
            return Descriptor.GetValue(owner);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return null;
        }
    }

    public object? Value => Owners.Length == 0 ? null : Read(Owners[0]);

    /// <summary>
    /// Display text (via the TypeConverter), empty when multiple owners disagree.
    /// </summary>
    public string ValueText
    {
        get
        {
            if (!HasCommonValue)
            {
                return "";
            }

            var v = Value;
            if (Descriptor.Attributes[typeof(PasswordPropertyTextAttribute)] is PasswordPropertyTextAttribute { Password: true }
                && v is string s)
            {
                return new string('●', s.Length);
            }

            try
            {
                return Converter.ConvertToString(Context, CultureInfo.CurrentCulture, v) ?? "";
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return v?.ToString() ?? "";
            }
        }
    }

    /// <summary>
    /// Values differ from the default (shown bold, like Visual Studio).
    /// </summary>
    public bool IsModified
    {
        get
        {
            try
            {
                return Owners.Any(o => Descriptor.ShouldSerializeValue(o));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return false;
            }
        }
    }

    public bool CanReset
    {
        get
        {
            if (IsReadOnly)
            {
                return false;
            }

            try
            {
                return Owners.Any(o => Descriptor.CanResetValue(o));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return false;
            }
        }
    }

    public bool IsExpandable
    {
        get
        {
            if (!HasCommonValue || Value == null)
            {
                return false;
            }

            try
            {
                return Converter.GetPropertiesSupported(Context);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Standard values offered by the converter (enums, booleans, known values).
    /// </summary>
    public IReadOnlyList<object?>? StandardValues
    {
        get
        {
            try
            {
                if (!Converter.GetStandardValuesSupported(Context))
                {
                    return null;
                }

                var list = Converter.GetStandardValues(Context);
                return list?.Cast<object?>().ToList();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return null;
            }
        }
    }

    public bool StandardValuesExclusive
    {
        get
        {
            try
            {
                return Converter.GetStandardValuesExclusive(Context);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return false;
            }
        }
    }

    public bool IsFlagsEnum => PropertyType.IsEnum && PropertyType.IsDefined(typeof(FlagsAttribute), false);

    public bool CanEditAsText
    {
        get
        {
            if (IsReadOnly)
            {
                return false;
            }

            if (PropertyType == typeof(string))
            {
                return true;
            }

            try
            {
                return Converter.CanConvertFrom(Context, typeof(string));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return false;
            }
        }
    }

    public IReadOnlyList<PropertyGridEntry> Children
    {
        get
        {
            if (_children != null)
            {
                return _children;
            }

            _children = [];
            var v = Value;
            if (v == null || !IsExpandable)
            {
                return _children;
            }

            try
            {
                var props = Converter.GetProperties(Context, v, [BrowsableAttribute.Yes]);
                if (props == null)
                {
                    return _children;
                }

                foreach (PropertyDescriptor pd in props)
                {
                    _children.Add(new PropertyGridEntry(Grid, pd, this, [v]));
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
            }

            return _children;
        }
    }

    /// <summary>
    /// Re-reads the owner chain (after an edit the parent's value may be a new instance).
    /// </summary>
    internal void Refresh()
    {
        if (Parent != null && Parent.Value is { } pv)
        {
            Owners = [pv];
        }

        if (_children != null)
        {
            var v = Value;
            if (v == null || !IsExpandable)
            {
                _children = null;
            }
            else
            {
                foreach (var c in _children)
                {
                    c.Refresh();
                }
            }
        }
    }

    /// <summary>
    /// Parses text with the TypeConverter and sets it.
    /// </summary>
    public void SetValueFromText(string text)
    {
        object? value = PropertyType == typeof(string) ? text : Converter.ConvertFromString(Context, CultureInfo.CurrentCulture, text);
        SetValue(value);
    }

    /// <summary>
    /// Sets the value on every owner (child rows rebuild their parent value).
    /// </summary>
    public void SetValue(object? value)
    {
        if (IsReadOnly)
        {
            return;
        }

        var old = Value;
        if (Parent == null)
        {
            foreach (var o in Owners)
            {
                Descriptor.SetValue(o, value);
            }
        }
        else
        {
            var parentValue = Parent.Value;
            if (parentValue == null)
            {
                return;
            }

            var conv = Parent.Converter;
            if (conv.GetCreateInstanceSupported(Parent.Context))
            {
                // immutable / value types: build a new parent from all child values
                var dict = new Hashtable();
                foreach (var c in Parent.Children)
                {
                    dict[c.Name] = c == this ? value : c.Value;
                }

                var created = conv.CreateInstance(Parent.Context, dict);
                Parent.SetValue(created);
            }
            else
            {
                Descriptor.SetValue(parentValue, value);
                if (parentValue.GetType().IsValueType)
                {
                    Parent.SetValue(parentValue);
                }
                else
                {
                    Parent.NotifyChildChanged();
                }
            }
        }

        Grid.OnEntryValueChanged(this, old);
    }

    /// <summary>
    /// A child of a reference-type value changed in place: re-set the value so components notice.
    /// </summary>
    private void NotifyChildChanged()
    {
        if (Parent == null && !IsReadOnly && Value is { } v)
        {
            try
            {
                foreach (var o in Owners)
                {
                    Descriptor.SetValue(o, v);
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
            }
        }
    }

    public void ResetValue()
    {
        if (!CanReset)
        {
            return;
        }

        var old = Value;
        if (Parent == null)
        {
            foreach (var o in Owners)
            {
                if (Descriptor.CanResetValue(o))
                {
                    Descriptor.ResetValue(o);
                }
            }
        }
        else
        {
            // children of value types: reset means the child's default (via DefaultValue)
            if (Descriptor.Attributes[typeof(DefaultValueAttribute)] is DefaultValueAttribute d)
            {
                SetValue(d.Value);
            }
            else
            {
                foreach (var o in Owners)
                {
                    if (Descriptor.CanResetValue(o))
                    {
                        Descriptor.ResetValue(o);
                    }
                }
            }
        }

        Grid.OnEntryValueChanged(this, old);
    }

    public override string ToString() => $"{Label} = {ValueText}";
}
