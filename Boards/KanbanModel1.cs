using System.ComponentModel;
using System.Globalization;

namespace XUI.Boards;

public partial class KanbanCard
{
    private Dictionary<string, object?> _fields = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The data row this card shows when the board is bound (<see cref="XKanban.DataSource"/>).
    /// </summary>
    [Browsable(false)]
    public object? DataItem
 { get; internal set; }

    /// <summary>
    /// When the card was created (the start of its age and of its first column's time).
    /// </summary>
    [Browsable(false)]
    public DateTime Created { get; set; } = DateTime.Now;

    /// <summary>
    /// Extra values shown by the card template's <see cref="XKanban.CardFields"/> ("Estimate", "Customer"…).
    /// </summary>
    [Browsable(false)]
    public IReadOnlyDictionary<string, object?> Fields => _fields;

    public object? GetField(string name) => _fields.GetValueOrDefault(name);

    public void SetField(string name, object? value)
    {
        if (value == null || value is DBNull)
        {
            _fields.Remove(name);
        }
        else
        {
            _fields[name] = value;
        }

        Changed();
    }

    internal void SetFieldSilently(string name, object? value)
    {
        if (value == null || value is DBNull)
        {
            _fields.Remove(name);
        }
        else
        {
            _fields[name] = value;
        }
    }

    /// <summary>
    /// A field as display text (dates short, numbers in the current culture).
    /// </summary>
    public string FieldText(string name, string format = "")
    {
        var v = GetField(name);
        return v switch
        {
            null => string.Empty,
            IFormattable f when format.Length > 0 => f.ToString(format, CultureInfo.CurrentCulture),

            DateTime d => d.TimeOfDay == TimeSpan.Zero
            ? d.ToString("d", CultureInfo.CurrentCulture)
            : d.ToString("g", CultureInfo.CurrentCulture),

            IFormattable f => f.ToString(null, CultureInfo.CurrentCulture),
            _ => v.ToString() ?? string.Empty,
        };
    }
}
