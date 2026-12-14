using System.ComponentModel;
using System.Text.RegularExpressions;
using XUI.Forms;
using XUI.Navigation;

namespace XUI.Editors;

/// <summary>
/// Word-style spelling dialog (F7): walks the misspellings of a text from the caret, wrapping once, showing each in its
/// sentence with suggestions. Ignore Once, Ignore All, Add to Dictionary, Change, Change All and Delete (for a repeated
/// word). Uses an <see cref="XSpellChecker"/>'s engine and rules.
/// </summary>
[ToolboxItem(false)]
public sealed partial class XSpellingDialog : XForm
{
    private readonly XSpellChecker _checker = null!;
    private readonly ITextSearchTarget _target = null!;
    private readonly HashSet<string> _ignoredOnce = []; // "start:word" for words skipped this pass
    private int _cursor;
    private int _stopAt;
    private bool _wrapped;
    private SpellingError? _current;
    private string _word = "";

    /// <summary>
    /// How many words were changed or deleted.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int ChangedCount
 { get; private set; }

    /// <summary>
    /// True when the whole text was checked (rather than the dialog being closed early).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Completed
 { get; private set; }

    /// <summary>
    /// Show "The spelling check is complete." at the end (else the dialog just closes).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowCompletionMessage { get; set; } = true;

    /// <summary>
    /// The word being shown (empty when done).
    /// </summary>
    [Browsable(false)]
    public string CurrentWord => _current == null ? "" : _word;

    public XSpellingDialog()
    {
        InitializeComponent();
        _suggestions.Columns.Add("Suggestion", "", 300);
    }

    public XSpellingDialog(XSpellChecker checker, ITextSearchTarget target)
        : this()
    {
        _checker = checker;
        _target = target;
        Font = target.Control.FindForm()?.Font ?? Font;
        _lang.Text = $"Language: {(checker.Language.Length > 0 ? checker.Language : System.Globalization.CultureInfo.CurrentUICulture.Name)}";
        _cursor = Math.Max(0, target.SelectionStart);
        _stopAt = _cursor;
        _wrapped = _cursor == 0;
    }

    private int L(int v) => LogicalToDeviceUnits(v);

    private void IgnoreButton_Click(object? sender, EventArgs e)
    {
        IgnoreOnce();
    }

    private void IgnoreAllButton_Click(object? sender, EventArgs e)
    {
        IgnoreAll();
    }

    private void AddButton_Click(object? sender, EventArgs e)
    {
        AddToDictionary();
    }

    private void ChangeButton_Click(object? sender, EventArgs e)
    {
        Change();
    }

    private void ChangeAllButton_Click(object? sender, EventArgs e)
    {
        ChangeAll();
    }

    private void CloseButton_Click(object? sender, EventArgs e)
    {
        Close();
    }

