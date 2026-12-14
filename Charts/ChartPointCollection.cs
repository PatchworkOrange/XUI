using System.Collections;
using System.Collections.ObjectModel;

namespace XUI.Charts;

/// <summary>
/// Points of a series. Changes repaint the chart.
/// </summary>
public sealed class ChartPointCollection : Collection<ChartPoint>
{
    private readonly XChartSeries _series;
    private bool _bulk;

    internal ChartPointCollection(XChartSeries series) => _series = series;

    public void Add(object argument, double value) => Add(new ChartPoint(argument, value));
    public void Add(
        object argument,
        double open,
        double high,
        double low,
        double close) => Add(ChartPoint.Ohlc(argument, open, high, low, close));

    public void AddRange(IEnumerable<ChartPoint> points)
    {
        _bulk = true;
        try
        {
            foreach (var p in points)
            {
                Add(p);
            }
        }
        finally
        {
            _bulk = false;
            _series.Changed();
        }
    }

    /// <summary>
    /// Replaces all points (one repaint).
    /// </summary>
    public void SetAll(IEnumerable<ChartPoint> points)
    {
        _bulk = true;
        try
        {
            Clear();
            foreach (var p in points)
            {
                Add(p);
            }
        }
        finally
        {
            _bulk = false;
            _series.Changed();
        }
    }

    protected override void InsertItem(int index, ChartPoint item)
    {
        base.InsertItem(index, item);
        if (!_bulk)
        {
            _series.Changed();
        }
    }

    protected override void SetItem(int index, ChartPoint item)
    {
        base.SetItem(index, item);
        if (!_bulk)
        {
            _series.Changed();
        }
    }

    protected override void RemoveItem(int index)
    {
        base.RemoveItem(index);
        if (!_bulk)
        {
            _series.Changed();
        }
    }

    protected override void ClearItems()
    {
        base.ClearItems();
        if (!_bulk)
        {
            _series.Changed();
        }
    }
}
