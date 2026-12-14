using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace XUI.Grid;

/// <summary>
/// Parses filter-row text into a predicate.
/// </summary>
internal sealed class GridFilter
{
    private string _op = "contains";
    private string _text = "";
    private object? _value;

    public static GridFilter Parse(string text, XGridColumn col)
    {
        var f = new GridFilter();
        text = text.Trim();
        foreach (var op in new[] { ">=", "<=", "<>", "!=", "=", ">", "<" })
        {
            if (text.StartsWith(op, StringComparison.Ordinal))
            {
                f._op = op == "!=" ? "<>" : op;
                text = text[op.Length..].Trim();
                break;
            }
        }

        f._text = text;
        var t = col.DataType is { } dt ? Nullable.GetUnderlyingType(dt) ?? dt : null;
        if (f._op != "contains" && t != null && t != typeof(string))
        {
            try
            {
                f._value = t.IsEnum
                    ? Enum.Parse(t, text, true)
                    : TypeDescriptor.GetConverter(t).ConvertFromString(null, CultureInfo.CurrentCulture, text);
            }
            catch (Exception ex) when (ex is FormatException or NotSupportedException or ArgumentException or InvalidCastException)
            {
                f._value = null;
            }
        }

        if (f._op == "contains" && t == typeof(bool))
        {
            f._op = "=";
            f._value = text.ToLowerInvariant() is "true" or "yes" or "1" or "y" or "x" or "✓";
        }

        return f;
    }

    public bool Match(object? value, XGridColumn col)
    {
        if (_text.Length == 0)
        {
            return true;
        }

        if (_op == "contains")
        {
            return col.FormatValue(value).Contains(_text, StringComparison.CurrentCultureIgnoreCase);
        }

        int cmp = _value != null
            ? XGrid.CompareValues(value, _value)
            : string.Compare(col.FormatValue(value), _text, StringComparison.CurrentCultureIgnoreCase);
        return _op switch
        {
            "=" => cmp == 0,
            "<>" => cmp != 0,
            ">" => cmp > 0,
            "<" => cmp < 0,
            ">=" => cmp >= 0,
            _ => cmp <= 0,
        };
    }
}
