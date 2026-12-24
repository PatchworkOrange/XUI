using System.Text;

namespace XUI.Syntax;

public sealed partial class CodeDocument
{
    private readonly List<string> _lines;

    private readonly List<Edit> _undo;

    private readonly List<Edit> _redo;

    private int _savePoint;

    private int _group;

    private int _nextGroup;

    public string NewLine { get; set; }

    public int LineCount => _lines.Count;

    public string this[int line] => _lines[line];

    public IReadOnlyList<string> Lines => _lines;

    public int UndoLimit { get; set; }

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    public bool IsModified => _undo.Count != _savePoint;

    public string Text
    {
        get
        {
            StringBuilder stringBuilder = new();
            for (int i = 0; i < _lines.Count; i++)
            {
                if (i > 0)
                {
                    _ = stringBuilder.Append(NewLine);
                }

                _ = stringBuilder.Append(_lines[i]);
            }

            return stringBuilder.ToString();
        }
        set
        {
            value ??= "";

            NewLine = value.Contains("\r\n", StringComparison.Ordinal)
                ? "\r\n"
                : value.Contains('\n') ? "\n" : Environment.NewLine;
            int count = _lines.Count;
            _lines.Clear();
            _lines.AddRange(Split(value));
            _undo.Clear();
            _redo.Clear();
            _savePoint = 0;
            Changed?.Invoke(this, new DocumentChangedEventArgs(0, count - 1, _lines.Count - 1));
        }
    }

    public TextPos End => new(_lines.Count - 1, _lines[^1].Length);

    public event EventHandler<DocumentChangedEventArgs>? Changed;

    public void BeginGroup()
    {
        BreakUndoGroup();
        _group = ++_nextGroup;
    }

    public void EndGroup()
    {
        _group = 0;
        BreakUndoGroup();
    }

    public void MarkSaved()
    {
        _savePoint = _undo.Count;
    }

    public static string[] Split(string text)
    {
        return text.Split(["\r\n", "\n", "\r"], StringSplitOptions.None);
    }

    public TextPos Clamp(TextPos p)
    {
        int num = Math.Clamp(p.Line, 0, _lines.Count - 1);
        return new TextPos(num, Math.Clamp(p.Col, 0, _lines[num].Length));
    }

    public string GetText(TextPos a, TextPos b)
    {
        if (a > b)
        {
            (a, b) = (b, a);
        }

        a = Clamp(a);
        b = Clamp(b);
        if (a.Line == b.Line)
        {
            string text = _lines[a.Line];
            int col = a.Col;
            return text[col..b.Col];
        }

        StringBuilder stringBuilder = new(_lines[a.Line][a.Col..]);
        for (int i = a.Line + 1; i < b.Line; i++)
        {
            _ = stringBuilder.Append(NewLine).Append(_lines[i]);
        }

        _ = stringBuilder.Append(NewLine).Append(_lines[b.Line][..b.Col]);
        return stringBuilder.ToString();
    }

    public static TextPos EndOf(TextPos start, string text)
    {
        string[] array = Split(text);
        return (array.Length == 1)
            ? new TextPos(start.Line, start.Col + text.Length)
            : new TextPos(start.Line + array.Length - 1, array[^1].Length);
    }

    private TextPos ReplaceCore(TextPos a, TextPos b, string text)
    {
        if (a > b)
        {
            (a, b) = (b, a);
        }

        a = Clamp(a);
        b = Clamp(b);
        string text2 = _lines[a.Line][..a.Col];
        string text3 = _lines[b.Line][b.Col..];
        string[] array = Split(text);
        int num = b.Line - a.Line;
        _lines.RemoveRange(a.Line + 1, num);
        if (array.Length == 1)
        {
            _lines[a.Line] = text2 + array[0] + text3;
        }
        else
        {
            _lines[a.Line] = text2 + array[0];
            string[] array2 = new string[array.Length - 1];
            for (int i = 1; i < array.Length; i++)
            {
                array2[i - 1] = array[i];
            }

            array2[^1] += text3;
            _lines.InsertRange(a.Line + 1, array2);
        }

        Changed?.Invoke(this, new DocumentChangedEventArgs(a.Line, num, array.Length - 1));
        return (array.Length == 1)
            ? new TextPos(a.Line, a.Col + array[0].Length)
            : new TextPos(a.Line + array.Length - 1, array[^1].Length);
    }

    public TextPos Replace(TextPos a, TextPos b, string text, TextPos caretBefore, TextPos anchorBefore, bool mergeable = false)
    {
        if (a > b)
        {
            (a, b) = (b, a);
        }

        a = Clamp(a);
        b = Clamp(b);
        string text2 = GetText(a, b);
        TextPos textPos2 = ReplaceCore(a, b, text);
        _redo.Clear();

        // Keep an undo step for a saved position and for the first space in a run.
        if (mergeable && _group == 0 && text2.Length == 0 &&
            _undo.Count > 0 && _undo.Count != _savePoint &&
            _undo[^1] is { Mergeable: true, Removed.Length: 0 } edit &&
            EndOf(edit.Start, edit.Inserted) == a &&
            (text != " " || edit.Inserted.EndsWith(' ')))
        {
            _undo[^1] = edit with
            {
                Inserted = edit.Inserted + text,
                CaretAfter = textPos2,
                Mergeable = true
            };
            return textPos2;
        }

        _undo.Add(new Edit(a, text2, text, caretBefore, anchorBefore, textPos2)
        {
            Mergeable = mergeable && _group == 0,
            Group = _group
        });
        if (_undo.Count > UndoLimit)
        {
            _undo.RemoveAt(0);
            _savePoint--;
        }

        return textPos2;
    }

    public void BreakUndoGroup()
    {
        if (_undo.Count > 0)
        {
            _undo[^1].Mergeable = false;
        }
    }

    public (TextPos caret, TextPos anchor)? Undo()
    {
        if (_undo.Count == 0)
        {
            return null;
        }

        Edit edit;
        do
        {
            edit = _undo[^1];
            _undo.RemoveAt(_undo.Count - 1);
            ReplaceCore(edit.Start, EndOf(edit.Start, edit.Inserted), edit.Removed);
            _redo.Add(edit);
        }
        while (edit.Group != 0 && _undo.Count > 0 && _undo[^1].Group == edit.Group);

        return (edit.CaretBefore, edit.AnchorBefore);
    }

    public TextPos? Redo()
    {
        if (_redo.Count == 0)
        {
            return null;
        }

        Edit edit;
        do
        {
            edit = _redo[^1];
            _redo.RemoveAt(_redo.Count - 1);
            ReplaceCore(edit.Start, EndOf(edit.Start, edit.Removed), edit.Inserted);
            _undo.Add(edit with { });
        }
        while (edit.Group != 0 && _redo.Count > 0 && _redo[^1].Group == edit.Group);

        return edit.CaretAfter;
    }

    public CodeDocument()
    {
        _lines = [string.Empty];
        _undo = [];
        _redo = [];
        NewLine = Environment.NewLine;
        UndoLimit = 5000;
    }
}
