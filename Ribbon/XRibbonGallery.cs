using System.ComponentModel;
using System.Drawing.Design;
using XUI.Design;

namespace XUI.Ribbon;

[ToolboxItem(false)]
[DesignTimeVisible(true)]
[DefaultProperty("Items")]
[DefaultEvent("ItemClick")]
[Designer(typeof(XComponentSmartTagDesigner))]
[SmartTag(new string[] { "Text", "ItemSize", "MinColumns", "MaxColumns", "DropDownColumns", "ShowItemCaptions", "ShowFilter", "ShowGroups", "AllowSelection" })]
public class XRibbonGallery : XRibbonItem
{
    private Size _itemSize = new Size(72, 56);

    private int _minCols = 2;

    private int _maxCols = 6;

    private int _dropCols;

    private int _dropMaxH = 440;

    private bool _captions = true;

    private bool _filter;

    private bool _groups = true;

    private bool _select = true;

    private RibbonGalleryItem? _selected;

    private bool _dropCaptions = true;

    [Category("Data")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Description("The choices (edit them in the designer with the collection editor).")]
    [Editor("System.ComponentModel.Design.CollectionEditor, System.Design", typeof(UITypeEditor))]
    public RibbonGalleryItemCollection Items
 { get; }

    [Category("Layout")]
    [Description("Size of one item in the ribbon and the drop-down (96-DPI pixels).")]
    public Size ItemSize
    {
        get
        {
            return _itemSize;
        }
        set
        {
            _itemSize = new Size(Math.Clamp(value.Width, 16, 400), Math.Clamp(value.Height, 16, 400));
            Changed();
        }
    }

    [Category("Layout")]
    [DefaultValue(2)]
    [Description("Columns shown in the ribbon when space is tight (adaptive layout).")]
    public int MinColumns
    {
        get
        {
            return _minCols;
        }
        set
        {
            _minCols = Math.Clamp(value, 1, 30);
            if (_maxCols < _minCols)
            {
                _maxCols = _minCols;
            }

            Changed();
        }
    }

    [Category("Layout")]
    [DefaultValue(6)]
    [Description("Columns shown in the ribbon when there is room.")]
    public int MaxColumns
    {
        get
        {
            return _maxCols;
        }
        set
        {
            _maxCols = Math.Clamp(value, 1, 30);
            if (_minCols > _maxCols)
            {
                _minCols = _maxCols;
            }

            Changed();
        }
    }

    [Category("Layout")]
    [DefaultValue(0)]
    [Description("Columns of the drop-down (0 = MaxColumns).")]
    public int DropDownColumns
    {
        get
        {
            return _dropCols;
        }
        set
        {
            _dropCols = Math.Clamp(value, 0, 30);
        }
    }

    [Category("Layout")]
    [DefaultValue(440)]
    [Description("Largest height of the drop-down (96-DPI pixels) before it scrolls.")]
    public int DropDownMaxHeight
    {
        get
        {
            return _dropMaxH;
        }
        set
        {
            _dropMaxH = Math.Clamp(value, 80, 2000);
        }
    }

    [Category("Appearance")]
    [DefaultValue(true)]
    [Description("Captions under the items in the ribbon (when the items are tall enough).")]
    public bool ShowItemCaptions
    {
        get
        {
            return _captions;
        }
        set
        {
            _captions = value;
            Changed();
        }
    }

    [Category("Appearance")]
    [DefaultValue(true)]
    [Description("Captions under the items in the drop-down (turn off for small glyph tiles; the tooltip still names them).")]
    public bool ShowDropDownCaptions
    {
        get
        {
            return _dropCaptions;
        }
        set
        {
            _dropCaptions = value;
        }
    }

    [Category("Behavior")]
    [DefaultValue(false)]
    [Description("A search box at the top of the drop-down.")]
    public bool ShowFilter
    {
        get
        {
            return _filter;
        }
        set
        {
            _filter = value;
        }
    }

    [Category("Behavior")]
    [DefaultValue(true)]
    [Description("Group headings (items' Group) in the drop-down.")]
    public bool ShowGroups
    {
        get
        {
            return _groups;
        }
        set
        {
            _groups = value;
        }
    }

    [Category("Behavior")]
    [DefaultValue(true)]
    [Description("Clicking an item selects it (highlighted until another is chosen).")]
    public bool AllowSelection
    {
        get
        {
            return _select;
        }
        set
        {
            _select = value;
            if (!value)
            {
                SelectedItem = null;
            }

            Changed();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonGalleryItem? SelectedItem
    {
        get
        {
            return _selected;
        }
        set
        {
            if (value != null && value.Owner != this)
            {
                value = null;
            }

            if (_selected != value)
            {
                _selected = value;
                Changed();
                SelectedItemChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    [Browsable(false)]
    public IReadOnlyList<RibbonGalleryItem> VisibleItems => Items.Where((RibbonGalleryItem i) => i.Visible).ToList();

    public event EventHandler<RibbonGalleryItemEventArgs>? ItemClick;

    public event EventHandler<RibbonGalleryItemEventArgs>? ItemHover;

    public event EventHandler? SelectedItemChanged;

    public event CancelEventHandler? DropDownOpening;

    public XRibbonGallery()
    {
        Items = new RibbonGalleryItemCollection(this);
    }

    public XRibbonGallery(string text)
        : this()
    {
        Text = text;
    }

    private bool ShouldSerializeItemSize()
    {
        return _itemSize != new Size(72, 56);
    }

    private void ResetItemSize()
    {
        ItemSize = new Size(72, 56);
    }

    internal void OnItemsChanged()
    {
        Changed();
    }

    public void PerformItemClick(RibbonGalleryItem item)
    {
        if (Enabled && item.Enabled && item.Owner == this)
        {
            if (_select)
            {
                SelectedItem = item;
            }

            ItemClick?.Invoke(this, new RibbonGalleryItemEventArgs(this, item));
            Group?.Ribbon?.RaiseItemClick(this);
        }
    }

    internal void RaiseHover(RibbonGalleryItem? item)
    {
        ItemHover?.Invoke(this, new RibbonGalleryItemEventArgs(this, item));
    }

    internal bool RaiseDropDownOpening()
    {
        CancelEventArgs e = new CancelEventArgs();
        DropDownOpening?.Invoke(this, e);
        return !e.Cancel;
    }
}
