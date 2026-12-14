using System.ComponentModel;

namespace XUI.Layout;

/// <summary>
/// A row or column of elements, optionally framed with a caption and collapsible.
/// </summary>
public class LayoutGroup : LayoutElement
{
    private LayoutDirection _dir;
    private bool _caption;
    private bool _border;
    private bool _collapsible;
    private bool _collapsed;

    public LayoutGroup(LayoutDirection direction = LayoutDirection.Vertical, string text = "")
    {
        _dir = direction;
        base.Text = text;
        _caption = _border = text.Length > 0;
    }

    public LayoutDirection Direction
    {
        get => _dir;
        set
        {
            _dir = value;
            Changed();
        }
    }

    public bool ShowCaption
    {
        get => _caption;
        set
        {
            _caption = value;
            Changed();
        }
    }

    public bool ShowBorder
    {
        get => _border;
        set
        {
            _border = value;
            Changed();
        }
    }

    public bool Collapsible
    {
        get => _collapsible;
        set
        {
            _collapsible = value;
            Changed();
        }
    }

    public bool Collapsed
    {
        get => _collapsed;
        set
        {
            if (_collapsed == value)
            {
                return;
            }

            _collapsed = value;
            Changed();
        }
    }

    /// <summary>
    /// Made by customization to hold a drop; removed again when it has one element left.
    /// </summary>
    internal bool Auto
 { get; set; }

    [Browsable(false)]
    public IReadOnlyList<LayoutElement> Children => _children;

    internal readonly List<LayoutElement> _children = [];

    public T Add<T>(T element) where T : LayoutElement
    {
        Insert(_children.Count, element);
        return element;
    }

    public void Insert(int index, LayoutElement element)
    {
        if (element == this || IsDescendantOf(element))
        {
            throw new InvalidOperationException("A group can't contain itself.");
        }

        element.Parent?.RemoveSilently(element);
        Owner?.HiddenElements.Remove(element);
        element.Parent = this;
        _children.Insert(Math.Clamp(index, 0, _children.Count), element);
        Owner?.Adopt(element);
        Changed();
    }

    public bool Remove(LayoutElement element)
    {
        if (!RemoveSilently(element))
        {
            return false;
        }

        Changed();
        return true;
    }

    internal bool RemoveSilently(LayoutElement element)
    {
        if (!_children.Remove(element))
        {
            return false;
        }

        element.Parent = null;
        return true;
    }

    public LayoutItem AddItem(Control control, string text = "") => Owner != null
        ? Owner.AddItem(control, text, this)
        : Add(new LayoutItem(control, text));
    public LayoutGroup AddGroup(
        string text = "",
        LayoutDirection direction = LayoutDirection.Vertical) => Add(new LayoutGroup(direction, text));
    public LayoutTabbedGroup AddTabbedGroup() => Add(new LayoutTabbedGroup());
    public LayoutEmptySpace AddEmptySpace() => Add(new LayoutEmptySpace());
    public LayoutSeparator AddSeparator() => Add(new LayoutSeparator());
    public LayoutSplitter AddSplitter() => Add(new LayoutSplitter());
    public LayoutLabel AddLabel(string text, bool header = false) => Add(new LayoutLabel(text) { IsHeader = header });

    /// <summary>
    /// All elements below this group (tab pages included), depth first.
    /// </summary>
    public IEnumerable<LayoutElement> Descendants()
    {
        foreach (var c in _children)
        {
            yield return c;
            if (c is LayoutGroup g)
            {
                foreach (var d in g.Descendants())
                {
                    yield return d;
                }
            }
        }
    }
}