    private void Suggestions_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_suggestions.SelectedItem is { } i)
        {
            _changeTo.Text = i.Text;
        }
    }

    private void Suggestions_ItemActivate(object? sender, ListItemEventArgs e)
    {
        _changeTo.Text = e.Item.Text;
        Change();
    }

    /// <summary>
    /// The text as the checker sees it: table marks and other control characters become spaces (same length).
    /// </summary>
    private string CheckText()
    {
        var s = _target.SearchText.ToCharArray();
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] is '￹' or '￻' or '\u0007' or '￼')
            {
                s[i] = ' ';
            }
        }

        return new string(s);
    }

    /// <summary>
    /// Moves to the next misspelling; finishes when the whole text (from the caret, wrapping once) is done.
    /// </summary>
    private void Next()
    {
        while (true)
        {
            var text = CheckText();
            var errors = _checker.Check(text);
            var hit = errors.Where(e => e.Start >= _cursor
                && (!_wrapped || e.Start < _stopAt || _stopAt == 0)
                && !_ignoredOnce.Contains($"{e.Start}:{Word(text, e)}"))
                .OrderBy(e => e.Start).Cast<SpellingError?>().FirstOrDefault();
            if (hit is { } h)
            {
                Show(text, h);
                return;
            }

            if (!_wrapped)
            {
                _wrapped = true;
                _cursor = 0;
                if (_stopAt == 0)
                {
                    break;
                }

                continue;
            }

            break;
        }

        Finish();
    }

    private static string Word(string text, SpellingError e) => text.Substring(e.Start, Math.Min(e.Length, text.Length - e.Start));

    private void Show(string text, SpellingError e)
    {
        _current = e;
        _word = Word(text, e);
        _target.Select(e.Start, e.Length);
        // the sentence around the word
        int a = e.Start;
        int b = e.Start + e.Length;
        while (a > 0 && a > e.Start - 90 && !".!?\r\n".Contains(text[a - 1]))
        {
            a--;
        }

        while (b < text.Length && b < e.Start + e.Length + 90 && !"\r\n".Contains(text[b]))
        {
            b++;
            if (".!?".Contains(text[b - 1]))
            {
                break;
            }
        }

        _context.Set(text[a..e.Start].TrimStart(), _word, text[(e.Start + e.Length)..b].TrimEnd());
        bool delete = e.Action == SpellingAction.Delete;
        _notIn.Text = delete ? "Repeated word:" : "Not in dictionary:";
        _suggestions.Items.Clear();
        IEnumerable<string> sugg = e.Action switch
        {
            SpellingAction.Replace => [e.Replacement],
            SpellingAction.Delete => [],
            _ => _checker.Suggest(_word).Take(12)
        };
        foreach (var s in sugg)
        {
            _suggestions.Items.Add(new XListItem(s));
        }

        if (_suggestions.Items.Count == 0 && !delete)
        {
            _suggestions.Items.Add(new XListItem("(no suggestions)") { Enabled = false });
        }

        _changeTo.Text = delete ? "" : _suggestions.Items.FirstOrDefault(i => i.Enabled)?.Text ?? _word;
        if (_suggestions.Items.FirstOrDefault(i => i.Enabled) is { } first)
        {
            _suggestions.SelectedItem = first;
        }

        _change.Text = delete ? "Delete" : "Change";
        _changeAll.Enabled = !delete && !_target.ReadOnly;
        _change.Enabled = !_target.ReadOnly;
        _ignoreAll.Enabled = _add.Enabled = !delete;
    }

    private void Finish()
    {
        _current = null;
        Completed = true;
        Hide();
        if (ShowCompletionMessage)
        {
            XMessageBox.Show(
                Owner ?? _target.Control.FindForm(),
                ChangedCount > 0
                    ? $"The spelling check is complete. {ChangedCount} change{(ChangedCount == 1 ? "" : "s")} made."
                    : "The spelling check is complete.",
                "Spelling",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    public void IgnoreOnce()
    {
        if (_current is not { } e)
        {
            return;
        }

        _ignoredOnce.Add($"{e.Start}:{_word}");
        _cursor = e.Start;
        Next();
    }

    public void IgnoreAll()
    {
        if (_current is not { } e)
        {
            return;
        }

        _checker.IgnoreAll(_word);
        _cursor = e.Start;
        Next();
    }

    public void AddToDictionary()
    {
        if (_current is not { } e)
        {
            return;
        }

        _checker.AddToDictionary(_word);
        _cursor = e.Start;
        Next();
    }

    public void Change()
    {
        if (_current is not { } e || _target.ReadOnly)
        {
            return;
        }

        if (e.Action == SpellingAction.Delete)
        {
            // remove the repeated word and the space before it
            var text = _target.SearchText;
            int s = e.Start;
            int len = e.Length;
            if (s > 0 && text[s - 1] == ' ')
            {
                s--;
                len++;
            }

            _target.Select(s, len);
            _target.ReplaceSelection("");
            Shift(s, -len);
            _cursor = s;
        }
        else
        {
            var with = _changeTo.Text;
            _target.Select(e.Start, e.Length);
            _target.ReplaceSelection(with);
            Shift(e.Start, with.Length - e.Length);
            _cursor = e.Start + with.Length;
        }

        ChangedCount++;
        Next();
    }

    public void ChangeAll()
    {
        if (_current is not { } e || _target.ReadOnly)
        {
            return;
        }

        var with = _changeTo.Text;
        var rx = new Regex(@"(?<![\p{L}\p{Nd}_'’])" + Regex.Escape(_word) + @"(?![\p{L}\p{Nd}_'’])");
        var matches = rx.Matches(_target.SearchText).ToList();
        for (int i = matches.Count - 1; i >= 0; i--)
        {
            _target.Select(matches[i].Index, matches[i].Length);
            _target.ReplaceSelection(with);
        }

        int before = matches.Count(m => m.Index < e.Start);
        int shift = with.Length - _word.Length;
        _stopAt += matches.Count(m => m.Index < _stopAt) * shift;
        _cursor = e.Start + before * shift + with.Length;
        ChangedCount += matches.Count;
        Next();
    }

    /// <summary>
    /// Keeps the wrap stop point in place when text before it changes length.
    /// </summary>
    private void Shift(int at, int delta)
    {
        if (at < _stopAt)
        {
            _stopAt = Math.Max(0, _stopAt + delta);
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (!_checker.Checker.IsAvailable)
        {
            Hide();
            XMessageBox.Show(
                Owner,
                "Spell checking isn't available (no Windows spell checker for this language).",
                "Spelling",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            Close();
            return;
        }

        Next();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (_target.Control is { IsDisposed: false } c)
        {
            c.Focus();
        }

        base.OnFormClosed(e);
    }

    /// <summary>
    /// Runs the spelling dialog modally over a text control (text box, rich text box, XTextBox,
    /// XRichTextEditor). Returns the number of changes made, or -1 when the control can't be checked.
    /// </summary>
    public static int Check(XSpellChecker checker, Control control)
    {
        if (TextSearch.For(control) is not { } target)
        {
            return -1;
        }

        using var dlg = new XSpellingDialog(checker, target);
        dlg.ShowDialog(control.FindForm());
        return dlg.ChangedCount;
    }

    /// <summary>
    /// The sentence with the misspelled word in bold, underlined in the squiggle color.
    /// </summary>
}
