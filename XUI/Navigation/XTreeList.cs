using System.ComponentModel;

namespace XUI.Navigation;

/// <summary>
/// Tree-list: a tree with columns (like DevExpress TreeList). Bind a flat, self-referencing list with DataSource +
/// KeyMember + ParentKeyMember and add columns by FieldName, or build nodes in code and fill node[field] / Values.
/// Sorting sorts siblings; check boxes, filtering, rename, drag-and-drop and lazy loading all work as in XTreeView.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Columns), nameof(DataSource), nameof(KeyMember), nameof(ParentKeyMember), nameof(DisplayMember), nameof(CheckBoxes), nameof(ShowColumnHeaders), nameof(AllowCellEdit), nameof(LabelEdit))]
[Description("Tree with columns: sortable, resizable, data-bound (KeyMember / ParentKeyMember).")]
public class XTreeList : XTreeView
{
    public XTreeList()
    {
        ShowIndentGuides = false;
    }

    protected override Size DefaultSize => new(520, 320);

    [DefaultValue(false)]
    public new bool ShowIndentGuides
    {
        get => base.ShowIndentGuides;
        set => base.ShowIndentGuides = value;
    }
}
