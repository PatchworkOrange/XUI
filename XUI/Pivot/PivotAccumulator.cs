namespace XUI.Pivot;

internal struct PivotAccumulator
{
    public double Sum;
    public double Min;
    public double Max;
    public int Count;
    public int NumCount;
    public HashSet<object>? Distinct;

    public void Add(object? raw, bool distinct)
    {
        if (raw == null)
        {
            return;
        }

        Count++;
        if (distinct)
        {
            (Distinct ??= []).Add(raw);
        }

        if (PivotMath.ToDouble(raw) is double d)
        {
            if (NumCount == 0)
            {
                Min = Max = d;
            }
            else
            {
                if (d < Min)
                {
                    Min = d;
                }

                if (d > Max)
                {
                    Max = d;
                }
            }

            Sum += d;
            NumCount++;
        }
    }

    public readonly double? Result(PivotSummaryType t) => t switch
    {
        PivotSummaryType.Count => Count,
        PivotSummaryType.CountDistinct => Distinct?.Count ?? 0,
        _ when NumCount == 0 => null,
        PivotSummaryType.Sum => Sum,
        PivotSummaryType.Average => Sum / NumCount,
        PivotSummaryType.Min => Min,
        PivotSummaryType.Max => Max,
        _ => null,
    };
}
