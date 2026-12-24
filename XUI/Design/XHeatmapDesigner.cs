using System.Collections;
using XUI.Charts;

namespace XUI.Design;

public class XHeatmapDesigner : XSmartTagDesigner
{
    public override void InitializeNewComponent(IDictionary? defaultValues)
    {
        base.InitializeNewComponent(defaultValues);
        if (Component is XHeatmap xHeatmap && xHeatmap.RowLabels.Count <= 0)
        {
            DesignerHelpers.SetProp(xHeatmap, "ColumnLabelsText", "Mon, Tue, Wed, Thu, Fri");
            DesignerHelpers.SetProp(
                xHeatmap,
                "ValuesText",
                "Morning=12, 18, 9, 22, 30\nAfternoon=25, 31, 28, 35, 41\nEvening=40, 44, 38, 52, 61");
        }
    }
}
