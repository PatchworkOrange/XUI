namespace XUI.Grid;

public partial class XGrid
{
    private sealed class RuleStats
    {
        public double Min = double.NaN;
        public double Max = double.NaN;
        public double Avg = double.NaN;
        public double Median = double.NaN;
        public double Threshold = double.NaN;
        public Dictionary<string, int>? Counts;
    }
}
