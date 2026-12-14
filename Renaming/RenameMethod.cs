namespace XUI.Renaming;

/// <summary>
/// One batch-rename transformation kind.
/// </summary>
public enum RenameMethod
{
    AddText,
    RemoveText,
    ReplaceText,
    ChangeCase,
    ChangeExtension,
    TrimSpaces,
    Numbering,
    Timestamp,
    RemoveAccents,
}
