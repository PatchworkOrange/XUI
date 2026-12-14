using System.Data;

namespace XUI.Charts;

public partial class XChart
{
    private sealed class Model
    {
        public List<XChartSeries> Visible = [];
        public XChartSeries? Parts;
        public bool Horizontal;
        public bool Banded;
        public ArgKind Arg;
        public List<object> Categories = [];
        public Dictionary<object, int> CategoryIndex = [];
        public double DMin;
        public double DMax; // continuous domain
        public double YMin;
        public double YMax;
        public double YStep;
    }
}
