namespace XUI.Syntax;

public sealed class LanguageDefinition
{
    public string Name { get; set; } = "Plain Text";

    public string[] Extensions { get; set; } = Array.Empty<string>();

    public string[] FileNames { get; set; } = Array.Empty<string>();

    public bool CaseSensitive { get; set; } = true;

    public string[] Keywords { get; set; } = Array.Empty<string>();

    public string[] ControlKeywords { get; set; } = Array.Empty<string>();

    public string[] Types { get; set; } = Array.Empty<string>();

    public string[] Literals { get; set; } = Array.Empty<string>();

    public string[] Builtins { get; set; } = Array.Empty<string>();

    public string[] LineComments { get; set; } = Array.Empty<string>();

    public BlockRule[] BlockComments { get; set; } = Array.Empty<BlockRule>();

    public StringRule[] Strings { get; set; } = Array.Empty<StringRule>();

    public RegexRule[] Rules { get; set; } = Array.Empty<RegexRule>();

    public string? Preprocessor
 { get; set; }

    public string? DecoratorPrefix
 { get; set; }

    public string? VariablePrefix
 { get; set; }

    public string IdentifierChars { get; set; } = "";

    public bool HighlightFunctions { get; set; } = true;

    public bool UppercaseIdentifiersAreTypes
 { get; set; }

    public bool Markup
 { get; set; }

    public string Operators { get; set; } = "+-*/%=<>!&|^~?:";

    public string BlockOpen { get; set; } = "{";

    public string BlockClose { get; set; } = "}";

    public string[] IndentAfter { get; set; } = Array.Empty<string>();

    public string[] AutoClosePairs { get; set; } = new string[5] { "()", "[]", "{}", "\"\"", "''" };

    public string Formatter { get; set; } = "braces";

    public string? ToggleCommentPrefix => LineComments.FirstOrDefault();

    public override string ToString()
    {
        return Name;
    }
}
