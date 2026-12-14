using System.ComponentModel;
using XUI.Theming;

namespace XUI.Syntax;

[TypeConverter(typeof(ExpandableObjectConverter))]
public sealed class SyntaxPalette
{
    private readonly Color[] _c = new Color[Enum.GetValues<TokenKind>().Length];

    internal Action? Changed;

    public Color this[TokenKind k]
    {
        get
        {
            return _c[(int)k];
        }
        set
        {
            _c[(int)k] = value;
            Changed?.Invoke();
        }
    }

    public Color Keyword
    {
        get
        {
            return this[TokenKind.Keyword];
        }
        set
        {
            this[TokenKind.Keyword] = value;
        }
    }

    public Color ControlKeyword
    {
        get
        {
            return this[TokenKind.ControlKeyword];
        }
        set
        {
            this[TokenKind.ControlKeyword] = value;
        }
    }

    public Color Type
    {
        get
        {
            return this[TokenKind.Type];
        }
        set
        {
            this[TokenKind.Type] = value;
        }
    }

    public Color String
    {
        get
        {
            return this[TokenKind.String];
        }
        set
        {
            this[TokenKind.String] = value;
        }
    }

    public Color Char
    {
        get
        {
            return this[TokenKind.Char];
        }
        set
        {
            this[TokenKind.Char] = value;
        }
    }

    public Color Number
    {
        get
        {
            return this[TokenKind.Number];
        }
        set
        {
            this[TokenKind.Number] = value;
        }
    }

    public Color Comment
    {
        get
        {
            return this[TokenKind.Comment];
        }
        set
        {
            this[TokenKind.Comment] = value;
        }
    }

    public Color DocComment
    {
        get
        {
            return this[TokenKind.DocComment];
        }
        set
        {
            this[TokenKind.DocComment] = value;
        }
    }

    public Color Preprocessor
    {
        get
        {
            return this[TokenKind.Preprocessor];
        }
        set
        {
            this[TokenKind.Preprocessor] = value;
        }
    }

    public Color Operator
    {
        get
        {
            return this[TokenKind.Operator];
        }
        set
        {
            this[TokenKind.Operator] = value;
        }
    }

    public Color Punctuation
    {
        get
        {
            return this[TokenKind.Punctuation];
        }
        set
        {
            this[TokenKind.Punctuation] = value;
        }
    }

    public Color Function
    {
        get
        {
            return this[TokenKind.Function];
        }
        set
        {
            this[TokenKind.Function] = value;
        }
    }

    public Color Literal
    {
        get
        {
            return this[TokenKind.Literal];
        }
        set
        {
            this[TokenKind.Literal] = value;
        }
    }

    public Color Builtin
    {
        get
        {
            return this[TokenKind.Builtin];
        }
        set
        {
            this[TokenKind.Builtin] = value;
        }
    }

    public Color Variable
    {
        get
        {
            return this[TokenKind.Variable];
        }
        set
        {
            this[TokenKind.Variable] = value;
        }
    }

    public Color Decorator
    {
        get
        {
            return this[TokenKind.Decorator];
        }
        set
        {
            this[TokenKind.Decorator] = value;
        }
    }

    public Color Label
    {
        get
        {
            return this[TokenKind.Label];
        }
        set
        {
            this[TokenKind.Label] = value;
        }
    }

    public Color Tag
    {
        get
        {
            return this[TokenKind.Tag];
        }
        set
        {
            this[TokenKind.Tag] = value;
        }
    }

    public Color Attribute
    {
        get
        {
            return this[TokenKind.Attribute];
        }
        set
        {
            this[TokenKind.Attribute] = value;
        }
    }

    public Color AttributeValue
    {
        get
        {
            return this[TokenKind.AttributeValue];
        }
        set
        {
            this[TokenKind.AttributeValue] = value;
        }
    }

    public Color Heading
    {
        get
        {
            return this[TokenKind.Heading];
        }
        set
        {
            this[TokenKind.Heading] = value;
        }
    }

    public Color Emphasis
    {
        get
        {
            return this[TokenKind.Emphasis];
        }
        set
        {
            this[TokenKind.Emphasis] = value;
        }
    }

