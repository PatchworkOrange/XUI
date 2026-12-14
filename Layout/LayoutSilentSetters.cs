namespace XUI.Layout;

internal static class LayoutSilentSetters
{
    public static void SetSilently(
        this LayoutItem i,
        string text,
        LayoutLabelPosition lp,
        LayoutSizeMode sm,
        int height,
        int minWidth,
        bool required)
    {
        var o = i.Owner;
        i.Owner = null;
        i.Text = text;
        i.LabelPosition = lp;
        i.SizeMode = sm;
        i.Height = height;
        i.MinWidth = minWidth;
        i.Required = required;
        i.Owner = o;
    }

    public static void SetSilently(this LayoutGroup g, string text, bool caption, bool border, bool collapsible, bool collapsed, bool auto)
    {
        var o = g.Owner;
        g.Owner = null;
        g.Text = text;
        g.ShowCaption = caption;
        g.ShowBorder = border;
        g.Collapsible = collapsible;
        g.Collapsed = collapsed;
        g.Auto = auto;
        g.Owner = o;
    }

    public static void SetSelectedSilently(this LayoutTabbedGroup t, int i)
    {
        var o = t.Owner;
        t.Owner = null;
        t.SelectedIndex = i;
        t.Owner = o;
    }

    public static void SetHeaderSilently(this LayoutLabel l, bool h)
    {
        var o = l.Owner;
        l.Owner = null;
        l.IsHeader = h;
        l.Owner = o;
    }

    public static void SetTextSilently(this LayoutElement e, string t)
    {
        var o = e.Owner;
        e.Owner = null;
        e.Text = t;
        e.Owner = o;
    }

    public static void SetSizesSilently(this LayoutElement e, float w, int fw, int fh)
    {
        var o = e.Owner;
        e.Owner = null;
        e.Weight = w;
        e.FixedWidth = fw;
        e.FixedHeight = fh;
        e.Owner = o;
    }
}
