using System.Collections.ObjectModel;

namespace XUI.Charts;

public sealed class ChartAnnotationCollection : Collection<ChartAnnotation>
{
    private readonly XChart _chart;

    internal ChartAnnotationCollection(XChart chart) => _chart = chart;

    public ChartAnnotation AddValueLine(double value, string text = "")
    {
        var a = new ChartAnnotation(ChartAnnotationKind.ValueLine, text) { Value = value };
        Add(a);
        return a;
    }

    public ChartAnnotation AddValueBand(double from, double to, string text = "")
    {
        var a = new ChartAnnotation(ChartAnnotationKind.ValueBand, text)
        {
            Value = from,
            Value2 = to
        };
        Add(a);
        return a;
    }

    public ChartAnnotation AddArgumentLine(object argument, string text = "")
    {
        var a = new ChartAnnotation(ChartAnnotationKind.ArgumentLine, text) { Argument = argument };
        Add(a);
        return a;
    }

    public ChartAnnotation AddArgumentBand(object from, object to, string text = "")
    {
        var a = new ChartAnnotation(ChartAnnotationKind.ArgumentBand, text)
        {
            Argument = from,
            Argument2 = to
        };
        Add(a);
        return a;
    }

    public ChartAnnotation AddLabel(object argument, double value, string text)
    {
        var a = new ChartAnnotation(ChartAnnotationKind.Label, text)
        {
            Argument = argument,
            Value = value
        };
        Add(a);
        return a;
    }

    protected override void InsertItem(int index, ChartAnnotation item)
    {
        item.Chart = _chart;
        base.InsertItem(index, item);
        _chart.OnSeriesChanged(null, false);
    }

    protected override void SetItem(int index, ChartAnnotation item)
    {
        this[index].Chart = null;
        item.Chart = _chart;
        base.SetItem(index, item);
        _chart.OnSeriesChanged(null, false);
    }

    protected override void RemoveItem(int index)
    {
        this[index].Chart = null;
        base.RemoveItem(index);
        _chart.OnSeriesChanged(null, false);
    }

    protected override void ClearItems()
    {
        foreach (var a in this)
        {
            a.Chart = null;
        }

        base.ClearItems();
        _chart.OnSeriesChanged(null, false);
    }
}
