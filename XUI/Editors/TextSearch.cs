using System.Text.RegularExpressions;

namespace XUI.Editors;

/// <summary>
/// Find / replace over any <see cref="ITextSearchTarget"/>.
/// </summary>
public static partial class TextSearch
{
    /// <summary>
    /// The last search (F3 / Shift+F3 repeat it).
    /// </summary>
    public static TextSearchOptions Last { get; } = new();

    /// <summary>
    /// A target for a text box, rich text box, XTextBox or XRichTextEditor (null for others).
    /// </summary>
    public static ITextSearchTarget? For(Control control) => control switch
    {
        ITextSearchTarget t => t,
        TextBoxBase box => new BoxTarget(box, box),
        ISpellCheckTarget s => new BoxTarget(s.SpellCheckBox, control),
        _ => null,
    };

    /// <summary>
    /// All matches in the text.
    /// </summary>
    public static List<Match> Matches(string text, TextSearchOptions o)
    {
        var rx = o.ToRegex();
        if (rx == null)
        {
            return [];
        }

        try
        {
            return rx.Matches(text).Where(m => m.Length > 0).ToList();
        }
        catch (RegexMatchTimeoutException)
        {
            return [];
        }
    }

    /// <summary>
    /// Selects the next (or previous) match from the selection; returns false when there is none.
    /// </summary>
    public static bool FindNext(ITextSearchTarget target, TextSearchOptions o)
    {
        var text = target.SearchText;
        var all = Matches(text, o);
        if (all.Count == 0)
        {
            return false;
        }

        int selS = target.SelectionStart;
        int selE = selS + target.SelectionLength;
        Match? hit = o.SearchUp
            ? all.LastOrDefault(m => m.Index < selS) ?? (o.Wrap ? all[^1] : null)
            : all.FirstOrDefault(m => m.Index >= selE && !(m.Index == selS && m.Length == selE - selS)) ?? (o.Wrap ? all[0] : null);
        if (hit == null)
        {
            return false;
        }

        target.Select(hit.Index, hit.Length);
        return true;
    }

    /// <summary>
    /// Replaces the selection when it is a match, then finds the next one. Returns false when nothing more is found.
    /// </summary>
    public static bool Replace(ITextSearchTarget target, TextSearchOptions o)
    {
        if (target.ReadOnly)
        {
            return false;
        }

        var rx = o.ToRegex();
        if (rx == null)
        {
            return false;
        }

        var text = target.SearchText;
        int s = target.SelectionStart;
        int len = target.SelectionLength;
        if (len > 0 && s + len <= text.Length)
        {
            var m = rx.Match(text, s);
            if (m.Success && m.Index == s && m.Length == len)
            {
                target.ReplaceSelection(o.UseRegex ? m.Result(o.Replace) : o.Replace);
                int after = s + (o.UseRegex ? m.Result(o.Replace).Length : o.Replace.Length);
                target.Select(after, 0);
            }
        }

        return FindNext(target, o);
    }

    /// <summary>
    /// Replaces every match (last to first, so positions stay valid); returns how many.
    /// </summary>
    public static int ReplaceAll(ITextSearchTarget target, TextSearchOptions o)
    {
        if (target.ReadOnly)
        {
            return 0;
        }

        var all = Matches(target.SearchText, o);
        for (int i = all.Count - 1; i >= 0; i--)
        {
            target.Select(all[i].Index, all[i].Length);
            target.ReplaceSelection(o.UseRegex ? all[i].Result(o.Replace) : o.Replace);
        }

        if (all.Count > 0)
        {
            target.Select(all[0].Index, 0);
        }

        return all.Count;
    }
}
