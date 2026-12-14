using System.Collections;

namespace XUI.Pivot;

/// <summary>
/// The computed pivot: row and column value trees and an accumulator for every (row value, column value) pair,
/// subtotals and grand totals included, so any cell is one dictionary lookup.
/// </summary>
public sealed class PivotResult
{
    private readonly Dictionary<long, PivotAccumulator[]> _cells = [];
    internal readonly IList _source;

    internal PivotResult(IList source, List<PivotField> rows, List<PivotField> cols, List<PivotField> data)
    {
        _source = source;
        RowFields = rows;
        ColumnFields = cols;
        DataFields = data;
        RowRoot = new PivotNode(null, null, null, 0);
        ColumnRoot = new PivotNode(null, null, null, 0);
    }

    public PivotNode RowRoot
 { get; }

    public PivotNode ColumnRoot
 { get; }

    public IReadOnlyList<PivotField> RowFields
 { get; }

    public IReadOnlyList<PivotField> ColumnFields
 { get; }

    public IReadOnlyList<PivotField> DataFields
 { get; }

    /// <summary>
    /// Source rows that passed the filters.
    /// </summary>
    public int RowCount
 { get; internal set; }

    private static long Key(PivotNode r, PivotNode c) => ((long)r.Id << 32) | (uint)c.Id;

    /// <summary>
    /// The summary of one data field for a row value and a column value (roots = totals).
    /// </summary>
    public double? GetValue(PivotNode row, PivotNode col, int dataIndex)
    {
        if (dataIndex < 0 || dataIndex >= DataFields.Count)
        {
            return null;
        }

        return _cells.TryGetValue(Key(row, col), out var a) ? a[dataIndex].Result(DataFields[dataIndex].SummaryType) : null;
    }

    /// <summary>
    /// The source rows behind a cell.
    /// </summary>
    public List<object> GetRows(PivotNode row, PivotNode col)
    {
        IEnumerable<int> idx = row.IsRoot && col.IsRoot
            ? RowRoot._rows
            : row.IsRoot ? col._rows : col.IsRoot ? row._rows : row._rows.Intersect(col._rows);
        return idx.Select(i => _source[i]!).ToList();
    }

    internal static PivotResult Build(IList source, IReadOnlyList<PivotField> all, Func<string, bool, bool> isCollapsed)
    {
        var rowsF = all.Where(f => f.Area == PivotArea.Row && f._prop != null).ToList();
        var colsF = all.Where(f => f.Area == PivotArea.Column && f._prop != null).ToList();
        var dataF = all.Where(f => f.Area == PivotArea.Data && f._prop != null).ToList();
        rowsF = Ordered(rowsF, all);
        colsF = Ordered(colsF, all);
        dataF = Ordered(dataF, all);
        var filtered = all.Where(f => f.IsFiltered && f._prop != null).ToList();
        var res = new PivotResult(source, rowsF, colsF, dataF);
        int nextRow = 1;
        int nextCol = 1;
        int nd = dataF.Count;
        var rowPath = new PivotNode[rowsF.Count + 1];
        var colPath = new PivotNode[colsF.Count + 1];
        var distinct = dataF.Select(f => f.SummaryType == PivotSummaryType.CountDistinct).ToArray();
        var raws = new object?[nd];
        for (int i = 0; i < source.Count; i++)
        {
            var item = source[i];
            if (item == null)
            {
                continue;
            }

            bool pass = true;
            foreach (var f in filtered)
            {
                if (!f.PassesFilter(f.FormatValue(f.GroupValue(f.RawValue(item)))))
                {
                    pass = false;
                    break;
                }
            }

            if (!pass)
            {
                continue;
            }

            res.RowCount++;
            res.RowRoot._rows.Add(i);
            rowPath[0] = res.RowRoot;
            for (int k = 0; k < rowsF.Count; k++)
            {
                rowPath[k + 1] = rowPath[k].Child(rowsF[k], rowsF[k].GroupValue(rowsF[k].RawValue(item)), ref nextRow);
                rowPath[k + 1]._rows.Add(i);
            }

            colPath[0] = res.ColumnRoot;
            for (int k = 0; k < colsF.Count; k++)
            {
                colPath[k + 1] = colPath[k].Child(colsF[k], colsF[k].GroupValue(colsF[k].RawValue(item)), ref nextCol);
                colPath[k + 1]._rows.Add(i);
            }

            if (nd == 0)
            {
                continue;
            }

            for (int d = 0; d < nd; d++)
            {
                raws[d] = dataF[d].RawValue(item);
            }

            foreach (var r in rowPath)
            {
                foreach (var c in colPath)
                {
                    long key = Key(r, c);
                    if (!res._cells.TryGetValue(key, out var acc))
                    {
                        res._cells[key] = acc = new PivotAccumulator[nd];
                    }

                    for (int d = 0; d < nd; d++)
                    {
                        acc[d].Add(raws[d], distinct[d]);
                    }
                }
            }
        }

        res.Arrange(res.RowRoot, rows: true, isCollapsed);
        res.Arrange(res.ColumnRoot, rows: false, isCollapsed);
        return res;
    }

    private static List<PivotField> Ordered(List<PivotField> fields, IReadOnlyList<PivotField> all) =>
        fields.OrderBy(f => f.AreaIndex < 0 ? int.MaxValue : f.AreaIndex).ThenBy(f => IndexOf(all, f)).ToList();

