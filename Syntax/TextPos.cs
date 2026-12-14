namespace XUI.Syntax;

public readonly record struct TextPos(int Line, int Col) : IComparable<TextPos>
{
    public int CompareTo(TextPos o)
    {
        return (Line != o.Line) ? Line.CompareTo(o.Line) : Col.CompareTo(o.Col);
    }

    public static bool operator <(TextPos a, TextPos b)
    {
        return a.CompareTo(b) < 0;
    }

    public static bool operator >(TextPos a, TextPos b)
    {
        return a.CompareTo(b) > 0;
    }

    public static bool operator <=(TextPos a, TextPos b)
    {
        return a.CompareTo(b) <= 0;
    }

    public static bool operator >=(TextPos a, TextPos b)
    {
        return a.CompareTo(b) >= 0;
    }

    public static TextPos Min(TextPos a, TextPos b)
    {
        return (a <= b) ? a : b;
    }

    public static TextPos Max(TextPos a, TextPos b)
    {
        return (a >= b) ? a : b;
    }

    public override string ToString()
    {
        return $"Ln {Line + 1}, Col {Col + 1}";
    }
}
