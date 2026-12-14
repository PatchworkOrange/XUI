namespace XUI.Renaming;

/// <summary>
/// One batch-rename rule. Parameter meaning depends on <see cref="Method"/>:
/// AddText (Text=prefix, Text2=suffix); RemoveText (Number3=mode 0 literal/1 at-position/
/// 2 first-N/3 last-N, Text=literal, Number1=start-or-count, Number2=count);
/// ReplaceText (Text=find, Text2=replacement, Flag1=regex, Flag2=match-case);
/// ChangeCase (Number1=0 lower/1 upper/2 title/3 sentence);
/// ChangeExtension (Text=new extension without dot, empty removes);
/// TrimSpaces (Flag1=collapse runs, Flag2=remove all spaces);
/// Numbering (Number1=start value, Number2=step, Number3=zero-pad digits,
/// Text=separator, Flag1=prepend instead of append);
/// Timestamp (Text=date format pattern, Text2=separator, Flag1=use creation time,
/// Flag2=prepend instead of append); RemoveAccents (no parameters).
/// </summary>
public sealed class RenameRule
{
    public RenameMethod Method
 { get; set; }

    public string Text { get; set; } = "";
    public string Text2 { get; set; } = "";

    public int Number1
 { get; set; }

    public int Number2 { get; set; } = 1;

    public int Number3
 { get; set; }

    public RenameScope Scope { get; set; } = RenameScope.Name;

    public bool Flag1
 { get; set; }

    public bool Flag2
 { get; set; }

    public RenameRule Clone() => new()
    {
        Method = Method,
        Text = Text,
        Text2 = Text2,
        Number1 = Number1,
        Number2 = Number2,
        Number3 = Number3,
        Scope = Scope,
        Flag1 = Flag1,
        Flag2 = Flag2,
    };

    public string Summary => Method switch
    {
        RenameMethod.AddText => $"Add \"{Text}\" … \"{Text2}\" ({Scope})",
        RenameMethod.RemoveText => Number3 switch
        {
            1 => $"Remove {Number2} char(s) at position {Number1}",
            2 => $"Remove first {Number1} char(s)",
            3 => $"Remove last {Number1} char(s)",
            _ => $"Remove \"{Text}\"",
        },
        RenameMethod.ReplaceText => $"Replace \"{Text}\" → \"{Text2}\"" + (Flag1 ? " (regex)" : ""),
        RenameMethod.ChangeCase => $"Case: {Number1 switch
        {
            0 => "lower",
            1 => "UPPER",
            2 => "Title",
            _ => "Sentence"
        }} ({Scope})",
        RenameMethod.ChangeExtension => Text.Length == 0 ? "Remove extension" : $"Extension → .{Text.TrimStart('.')}",
        RenameMethod.TrimSpaces => "Trim spaces" + (Flag2 ? " (remove all)" : Flag1 ? " (collapse)" : ""),
        RenameMethod.Numbering => $"Number from {Number1} step {Number2} pad {Number3}" + (Flag1 ? " (prepend)" : " (append)"),
        RenameMethod.Timestamp => $"Timestamp '{Text}'" + (Flag2 ? " (prepend)" : " (append)"),
        RenameMethod.RemoveAccents => "Remove accents/diacritics",
        _ => Method.ToString(),
    };
}
