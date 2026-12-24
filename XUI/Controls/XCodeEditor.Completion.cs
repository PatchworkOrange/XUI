using System.ComponentModel;
using System.Text.RegularExpressions;
using XUI.Syntax;

namespace XUI.Controls;

public partial class XCodeEditor
{
    private CompletionList? _completion;
    private bool _autoComplete = true;
    private Func<CodeCompletionContext, IEnumerable<CompletionItem>>? _completionProvider;

    [Category("Behavior"), DefaultValue(true), Description("Show the IntelliSense completion list automatically as you type. Ctrl+Space triggers it on demand.")]
    public bool AutoComplete
    {
        get => _autoComplete;
        set
        {
            _autoComplete = value;
            if (!value)
            {
                HideCompletion();
            }
        }
    }

    /// <summary>
    /// Supply your own completions (keywords, symbols, members…). When null, a built-in provider is used.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<CodeCompletionContext, IEnumerable<CompletionItem>>? CompletionProvider
    {
        get => _completionProvider;
        set => _completionProvider = value;
    }

    [Browsable(false)]
    public bool IsCompletionVisible => _completion is { Visible: true };

    private bool IsIdentifierChar(char c) => char.IsLetterOrDigit(c) || c == '_' || (_lang.IdentifierChars?.Contains(c) ?? false);

    private (int Start, string Prefix) CurrentWord()
    {
        string line = _doc[_caret.Line];
        int col = Math.Min(_caret.Col, line.Length);
        int start = col;
        while (start > 0 && IsIdentifierChar(line[start - 1]))
        {
            start--;
        }

        return (start, line[start..col]);
    }

    /// <summary>
    /// Opens the completion list on demand (Ctrl+Space).
    /// </summary>
    public void ShowCompletion() => ShowOrRefreshCompletion(true);

    private void ShowOrRefreshCompletion(bool explicitTrigger)
    {
        if (_readOnly || !Focused)
        {
            HideCompletion();
            return;
        }

        var (start, prefix) = CurrentWord();
        if (prefix.Length == 0 && !explicitTrigger)
        {
            HideCompletion();
            return;
        }

        var ctx = new CodeCompletionContext
        {
            Prefix = prefix,
            Caret = _caret,
            LineText = _doc[_caret.Line],
            Language = _lang,
            Document = _doc
        };
        var items = (_completionProvider?.Invoke(ctx) ?? DefaultCompletions(ctx)).ToList();
        if (items.Count == 0)
        {
            HideCompletion();
            return;
        }

        _completion ??= CreateCompletionList();
        _completion.SetItems(items);
        var anchor = PosToClient(new TextPos(_caret.Line, start));
        _completion.ShowAt(PointToScreen(new Point(anchor.X, anchor.Y + _lineH)), FindForm());
    }

    private CompletionList CreateCompletionList()
    {
        var list = new CompletionList();
        list.Committed += (_, _) => CommitCompletion();
        return list;
    }

    private void CommitCompletion()
    {
        if (_completion is not { Visible: true } || _completion.SelectedItem is not { } item)
        {
            HideCompletion();
            return;
        }

        var (start, _) = CurrentWord();
        HideCompletion();
        Replace(new TextPos(_caret.Line, start), _caret, item.Text);
        Focus();
    }

    private void HideCompletion() => _completion?.HideList();

    /// <summary>
    /// Built-in completions: the language's keywords/types/literals/builtins plus identifiers already in the document.
    /// </summary>
    private IEnumerable<CompletionItem> DefaultCompletions(CodeCompletionContext ctx)
    {
        var lang = ctx.Language;
        var cmp = lang.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var seen = new HashSet<string>(lang.CaseSensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
        var all = new List<CompletionItem>();

        void Add(IEnumerable<string>? words, CompletionItemKind kind, string detail)
        {
            if (words == null)
            {
                return;
            }

            foreach (var w in words)
            {
                if (w.Length > 0 && seen.Add(w))
                {
                    all.Add(new CompletionItem(w, kind, detail));
                }
            }
        }

        Add(lang.ControlKeywords, CompletionItemKind.Keyword, "keyword");
        Add(lang.Keywords, CompletionItemKind.Keyword, "keyword");
        Add(lang.Types, CompletionItemKind.Type, "type");
        Add(lang.Literals, CompletionItemKind.Literal, "literal");
        Add(lang.Builtins, CompletionItemKind.Function, "builtin");

        // identifiers already present in the document
        foreach (Match m in Regex.Matches(_doc.Text, @"[A-Za-z_][A-Za-z0-9_]{2,}"))
        {
            if (seen.Add(m.Value))
            {
                all.Add(new CompletionItem(m.Value, CompletionItemKind.Text));
            }

            if (all.Count > 4000)
            {
                break;
            }
        }

        string prefix = ctx.Prefix;
        IEnumerable<CompletionItem> result = all;
        if (prefix.Length > 0)
        {
            result = all.Where(it => it.Text.StartsWith(prefix, cmp) && !it.Text.Equals(prefix, cmp))
                        .Concat(all.Where(it => !it.Text.StartsWith(prefix, cmp) && it.Text.Contains(prefix, cmp)));
        }

        return result
            .OrderByDescending(it => prefix.Length > 0 && it.Text.StartsWith(prefix, cmp))
            .ThenBy(it => it.Text, lang.CaseSensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase)
            .Take(300);
    }
}
