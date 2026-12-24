namespace XUI.Spreadsheet;

public readonly record struct CellRange(int Top, int Left, int Bottom, int Right)
{
    public int Rows => Bottom - Top + 1;

    public int Cols => Right - Left + 1;

    public long Count => (long)Rows * (long)Cols;

    public CellAddress TopLeft => new CellAddress(Top, Left);

    public bool IsSingle => Top == Bottom && Left == Right;

    public CellRange(CellAddress a, CellAddress b)
        : this(Math.Min(a.Row, b.Row), Math.Min(a.Col, b.Col), Math.Max(a.Row, b.Row), Math.Max(a.Col, b.Col))
    {
    }

    public static CellRange Of(CellAddress a)
    {
        return new CellRange(a.Row, a.Col, a.Row, a.Col);
    }

    public bool Contains(CellAddress a)
    {
        return a.Row >= Top && a.Row <= Bottom && a.Col >= Left && a.Col <= Right;
    }

    public IEnumerable<CellAddress> Cells()
    {
        for (int r = Top; r <= Bottom; r++)
        {
            for (int c = Left; c <= Right; c++)
            {
                yield return new CellAddress(r, c);
            }
        }
    }

    public override string ToString()
    {
        return IsSingle ? TopLeft.ToString() : $"{TopLeft}:{new CellAddress(Bottom, Right)}";
    }

    public static bool TryParse(string s, out CellRange r)
    {
        r = default;
        string[] array = s.Split(':');
        if (array.Length == 1 && CellAddress.TryParse(array[0], out var a))
        {
            r = Of(a);
            return true;
        }

        if (array.Length == 2 && CellAddress.TryParse(array[0], out var a2) && CellAddress.TryParse(array[1], out var a3))
        {
            r = new CellRange(a2, a3);
            return true;
        }

        return false;
    }
}
