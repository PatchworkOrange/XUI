namespace XUI.Spreadsheet;

internal sealed class RangeValue(Workbook book, Worksheet sheet, CellRange range)
{
    public Worksheet Sheet { get; } = sheet;

    public CellRange Range { get; } = range;

    public int Rows => Range.Rows;

    public int Cols => Range.Cols;

    public object? Get(int r, int c)
    {
        return book.ValueOf(Sheet, Range.Top + r, Range.Left + c);
    }

    public object? First()
    {
        return Get(0, 0);
    }

    public IEnumerable<object?> Values()
    {
        if (Range.Count <= 4096)
        {
            foreach (CellAddress a in Range.Cells())
            {
                object? v = book.ValueOf(Sheet, a.Row, a.Col);
                if (v != null)
                {
                    yield return v;
                }
            }

            yield break;
        }

        foreach (CellAddress a2 in (from k in Sheet._cells.Keys.Where(Range.Contains)
                                    orderby k.Row, k.Col
                                    select k).ToList())
        {
            object? v2 = book.ValueOf(Sheet, a2.Row, a2.Col);
            if (v2 != null)
            {
                yield return v2;
            }
        }
    }

    public IEnumerable<(int R, int C, object? V)> All()
    {
        if (Range.Count > 200000)
        {
            foreach (CellAddress a in Sheet._cells.Keys.Where(Range.Contains).ToList())
            {
                yield return (R: a.Row - Range.Top, C: a.Col - Range.Left, V: book.ValueOf(Sheet, a.Row, a.Col));
            }

            yield break;
        }

        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                yield return (R: r, C: c, V: Get(r, c));
            }
        }
    }
}