    public Color Link
    {
        get
        {
            return this[TokenKind.Link];
        }
        set
        {
            this[TokenKind.Link] = value;
        }
    }

    public Color Inserted
    {
        get
        {
            return this[TokenKind.Inserted];
        }
        set
        {
            this[TokenKind.Inserted] = value;
        }
    }

    public Color Deleted
    {
        get
        {
            return this[TokenKind.Deleted];
        }
        set
        {
            this[TokenKind.Deleted] = value;
        }
    }

    public Color Error
    {
        get
        {
            return this[TokenKind.Error];
        }
        set
        {
            this[TokenKind.Error] = value;
        }
    }

    [Browsable(false)]
    public bool IsCustomized => _c.Any((Color c) => !c.IsEmpty);

    public static SyntaxPalette VisualStudioDark { get; } = Make(
        (TokenKind.Keyword, "569CD6"),
        (TokenKind.ControlKeyword, "C586C0"),
        (TokenKind.Type, "4EC9B0"),
        (TokenKind.String, "CE9178"),
        (TokenKind.Char, "CE9178"),
        (TokenKind.Number, "B5CEA8"),
        (TokenKind.Comment, "6A9955"),
        (TokenKind.DocComment, "608B4E"),
        (TokenKind.Preprocessor, "9B9B9B"),
        (TokenKind.Operator, "D4D4D4"),
        (TokenKind.Punctuation, "D4D4D4"),
        (TokenKind.Function, "DCDCAA"),
        (TokenKind.Literal, "569CD6"),
        (TokenKind.Builtin, "4FC1FF"),
        (TokenKind.Variable, "9CDCFE"),
        (TokenKind.Decorator, "DCDCAA"),
        (TokenKind.Label, "C8C8C8"),
        (TokenKind.Tag, "569CD6"),
        (TokenKind.Attribute, "9CDCFE"),
        (TokenKind.AttributeValue, "CE9178"),
        (TokenKind.Heading, "569CD6"),
        (TokenKind.Emphasis, "D7BA7D"),
        (TokenKind.Link, "3794FF"),
        (TokenKind.Inserted, "6CCB5F"),
        (TokenKind.Deleted, "F1707B"),
        (TokenKind.Error, "F14C4C"));

    public static SyntaxPalette VisualStudioLight { get; } = Make(
        (TokenKind.Keyword, "0000FF"),
        (TokenKind.ControlKeyword, "8F08C4"),
        (TokenKind.Type, "2B91AF"),
        (TokenKind.String, "A31515"),
        (TokenKind.Char, "A31515"),
        (TokenKind.Number, "098658"),
        (TokenKind.Comment, "008000"),
        (TokenKind.DocComment, "808080"),
        (TokenKind.Preprocessor, "808080"),
        (TokenKind.Operator, "000000"),
        (TokenKind.Punctuation, "000000"),
        (TokenKind.Function, "74531F"),
        (TokenKind.Literal, "0000FF"),
        (TokenKind.Builtin, "0070C1"),
        (TokenKind.Variable, "001080"),
        (TokenKind.Decorator, "74531F"),
        (TokenKind.Label, "000000"),
        (TokenKind.Tag, "800000"),
        (TokenKind.Attribute, "E50000"),
        (TokenKind.AttributeValue, "0000FF"),
        (TokenKind.Heading, "0451A5"),
        (TokenKind.Emphasis, "795E26"),
        (TokenKind.Link, "006AB1"),
        (TokenKind.Inserted, "098658"),
        (TokenKind.Deleted, "A31515"),
        (TokenKind.Error, "CD3131"));

