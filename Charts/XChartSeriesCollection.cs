using System.Collections.ObjectModel;

namespace XUI.Charts;

public sealed class XChartSeriesCollection : Collection<XChartSeries>
{
    private readonly XChart _chart;

    internal XChartSeriesCollection(XChart chart) => _chart = chart;

    public XChartSeries Add(string name, ChartSeriesKind kind = ChartSeriesKind.Line)
    {
        var s = new XChartSeries(name, kind);
        Add(s);
        return s;
    }

    public XChartSeries? this[string name] => this.FirstOrDefault(s => s.Name == name);

    protected override void InsertItem(int index, XChartSeries item)
    {
        item.Chart = _chart;
        base.InsertItem(index, item);
        _chart.OnSeriesChanged(item, true);
    }

    protected override void SetItem(int index, XChartSeries item)
    {
        this[index].Chart = null;
        item.Chart = _chart;
        base.SetItem(index, item);
        _chart.OnSeriesChanged(item, true);
    }

    protected override void RemoveItem(int index)
    {
        var s = this[index];
        s.Chart = null;
        base.RemoveItem(index);
        _chart.OnSeriesChanged(s, true);
    }

    protected override void ClearItems()
    {
        foreach (var s in this)
        {
            s.Chart = null;
        }

        base.ClearItems();
        _chart.OnSeriesChanged(null, true);
    }
}
