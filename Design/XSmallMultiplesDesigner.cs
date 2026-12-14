using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using XUI.Charts;

namespace XUI.Design;

public class XSmallMultiplesDesigner : XSmartTagDesigner
{
    public override ICollection AssociatedComponents
    {
        get
        {
            ICollection result;
            if (!(Component is XSmallMultiples xSmallMultiples))
            {
                result = base.AssociatedComponents;
            }
            else
            {
                ICollection collection = xSmallMultiples.Series.Cast<object>().ToList();
                result = collection;
            }

            return result;
        }
    }

    public override void InitializeNewComponent(IDictionary? defaultValues)
    {
        base.InitializeNewComponent(defaultValues);
        IComponent component = Component;
        XSmallMultiples sm = component as XSmallMultiples;
        if (sm == null || sm.Series.Count > 0 || Component.Site == null)
        {
            return;
        }

        DesignerHelpers.CreateComponent(Component.Site, "Add sample series", (IDesignerHost host) =>
        {
            IComponentChangeService componentChangeService = (IComponentChangeService)GetService(typeof(IComponentChangeService));
            PropertyDescriptor member = TypeDescriptor.GetProperties(sm)["Series"];
            XChartSeries xChartSeries = null;
            (string, string)[] array = new (string, string)[3]
            {
                ("North", "1=12; 2=18; 3=15; 4=22; 5=26; 6=24"),
                ("South", "1=20; 2=17; 3=21; 4=19; 5=23; 6=28"),
                ("West", "1=8; 2=11; 3=16; 4=14; 5=19; 6=25")
            };
            for (int i = 0; i < array.Length; i++)
            {
                (string, string) tuple = array[i];
                string item = tuple.Item1;
                string item2 = tuple.Item2;
                XChartSeries xChartSeries2 = (XChartSeries)host.CreateComponent(typeof(XChartSeries));
                componentChangeService?.OnComponentChanging(sm, member);
                sm.Series.Add(xChartSeries2);
                componentChangeService?.OnComponentChanged(sm, member, null, null);
                DesignerHelpers.SetProp(xChartSeries2, "Name", item);
                DesignerHelpers.SetProp(xChartSeries2, "PointsText", item2);
                if (xChartSeries == null)
                {
                    xChartSeries = xChartSeries2;
                }
            }

            return xChartSeries;
        });
    }
}
