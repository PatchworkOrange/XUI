using System.ComponentModel;

namespace XUI.Layout;

/// <summary>
/// Groups shown one at a time under tabs (each page is a <see cref="LayoutGroup"/>).
/// </summary>
public sealed class LayoutTabbedGroup : LayoutGroup
{
    private int _selected;

    public LayoutTabbedGroup() : base(LayoutDirection.Vertical)
    {
        ShowBorder = false;
        ShowCaption = false;
    }

    /// <summary>
    /// The pages (the children, all groups).
    /// </summary>
    [Browsable(false)]
    public IEnumerable<LayoutGroup> Pages => Children.OfType<LayoutGroup>();

    public int SelectedIndex
    {
        get => Math.Clamp(_selected, 0, Math.Max(0, Children.Count - 1));
        set
        {
            if (_selected == value)
            {
                return;
            }

            _selected = value;
            Changed();
            Owner?.RaiseTabChanged(this);
        }
    }

    [Browsable(false)]
    public LayoutGroup? SelectedPage => Children.Count == 0 ? null : Children[SelectedIndex] as LayoutGroup;

    public LayoutGroup AddPage(string text) => Add(new LayoutGroup(LayoutDirection.Vertical, text)
    {
        ShowBorder = false,
        ShowCaption = false
    });
}