    public static SyntaxPalette Midnight { get; } = Make(
        (TokenKind.Keyword, "82AAFF"),
        (TokenKind.ControlKeyword, "C792EA"),
        (TokenKind.Type, "FFCB6B"),
        (TokenKind.String, "C3E88D"),
        (TokenKind.Char, "C3E88D"),
        (TokenKind.Number, "F78C6C"),
        (TokenKind.Comment, "5A6684"),
        (TokenKind.DocComment, "697098"),
        (TokenKind.Preprocessor, "89DDFF"),
        (TokenKind.Operator, "89DDFF"),
        (TokenKind.Punctuation, "89DDFF"),
        (TokenKind.Function, "82AAFF"),
        (TokenKind.Literal, "FF5370"),
        (TokenKind.Builtin, "FFCB6B"),
        (TokenKind.Variable, "F07178"),
        (TokenKind.Decorator, "C792EA"),
        (TokenKind.Label, "D6DEEB"),
        (TokenKind.Tag, "F07178"),
        (TokenKind.Attribute, "C792EA"),
        (TokenKind.AttributeValue, "C3E88D"),
        (TokenKind.Heading, "82AAFF"),
        (TokenKind.Emphasis, "FFCB6B"),
        (TokenKind.Link, "89DDFF"),
        (TokenKind.Inserted, "3DDC97"),
        (TokenKind.Deleted, "FF5C7A"),
        (TokenKind.Error, "FF5370"));

    public static SyntaxPalette SisterChristian { get; } = Make(
        (TokenKind.Keyword, "FF2E97"),
        (TokenKind.ControlKeyword, "FF57AC"),
        (TokenKind.Type, "2DE2E6"),
        (TokenKind.String, "FF8C42"),
        (TokenKind.Char, "FF8C42"),
        (TokenKind.Number, "FFD319"),
        (TokenKind.Comment, "8A6AA8"),
        (TokenKind.DocComment, "9A7CB8"),
        (TokenKind.Preprocessor, "C9A6E0"),
        (TokenKind.Operator, "FCE7FF"),
        (TokenKind.Punctuation, "C9A6E0"),
        (TokenKind.Function, "F9C80E"),
        (TokenKind.Literal, "FF2E97"),
        (TokenKind.Builtin, "2DE2E6"),
        (TokenKind.Variable, "FCE7FF"),
        (TokenKind.Decorator, "F9C80E"),
        (TokenKind.Label, "FCE7FF"),
        (TokenKind.Tag, "FF2E97"),
        (TokenKind.Attribute, "2DE2E6"),
        (TokenKind.AttributeValue, "FF8C42"),
        (TokenKind.Heading, "FF2E97"),
        (TokenKind.Emphasis, "FFD319"),
        (TokenKind.Link, "2DE2E6"),
        (TokenKind.Inserted, "2DE2E6"),
        (TokenKind.Deleted, "FF3860"),
        (TokenKind.Error, "FF3860"));

    public static SyntaxPalette WorldPaintedBlood { get; } = Make(
        (TokenKind.Keyword, "FF5555"),
        (TokenKind.ControlKeyword, "FF7A6E"),
        (TokenKind.Type, "E8C38E"),
        (TokenKind.String, "D9B38C"),
        (TokenKind.Char, "D9B38C"),
        (TokenKind.Number, "FF9F6E"),
        (TokenKind.Comment, "8A7262"),
        (TokenKind.DocComment, "9A8070"),
        (TokenKind.Preprocessor, "B3A08A"),
        (TokenKind.Operator, "EDE3D1"),
        (TokenKind.Punctuation, "B3A08A"),
        (TokenKind.Function, "F2D2A9"),
        (TokenKind.Literal, "FF5555"),
        (TokenKind.Builtin, "E8C38E"),
        (TokenKind.Variable, "EDE3D1"),
        (TokenKind.Decorator, "FF7A6E"),
        (TokenKind.Label, "EDE3D1"),
        (TokenKind.Tag, "FF5555"),
        (TokenKind.Attribute, "E8C38E"),
        (TokenKind.AttributeValue, "D9B38C"),
        (TokenKind.Heading, "FF5555"),
        (TokenKind.Emphasis, "F2D2A9"),
        (TokenKind.Link, "FF8A80"),
        (TokenKind.Inserted, "8FB573"),
        (TokenKind.Deleted, "FF5C5C"),
        (TokenKind.Error, "FF3030"));

