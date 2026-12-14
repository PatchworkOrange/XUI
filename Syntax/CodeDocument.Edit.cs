namespace XUI.Syntax;

public sealed partial class CodeDocument
{
    private sealed record Edit(
        TextPos Start,
        string Removed,
        string Inserted,
        TextPos CaretBefore,
        TextPos AnchorBefore,
        TextPos CaretAfter)
    {
        public bool Mergeable
 { get; set; }

        public int Group
 { get; init; }
    }
}
