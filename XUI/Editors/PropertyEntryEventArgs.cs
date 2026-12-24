namespace XUI.Editors;

public class PropertyEntryEventArgs(PropertyGridEntry entry, object? oldValue) : EventArgs
{
    public PropertyGridEntry Entry { get; } = entry;
    public object? OldValue { get; } = oldValue;
    public object? NewValue => Entry.Value;
}
