using System.Globalization;

namespace XUI.Pivot;

internal static class PivotMath
{
    public static double? ToDouble(object? v) => v switch
    {
        null => null,
        double d => d,
        float f => f,
        decimal m => (double)m,
        int i => i,
        long l => l,
        short s => s,
        byte b => b,
        uint ui => ui,
        ulong ul => ul,
        ushort us => us,
        sbyte sb => sb,
        bool bo => bo ? 1 : 0,
        TimeSpan ts => ts.TotalHours,
        _ => null,
    };

    /// <summary>
    /// Numbers numerically, dates by time, text by culture ignoring case; blanks last.
    /// </summary>
    public static int Compare(object? a, object? b)
    {
        if (a == null)
        {
            return b == null ? 0 : 1;
        }

        if (b == null)
        {
            return -1;
        }

        if (ToDouble(a) is double x && ToDouble(b) is double y && a is not bool)
        {
            return x.CompareTo(y);
        }

        if (a is DateTime da && b is DateTime db)
        {
            return da.CompareTo(db);
        }

        if (a is string sa && b is string sb)
        {
            return string.Compare(sa, sb, StringComparison.CurrentCultureIgnoreCase);
        }

        if (a is IComparable ca && a.GetType() == b.GetType())
        {
            return ca.CompareTo(b);
        }

        return string.Compare(
            Convert.ToString(a, CultureInfo.CurrentCulture),
            Convert.ToString(b, CultureInfo.CurrentCulture),
            StringComparison.CurrentCultureIgnoreCase);
    }
}