    public static SyntaxPalette RustInPeace { get; } = Make(
        (TokenKind.Keyword, "E87A3A"),
        (TokenKind.ControlKeyword, "F29E5C"),
        (TokenKind.Type, "4FC1A6"),
        (TokenKind.String, "D9C27A"),
        (TokenKind.Char, "D9C27A"),
        (TokenKind.Number, "F2B33D"),
        (TokenKind.Comment, "6E8796"),
        (TokenKind.DocComment, "7C96A6"),
        (TokenKind.Preprocessor, "9DB2BE"),
        (TokenKind.Operator, "E6EDF0"),
        (TokenKind.Punctuation, "9DB2BE"),
        (TokenKind.Function, "8FD3E8"),
        (TokenKind.Literal, "E87A3A"),
        (TokenKind.Builtin, "4FC1A6"),
        (TokenKind.Variable, "E6EDF0"),
        (TokenKind.Decorator, "F29E5C"),
        (TokenKind.Label, "E6EDF0"),
        (TokenKind.Tag, "E87A3A"),
        (TokenKind.Attribute, "4FC1A6"),
        (TokenKind.AttributeValue, "D9C27A"),
        (TokenKind.Heading, "E87A3A"),
        (TokenKind.Emphasis, "F2B33D"),
        (TokenKind.Link, "8FD3E8"),
        (TokenKind.Inserted, "4FC1A6"),
        (TokenKind.Deleted, "FF6B5A"),
        (TokenKind.Error, "FF5A4A"));

    public static SyntaxPalette Matrix { get; } = Make(
        (TokenKind.Keyword, "00FF41"),
        (TokenKind.ControlKeyword, "7CFFB0"),
        (TokenKind.Type, "B8FF66"),
        (TokenKind.String, "E0FFE8"),
        (TokenKind.Char, "E0FFE8"),
        (TokenKind.Number, "D7FF3A"),
        (TokenKind.Comment, "2E8B4F"),
        (TokenKind.DocComment, "3A9E5E"),
        (TokenKind.Preprocessor, "66CC88"),
        (TokenKind.Operator, "9CFFB4"),
        (TokenKind.Punctuation, "3FBF6A"),
        (TokenKind.Function, "C8FFD6"),
        (TokenKind.Literal, "00FF41"),
        (TokenKind.Builtin, "B8FF66"),
        (TokenKind.Variable, "9CFFB4"),
        (TokenKind.Decorator, "7CFFB0"),
        (TokenKind.Label, "9CFFB4"),
        (TokenKind.Tag, "00FF41"),
        (TokenKind.Attribute, "B8FF66"),
        (TokenKind.AttributeValue, "E0FFE8"),
        (TokenKind.Heading, "00FF41"),
        (TokenKind.Emphasis, "D7FF3A"),
        (TokenKind.Link, "66FFCC"),
        (TokenKind.Inserted, "00FF41"),
        (TokenKind.Deleted, "FF3B3B"),
        (TokenKind.Error, "FF3B3B"));

    public static SyntaxPalette Electronic { get; } = Make(
        (TokenKind.Keyword, "00E5FF"),
        (TokenKind.ControlKeyword, "C77DFF"),
        (TokenKind.Type, "3DFFB0"),
        (TokenKind.String, "FFC46B"),
        (TokenKind.Char, "FFC46B"),
        (TokenKind.Number, "FFE14D"),
        (TokenKind.Comment, "7878A0"),
        (TokenKind.DocComment, "8888B0"),
        (TokenKind.Preprocessor, "A0A0C0"),
        (TokenKind.Operator, "EAEAF5"),
        (TokenKind.Punctuation, "A0A0C0"),
        (TokenKind.Function, "7DF9FF"),
        (TokenKind.Literal, "C77DFF"),
        (TokenKind.Builtin, "3DFFB0"),
        (TokenKind.Variable, "EAEAF5"),
        (TokenKind.Decorator, "C77DFF"),
        (TokenKind.Label, "EAEAF5"),
        (TokenKind.Tag, "00E5FF"),
        (TokenKind.Attribute, "C77DFF"),
        (TokenKind.AttributeValue, "FFC46B"),
        (TokenKind.Heading, "00E5FF"),
        (TokenKind.Emphasis, "FFE14D"),
        (TokenKind.Link, "7DF9FF"),
        (TokenKind.Inserted, "3DFFB0"),
        (TokenKind.Deleted, "FF4D8D"),
        (TokenKind.Error, "FF4D6A"));

