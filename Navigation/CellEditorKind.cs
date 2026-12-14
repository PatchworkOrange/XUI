namespace XUI.Navigation;

/// <summary>
/// The editor a tree-list cell opens.
/// </summary>
public enum CellEditorKind
{
    /// <summary>
    /// From the value's type: check box for bool, date for DateTime, time for TimeSpan, color for Color, number for numbers, a menu for enums, a lookup when LookupItems / LookupDataSource is set, else text.
    /// </summary>
    Auto,
    TextBox,
    /// <summary>
    /// XNumericUpDown (spin buttons, wheel, drag).
    /// </summary>
    Number,
    /// <summary>
    /// XDatePicker with its calendar drop-down.
    /// </summary>
    Date,
    /// <summary>
    /// XTimePicker.
    /// </summary>
    Time,
    /// <summary>
    /// XColorPicker with its palette drop-down; the cell shows a swatch.
    /// </summary>
    Color,
    /// <summary>
    /// XLookupEdit over LookupItems or LookupDataSource.
    /// </summary>
    Lookup,
    /// <summary>
    /// A check box toggled by a click or Space.
    /// </summary>
    CheckBox,
}
