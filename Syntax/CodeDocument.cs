using System.Runtime.InteropServices;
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

    public string NewLine
 { get; set; }

    public int LineCount => _lines.Count;

    public string this[int line] => _lines[line];

    public IReadOnlyList<string> Lines => _lines;

    public int UndoLimit
 { get; set; }

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    public bool IsModified => _undo.Count != _savePoint;

    public string Text
    {
        get
        {
            StringBuilder stringBuilder = new StringBuilder();
            for (int i = 0; i < _lines.Count; i++)
            {
                if (i > 0)
                {
                    stringBuilder.Append(NewLine);
                }

                stringBuilder.Append(_lines[i]);
            }

            return stringBuilder.ToString();
        }
        set
        {
            if (value == null)
            {
                value = "";
            }

            int num = value.IndexOf("\r\n", StringComparison.Ordinal);
            CodeDocument codeDocument = this;
            string newLine;
            if (num >= 0)
            {
                newLine = "\r\n";
            }
            else
            {
                newLine = (value.Contains('\n') ? "\n" : Environment.NewLine);
            }

            codeDocument.NewLine = newLine;
            int count = _lines.Count;
            _lines.Clear();
            _lines.AddRange(Split(value));
            _undo.Clear();
            _redo.Clear();
            _savePoint = 0;
            Changed?.Invoke(this, new DocumentChangedEventArgs(0, count - 1, _lines.Count - 1));
        }
    }

    public TextPos End
    {
        get
        {
            int line = _lines.Count - 1;
            List<string> lines = _lines;
            return new TextPos(line, lines[lines.Count - 1].Length);
        }
    }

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
        return text.Split(new string[3] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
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
            TextPos textPos = b;
            b = a;
            a = textPos;
        }

        a = Clamp(a);
        b = Clamp(b);
        if (a.Line == b.Line)
        {
            string text = _lines[a.Line];
            int col = a.Col;
            return text.Substring(col, b.Col - col);
        }

        StringBuilder stringBuilder = new StringBuilder(_lines[a.Line].Substring(a.Col));
        for (int i = a.Line + 1; i < b.Line; i++)
        {
            stringBuilder.Append(NewLine).Append(_lines[i]);
        }

        stringBuilder.Append(NewLine).Append(_lines[b.Line].Substring(0, b.Col));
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
            TextPos textPos = b;
            b = a;
            a = textPos;
        }

        a = Clamp(a);
        b = Clamp(b);
        string text2 = _lines[a.Line].Substring(0, a.Col);
        string text3 = _lines[b.Line].Substring(b.Col);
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
            TextPos textPos = b;
            b = a;
            a = textPos;
        }

        a = Clamp(a);
        b = Clamp(b);
        string text2 = GetText(a, b);
        TextPos textPos2 = ReplaceCore(a, b, text);
        _redo.Clear();
        if (mergeable && _group == 0 && text2.Length == 0 && _undo.Count > 0)
        {
            List<Edit> undo = _undo;
            Edit edit = undo[undo.Count - 1];
            if ((object)edit != null && edit.Mergeable)
            {
                string removed = edit.Removed;
                if (removed != null
                    && removed.Length == 0
                    && EndOf(edit.Start, edit.Inserted) == a
                    && _undo.Count != _savePoint
                    && (!(text == " ") || edit.Inserted.EndsWith(' ')))
                {
                    List<Edit> undo2 = _undo;
                    undo2[undo2.Count - 1] = edit with
                    {
                        Inserted = edit.Inserted + text,
                        CaretAfter = textPos2
                    };
                    List<Edit> undo3 = _undo;
                    undo3[undo3.Count - 1].Mergeable = true;
                    goto IL_01bc;
                }
            }
        }

        _undo.Add(new Edit(a, text2, text, caretBefore, anchorBefore, textPos2)
        {
            Mergeable = (mergeable && _group == 0),
            Group = _group
        });
        if (_undo.Count > UndoLimit)
        {
            _undo.RemoveAt(0);
            _savePoint--;
        }

        goto IL_01bc;
    IL_01bc:
        return textPos2;
    }

    public void BreakUndoGroup()
    {
        if (_undo.Count > 0)
        {
            List<Edit> undo = _undo;
            undo[undo.Count - 1].Mergeable = false;
        }
    }

    public (TextPos caret, TextPos anchor)? Undo()
    {
        if (_undo.Count == 0)
        {
            return null;
        }

        Edit edit;
        List<Edit> undo2;
        do
        {
            List<Edit> undo = _undo;
            edit = undo[undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);
            ReplaceCore(edit.Start, EndOf(edit.Start, edit.Inserted), edit.Removed);
            _redo.Add(edit);
            if (edit.Group == 0 || _undo.Count <= 0)
            {
                break;
            }

            undo2 = _undo;
        }
        while (undo2[undo2.Count - 1].Group == edit.Group);
        return (edit.CaretBefore, edit.AnchorBefore);
    }

    public TextPos? Redo()
    {
        if (_redo.Count == 0)
        {
            return null;
        }

        bool flag = true;
        TextPos textPos = default;
        Edit edit;
        List<Edit> redo2;
        do
        {
            List<Edit> redo = _redo;
            edit = redo[redo.Count - 1];
            _redo.RemoveAt(_redo.Count - 1);
            ReplaceCore(edit.Start, EndOf(edit.Start, edit.Removed), edit.Inserted);
            _undo.Add(edit with
            {
            });
            if (flag)
            {
                textPos = edit.CaretAfter;
                flag = false;
            }

            if (edit.Group == 0 || _redo.Count <= 0)
            {
                break;
            }

            redo2 = _redo;
        }
        while (redo2[redo2.Count - 1].Group == edit.Group);
        return edit.CaretAfter;
    }

    public CodeDocument()
    {
        int num = 1;
        List<string> list = new List<string>(num);
        CollectionsMarshal.SetCount(list, num);
        CollectionsMarshal.AsSpan(list)[0] = "";
        _lines = list;
        _undo = new List<Edit>();
        _redo = new List<Edit>();
        NewLine = Environment.NewLine;
        UndoLimit = 5000;
    }
}
