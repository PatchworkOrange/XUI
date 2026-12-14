using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing.Design;
using System.Windows.Forms.Design;
using XUI.Grid;

namespace XUI.Design;

public partial class XGridDesigner
{
    private sealed class List(IComponent c, XGridDesigner d) : XActionList(c)
    {
        [AttributeProvider(typeof(IListSource))]
        public object? DataSource
        {
            get
            {
                return Get<object>("DataSource");
            }
            set
            {
                Set("DataSource", value);
            }
        }

        public bool ShowGroupPanel
        {
            get
            {
                return Get<bool>("ShowGroupPanel");
            }
            set
            {
                Set("ShowGroupPanel", value);
            }
        }

        public bool ShowFilterRow
        {
            get
            {
                return Get<bool>("ShowFilterRow");
            }
            set
            {
                Set("ShowFilterRow", value);
            }
        }

        public bool ShowSearchPanel
        {
            get
            {
                return Get<bool>("ShowSearchPanel");
            }
            set
            {
                Set("ShowSearchPanel", value);
            }
        }

        public bool ShowFooter
        {
            get
            {
                return Get<bool>("ShowFooter");
            }
            set
            {
                Set("ShowFooter", value);
            }
        }

        public bool ShowRowIndicator
        {
            get
            {
                return Get<bool>("ShowRowIndicator");
            }
            set
            {
                Set("ShowRowIndicator", value);
            }
        }

        public bool ColumnAutoWidth
        {
            get
            {
                return Get<bool>("ColumnAutoWidth");
            }
            set
            {
                Set("ColumnAutoWidth", value);
            }
        }

        public bool ReadOnly
        {
            get
            {
                return Get<bool>("ReadOnly");
            }
            set
            {
                Set("ReadOnly", value);
            }
        }

        public GridSelectionMode SelectionMode
        {
            get
            {
                return Get<GridSelectionMode>("SelectionMode");
            }
            set
            {
                Set("SelectionMode", value);
            }
        }

        public GridLineStyle GridLines
        {
            get
            {
                return Get<GridLineStyle>("GridLines");
            }
            set
            {
                Set("GridLines", value);
            }
        }

        public GridViewStyle ViewStyle
        {
            get
            {
                return Get<GridViewStyle>("ViewStyle");
            }
            set
            {
                Set("ViewStyle", value);
            }
        }

        [Editor("System.ComponentModel.Design.CollectionEditor, System.Design", typeof(UITypeEditor))]
        public GridFormatRuleCollection FormatRules => ((XGrid)Component).FormatRules;

        public void AddColumn()
        {
            d.AddColumn();
        }

        public void GenerateColumns()
        {
            d.GenerateColumns();
        }

        public void RemoveColumns()
        {
            d.RemoveColumns();
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                new DesignerActionHeaderItem("Data"),
                XActionList.P("DataSource", "Data source", "Data"),
                M("GenerateColumns", "Generate columns from data source", "Data"),
                M("AddColumn", "Add column", "Data"),
                M("RemoveColumns", "Remove all columns", "Data"),
                new DesignerActionTextItem("Click a column header to select and edit that column (set Band to group headers).", "Data"),
                XActionList.P("ViewStyle", "View (table, cards, tiles)"),
                XActionList.P("FormatRules", "Conditional formatting rules"),
                new DesignerActionHeaderItem("Options"),
                XActionList.P("ShowSearchPanel", "Search panel", "Options"),
                XActionList.P("ShowGroupPanel", "Group panel", "Options"),
                XActionList.P("ShowFilterRow", "Filter row", "Options"),
                XActionList.P("ShowFooter", "Footer (summaries)", "Options"),
                XActionList.P("ShowRowIndicator", "Row indicator", "Options"),
                XActionList.P("ColumnAutoWidth", "Auto-width columns", "Options"),
                XActionList.P("SelectionMode", "Selection", "Options"),
                XActionList.P("GridLines", "Grid lines", "Options"),
                XActionList.P("ReadOnly", "Read only", "Options")
            };
        }
    }
}