    private static int IndexOf(IReadOnlyList<PivotField> all, PivotField f)
    {
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] == f)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Sorts every level (by value or by a data field's total), applies TopCount and expand state.
    /// </summary>
    private void Arrange(PivotNode node, bool rows, Func<string, bool, bool> isCollapsed)
    {
        foreach (var c in node._all)
        {
            Arrange(c, rows, isCollapsed);
        }

        if (node._all.Count == 0)
        {
            return;
        }

        var f = node._all[0].Field!;
        int di = f.SortBySummary.Length > 0 ? DataFieldIndex(f.SortBySummary) : -1;
        var other = rows ? ColumnRoot : RowRoot;
        Comparison<PivotNode> cmp = di >= 0
            ? (a, b) => Nullable.Compare(
                rows ? GetValue(a, other, di) : GetValue(other, a, di),
                rows ? GetValue(b, other, di) : GetValue(other, b, di))
            : (a, b) => PivotMath.Compare(a.Value, b.Value);
        // OrderBy is stable: equal keys keep their first-seen order
        var sorted = node._all.OrderBy(x => x, Comparer<PivotNode>.Create((a, b) =>
        {
            if (a.Value == null != (b.Value == null))
            {
                return a.Value == null ? 1 : -1; // blanks last either way
            }

            int r = cmp(a, b);
            return f.SortOrder == PivotSortOrder.Descending ? -r : r;
        })).ToList();
        node.Children.Clear();
        node.Children.AddRange(f.TopCount > 0 ? sorted.Take(f.TopCount) : sorted);
        foreach (var c in node.Children)
        {
            c.Expanded = !isCollapsed(c.Path, rows);
        }
    }

    private int DataFieldIndex(string name)
    {
        for (int i = 0; i < DataFields.Count; i++)
        {
            if (string.Equals(DataFields[i].FieldName, name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(DataFields[i].Site?.Name, name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(DataFields[i].DisplayCaption, name, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// The axis lines: tabular puts a value line per leaf (or collapsed value) and a total line after each expanded value; compact gives every value its own line with its subtotal.
    /// </summary>
    public static List<PivotLine> Lines(PivotNode root, bool compact, bool totals, bool grandTotal)
    {
        var list = new List<PivotLine>();
        void Walk(PivotNode n)
        {
            bool open = n.Children.Count > 0 && n.Expanded;
            if (compact)
            {
                list.Add(new PivotLine(n, false));
                if (open)
                {
                    foreach (var c in n.Children)
                    {
                        Walk(c);
                    }
                }

                return;
            }

            if (!open)
            {
                list.Add(new PivotLine(n, false));
                return;
            }

            foreach (var c in n.Children)
            {
                Walk(c);
            }

            if (totals)
            {
                list.Add(new PivotLine(n, true));
            }
        }

        foreach (var c in root.Children)
        {
            Walk(c);
        }

        if (grandTotal || root.Children.Count == 0)
        {
            list.Add(new PivotLine(root, true));
        }

        return list;
    }

    /// <summary>
    /// A data value after ShowAs (percentages, running totals, differences, rank).
    /// </summary>
    public double? Shown(PivotNode row, PivotNode col, int d)
    {
        var f = DataFields[d];
        var v = GetValue(row, col, d);
        switch (f.ShowAs)
        {
            case PivotShowAs.Value:
                return v;
            case PivotShowAs.PercentOfGrandTotal:
                return Ratio(v, GetValue(RowRoot, ColumnRoot, d));
            case PivotShowAs.PercentOfRowTotal:
                return Ratio(v, GetValue(row, ColumnRoot, d));
            case PivotShowAs.PercentOfColumnTotal:
                return Ratio(v, GetValue(RowRoot, col, d));
            case PivotShowAs.RunningTotal:
                {
                    if (row.Parent == null)
                    {
                        return v;
                    }

                    double sum = 0;
                    bool any = false;
                    foreach (var s in row.Parent.Children)
                    {
                        if (GetValue(s, col, d) is double x)
                        {
                            sum += x;
                            any = true;
                        }

                        if (s == row)
                        {
                            break;
                        }
                    }

                    return any ? sum : null;
                }

            case PivotShowAs.DifferenceFromPrevious or PivotShowAs.PercentDifferenceFromPrevious:
                {
                    if (row.Parent == null)
                    {
                        return null;
                    }

                    int i = row.Parent.Children.IndexOf(row);
                    if (i <= 0)
                    {
                        return null;
                    }

                    var prev = GetValue(row.Parent.Children[i - 1], col, d);
                    if (v is not double a || prev is not double b)
                    {
                        return null;
                    }

                    return f.ShowAs == PivotShowAs.DifferenceFromPrevious ? a - b : b == 0 ? null : (a - b) / Math.Abs(b);
                }

            case PivotShowAs.Rank:
                {
                    if (row.Parent == null || v is not double me)
                    {
                        return null;
                    }

                    return 1 + row.Parent.Children.Count(s => GetValue(s, col, d) is double x && x > me);
                }
        }

        return v;
    }

    private static double? Ratio(double? a, double? b) => a is double x && b is double y && y != 0 ? x / y : null;
}
