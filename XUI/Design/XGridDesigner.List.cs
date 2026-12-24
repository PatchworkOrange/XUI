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
            get => Get<object>(nameof(DataSource));
            set => Set(nameof(DataSource), value);
        }

        public bool ShowGroupPanel
        {
            get => Get<bool>(nameof(ShowGroupPanel));
            set => Set(nameof(ShowGroupPanel), value);
        }

        public bool ShowFilterRow
        {
            get => Get<bool>(nameof(ShowFilterRow));
            set => Set(nameof(ShowFilterRow), value);
        }

        public bool ShowSearchPanel
        {
            get => Get<bool>(nameof(ShowSearchPanel));
            set => Set(nameof(ShowSearchPanel), value);
        }

        public bool ShowFooter
        {
            get => Get<bool>(nameof(ShowFooter));
            set => Set(nameof(ShowFooter), value);
        }

        public bool ShowRowIndicator
        {
            get => Get<bool>(nameof(ShowRowIndicator));
            set => Set(nameof(ShowRowIndicator), value);
        }

        public bool ColumnAutoWidth
        {
            get => Get<bool>(nameof(ColumnAutoWidth));
            set => Set(nameof(ColumnAutoWidth), value);
        }

        public bool ReadOnly
        {
            get => Get<bool>(nameof(ReadOnly));
            set => Set(nameof(ReadOnly), value);
        }

        public GridSelectionMode SelectionMode
        {
            get => Get<GridSelectionMode>(nameof(SelectionMode));
            set => Set(nameof(SelectionMode), value);
        }

        public GridLineStyle GridLines
        {
            get => Get<GridLineStyle>(nameof(GridLines));
            set => Set(nameof(GridLines), value);
        }

        public GridViewStyle ViewStyle
        {
            get => Get<GridViewStyle>(nameof(ViewStyle));
            set => Set(nameof(ViewStyle), value);
        }

        [Editor("System.ComponentModel.Design.CollectionEditor, System.Design", typeof(UITypeEditor))]
        public GridFormatRuleCollection FormatRules => Target<XGrid>().FormatRules;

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
                P(nameof(DataSource), "Data source", "Data"),
                M("GenerateColumns", "Generate columns from data source", "Data"),
                M("AddColumn", "Add column", "Data"),
                M("RemoveColumns", "Remove all columns", "Data"),
                new DesignerActionTextItem("Click a column header to select and edit that column (set Band to group headers).", "Data"),
                P(nameof(ViewStyle), "View (table, cards, tiles)"),
                XActionList.P("FormatRules", "Conditional formatting rules"),
                new DesignerActionHeaderItem("Options"),
                P(nameof(ShowSearchPanel), "Search panel", "Options"),
                P(nameof(ShowGroupPanel), "Group panel", "Options"),
                P(nameof(ShowFilterRow), "Filter row", "Options"),
                P(nameof(ShowFooter), "Footer (summaries)", "Options"),
                P(nameof(ShowRowIndicator), "Row indicator", "Options"),
                P(nameof(ColumnAutoWidth), "Auto-width columns", "Options"),
                P(nameof(SelectionMode), "Selection", "Options"),
                P(nameof(GridLines), "Grid lines", "Options"),
                P(nameof(ReadOnly), "Read only", "Options")
            };
        }
    }
}