    public static SyntaxPalette Paper { get; } = Make(
        (TokenKind.Keyword, "9A3412"),
        (TokenKind.ControlKeyword, "7E2E6E"),
        (TokenKind.Type, "2E6B5A"),
        (TokenKind.String, "5C7A1E"),
        (TokenKind.Char, "5C7A1E"),
        (TokenKind.Number, "A15C00"),
        (TokenKind.Comment, "7A7060"),
        (TokenKind.DocComment, "857A69"),
        (TokenKind.Preprocessor, "6B5F52"),
        (TokenKind.Operator, "2B2520"),
        (TokenKind.Punctuation, "4A4038"),
        (TokenKind.Function, "5A3E8C"),
        (TokenKind.Literal, "9A3412"),
        (TokenKind.Builtin, "2E6B5A"),
        (TokenKind.Variable, "2B2520"),
        (TokenKind.Decorator, "7E2E6E"),
        (TokenKind.Label, "2B2520"),
        (TokenKind.Tag, "9A3412"),
        (TokenKind.Attribute, "2E6B5A"),
        (TokenKind.AttributeValue, "5C7A1E"),
        (TokenKind.Heading, "9A3412"),
        (TokenKind.Emphasis, "A15C00"),
        (TokenKind.Link, "1F5E8C"),
        (TokenKind.Inserted, "3E7B32"),
        (TokenKind.Deleted, "B3261E"),
        (TokenKind.Error, "C62828"));

    public static SyntaxPalette HighContrast { get; } = Make(
        (TokenKind.Keyword, "1AEBFF"),
        (TokenKind.ControlKeyword, "FF8CFF"),
        (TokenKind.Type, "3FF23F"),
        (TokenKind.String, "FFB000"),
        (TokenKind.Char, "FFB000"),
        (TokenKind.Number, "FFFF00"),
        (TokenKind.Comment, "7CFC7C"),
        (TokenKind.DocComment, "7CFC7C"),
        (TokenKind.Preprocessor, "E0E0E0"),
        (TokenKind.Operator, "FFFFFF"),
        (TokenKind.Punctuation, "FFFFFF"),
        (TokenKind.Function, "FFFF00"),
        (TokenKind.Literal, "1AEBFF"),
        (TokenKind.Builtin, "3FF23F"),
        (TokenKind.Variable, "FFFFFF"),
        (TokenKind.Decorator, "FF8CFF"),
        (TokenKind.Label, "FFFFFF"),
        (TokenKind.Tag, "1AEBFF"),
        (TokenKind.Attribute, "FF8CFF"),
        (TokenKind.AttributeValue, "FFB000"),
        (TokenKind.Heading, "FFFF00"),
        (TokenKind.Emphasis, "FFB000"),
        (TokenKind.Link, "1AEBFF"),
        (TokenKind.Inserted, "3FF23F"),
        (TokenKind.Deleted, "FF6B6B"),
        (TokenKind.Error, "FF6B6B"));

    public void Reset()
    {
        Array.Clear(_c);
        Changed?.Invoke();
    }

    public SyntaxPalette Clone()
    {
        SyntaxPalette syntaxPalette = new SyntaxPalette();
        Array.Copy(_c, syntaxPalette._c, _c.Length);
        return syntaxPalette;
    }

    public override string ToString()
    {
        return IsCustomized ? "(Custom)" : "(Theme)";
    }

    private static SyntaxPalette Make(params (TokenKind k, string hex)[] colors)
    {
        SyntaxPalette syntaxPalette = new SyntaxPalette();
        for (int i = 0; i < colors.Length; i++)
        {
            var (tokenKind, hex) = colors[i];
            syntaxPalette._c[(int)tokenKind] = ColorUtil.Hex(hex);
        }

        return syntaxPalette;
    }

    public static SyntaxPalette ForTheme(XTheme t)
    {
        return t.Syntax ?? (t.IsDark ? VisualStudioDark : VisualStudioLight);
    }
}
