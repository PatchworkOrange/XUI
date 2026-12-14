using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using XUI.Charts;

namespace XUI.Design;

public class XChartDesigner : XSmartTagDesigner
{
    public override ICollection AssociatedComponents
    {
        get
        {
            ICollection result;
            if (!(Component is XChart xChart))
            {
                result = base.AssociatedComponents;
            }
            else
            {
                ICollection collection = xChart.Series.Cast<object>().Concat(xChart.Annotations).ToList();
                result = collection;
            }

            return result;
        }
    }

    public override void InitializeNewComponent(IDictionary? defaultValues)
    {
        base.InitializeNewComponent(defaultValues);
        IComponent component = Component;
        XChart chart = component as XChart;
        if (chart != null && chart.Series.Count <= 0 && Component.Site != null)
        {
            DesignerHelpers.CreateComponent(Component.Site, "Add sample series", (IDesignerHost host) =>
            {
                XChartSeries xChartSeries = (XChartSeries)host.CreateComponent(typeof(XChartSeries));
                XChartSeries xChartSeries2 = (XChartSeries)host.CreateComponent(typeof(XChartSeries));
                IComponentChangeService componentChangeService = (IComponentChangeService)GetService(typeof(IComponentChangeService));
                PropertyDescriptor member = TypeDescriptor.GetProperties(chart)["Series"];
                componentChangeService?.OnComponentChanging(chart, member);
                chart.Series.Add(xChartSeries);
                chart.Series.Add(xChartSeries2);
                componentChangeService?.OnComponentChanged(chart, member, null, null);
                DesignerHelpers.SetProp(xChartSeries, "Name", "Revenue");
                DesignerHelpers.SetProp(xChartSeries, "PointsText", "Jan=42; Feb=48; Mar=45; Apr=56; May=61; Jun=67");
                DesignerHelpers.SetProp(xChartSeries2, "Name", "Cost");
                DesignerHelpers.SetProp(xChartSeries2, "PointsText", "Jan=30; Feb=33; Mar=36; Apr=35; May=39; Jun=41");
                return xChartSeries;
            });
        }
    }
}
