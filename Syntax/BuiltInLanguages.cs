namespace XUI.Syntax;

internal static class BuiltInLanguages
{
    private static readonly BlockRule CBlock = new BlockRule
    {
        Start = "/*",
        End = "*/"
    };

    private static readonly StringRule DQ = new StringRule
    {
        Start = "\"",
        End = "\""
    };

    private static readonly StringRule SQ = new StringRule
    {
        Start = "'",
        End = "'",
        Kind = TokenKind.Char
    };

    private static readonly StringRule SQStr = new StringRule
    {
        Start = "'",
        End = "'"
    };

    private static readonly StringRule Backtick = new StringRule
    {
        Start = "`",
        End = "`",
        Multiline = true
    };

    private const string CControl = "if else switch case default for while do break continue return goto";

    private static string[] W(string s)
    {
        return s.Split(new char[4] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
    }

    private static RegexRule R(string p, TokenKind k, bool lineStart = false, bool ic = false)
    {
        return new RegexRule
        {
            Pattern = p,
            Kind = k,
            LineStart = lineStart,
            IgnoreCase = ic
        };
    }

    public static IEnumerable<LanguageDefinition> All()
    {
        yield return new LanguageDefinition
        {
            Name = "C#",
            Extensions = new string[2] { ".cs", ".csx" },
            Preprocessor = "#",
            UppercaseIdentifiersAreTypes = true,
            ControlKeywords = W("if else switch case default for while do break continue return goto foreach throw try catch finally yield await when in"),
            Keywords = W("abstract as async base checked class const delegate enum event explicit extern fixed implicit interface internal is\n                lock namespace new operator out override params private protected public readonly record ref sealed sizeof stackalloc static struct\n                this typeof unchecked unsafe using virtual volatile get set init value var dynamic nameof global partial where select from orderby\n                group into join let on equals by ascending descending required scoped file with not and or managed unmanaged notnull add remove args field"),
            Types = W("bool byte sbyte char decimal double float int uint nint nuint long ulong short ushort object string void"),
            Literals = W("true false null"),
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1] { CBlock },
            DecoratorPrefix = null,
            Strings = new StringRule[5]
            {
                new StringRule
                {
                    Start = "\"\"\"",
                    End = "\"\"\"",
                    Escape = "",
                    Multiline = true,
                    Prefixes = "$"
                },
                new StringRule
                {
                    Start = "@\"",
                    End = "\"",
                    Escape = "",
                    DoubledEndEscapes = true,
                    Multiline = true,
                    Prefixes = "$"
                },
                new StringRule
                {
                    Start = "$@\"",
                    End = "\"",
                    Escape = "",
                    DoubledEndEscapes = true,
                    Multiline = true
                },
                new StringRule
                {
                    Start = "\"",
                    End = "\"",
                    Prefixes = "$"
                },
                SQ
            }
        };
        yield return new LanguageDefinition
        {
            Name = "Visual Basic",
            Extensions = new string[5] { ".vb", ".vbs", ".bas", ".cls", ".frm" },
            CaseSensitive = false,
            Preprocessor = "#",
            Formatter = "none",
            ControlKeywords = W("If Then Else ElseIf End Select Case For Each Next While Wend Do Loop Until Exit Return GoTo Try Catch Finally Throw Continue Using With"),
            Keywords = W("AddHandler AddressOf Alias And AndAlso As ByRef ByVal Call Class Const Declare Default Delegate Dim DirectCast Enum Erase Error Event\n                Friend Function Get GetType Global Handles Implements Imports In Inherits Interface Is IsNot Let Lib Like Me Mod Module MustInherit MustOverride\n                MyBase MyClass Namespace Narrowing New Not NotInheritable NotOverridable Of On Operator Option Optional Or OrElse Overloads Overridable Overrides\n                ParamArray Partial Private Property Protected Public RaiseEvent ReadOnly ReDim RemoveHandler Resume Set Shadows Shared Static Step Stop Structure\n                Sub SyncLock To TryCast TypeOf Widening WithEvents WriteOnly Xor Async Await Iterator Yield"),
            Types = W("Boolean Byte Char Date Decimal Double Integer Long Object SByte Short Single String UInteger ULong UShort"),
            Literals = W("True False Nothing"),
            LineComments = new string[1] { "'" },
            Rules = new RegexRule[1] { R("REM\\b.*", TokenKind.Comment, lineStart: false, ic: true) },
            Strings = new StringRule[1]
            {
                new StringRule
                {
                    Start = "\"",
                    End = "\"",
                    Escape = "",
                    DoubledEndEscapes = true,
                    Prefixes = "$"
                }
            },
            AutoClosePairs = new string[2] { "()", "\"\"" }
        };
        string cTypes = "auto char double float int long short signed unsigned void bool _Bool size_t int8_t int16_t int32_t int64_t uint8_t uint16_t uint32_t uint64_t wchar_t";
        yield return new LanguageDefinition
        {
            Name = "C",
            Extensions = new string[2] { ".c", ".h" },
            Preprocessor = "#",
            ControlKeywords = W("if else switch case default for while do break continue return goto"),
            Keywords = W("const enum extern inline register restrict sizeof static struct typedef union volatile _Alignas _Alignof _Atomic _Generic _Noreturn _Static_assert _Thread_local"),
            Types = W(cTypes),
            Literals = W("NULL true false"),
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[2] { DQ, SQ }
        };
        yield return new LanguageDefinition
        {
            Name = "C++",
            Extensions = new string[11]
            {
                ".cpp", ".cc", ".cxx", ".c++", ".hpp", ".hh", ".hxx", ".h++", ".ino", ".ipp",
                ".tpp"
            },
            Preprocessor = "#",
            ControlKeywords = W("if else switch case default for while do break continue return goto try catch throw co_await co_return co_yield"),
            Keywords = W("alignas alignof asm class concept const consteval constexpr constinit const_cast decltype delete dynamic_cast enum explicit export extern\n                final friend inline mutable namespace new noexcept operator override private protected public register reinterpret_cast requires sizeof static\n                static_assert static_cast struct template this thread_local typedef typeid typename union using virtual volatile"),
            Types = W(cTypes + " char8_t char16_t char32_t std string vector map set unique_ptr shared_ptr"),
            Literals = W("nullptr NULL true false"),
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[3]
            {
                new StringRule
                {
                    Start = "R\"(",
                    End = ")\"",
                    Escape = "",
                    Multiline = true,
                    Prefixes = "uU8L"
                },
                new StringRule
                {
                    Start = "\"",
                    End = "\"",
                    Prefixes = "uU8L"
                },
                SQ
            }
        };
        yield return new LanguageDefinition
        {
            Name = "Java",
            Extensions = new string[1] { ".java" },
            DecoratorPrefix = "@",
            UppercaseIdentifiersAreTypes = true,
            ControlKeywords = W("if else switch case default for while do break continue return goto try catch finally throw yield"),
            Keywords = W("abstract assert class const enum extends final implements import instanceof interface native new package private protected public\n                record sealed permits non-sealed static strictfp super synchronized this throws transient var volatile"),
            Types = W("boolean byte char double float int long short void String Object"),
            Literals = W("true false null"),
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[3]
            {
                new StringRule
                {
                    Start = "\"\"\"",
                    End = "\"\"\"",
                    Multiline = true
                },
                DQ,
                SQ
            }
        };
        yield return new LanguageDefinition
        {
            Name = "Kotlin",
            Extensions = new string[2] { ".kt", ".kts" },
            DecoratorPrefix = "@",
            UppercaseIdentifiersAreTypes = true,
            ControlKeywords = W("if else when for while do break continue return throw try catch finally"),
            Keywords = W("as class fun in interface is object package super this typealias typeof val var abstract actual annotation companion const crossinline data\n                enum expect external final infix inline inner internal lateinit noinline open operator out override private protected public reified sealed\n                suspend tailrec vararg by constructor delegate dynamic field file get import init param property receiver set setparam where"),
            Types = W("Any Boolean Byte Char Double Float Int Long Nothing Short String Unit Array List Map Set"),
            Literals = W("true false null"),
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[3]
            {
                new StringRule
                {
                    Start = "\"\"\"",
                    End = "\"\"\"",
                    Escape = "",
                    Multiline = true
                },
                DQ,
                SQ
            }
        };
        string jsKw = "async class const debugger delete export extends from function get import in instanceof let new of set static super this typeof var void\n                     with yield as";
        yield return new LanguageDefinition
        {
            Name = "JavaScript",
            Extensions = new string[4] { ".js", ".mjs", ".cjs", ".jsx" },
            DecoratorPrefix = "@",
            IdentifierChars = "$",
            ControlKeywords = W("if else switch case default for while do break continue return goto try catch finally throw await"),
            Keywords = W(jsKw),
            Literals = W("true false null undefined NaN Infinity"),
            Builtins = W("console window document Math JSON Promise Array Object String Number Boolean Map Set Symbol Date RegExp Error globalThis require module exports"),
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[3] { Backtick, DQ, SQStr },
            AutoClosePairs = new string[6] { "()", "[]", "{}", "\"\"", "''", "``" }
        };
        yield return new LanguageDefinition
        {
            Name = "TypeScript",
            Extensions = new string[4] { ".ts", ".tsx", ".mts", ".cts" },
            DecoratorPrefix = "@",
            IdentifierChars = "$",
            UppercaseIdentifiersAreTypes = true,
            ControlKeywords = W("if else switch case default for while do break continue return goto try catch finally throw await"),
            Keywords = W(jsKw + " abstract declare enum implements interface keyof namespace private protected public readonly type infer is asserts satisfies override module"),
            Types = W("any boolean never number object string symbol unknown void bigint"),
            Literals = W("true false null undefined NaN Infinity"),
            Builtins = W("console window document Math JSON Promise Array Object String Number Boolean Map Set Record Partial Readonly"),
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[3] { Backtick, DQ, SQStr },
            AutoClosePairs = new string[6] { "()", "[]", "{}", "\"\"", "''", "``" }
        };
        yield return new LanguageDefinition
        {
            Name = "Python",
            Extensions = new string[4] { ".py", ".pyw", ".pyi", ".pyx" },
            FileNames = new string[1] { "SConstruct" },
            DecoratorPrefix = "@",
            Formatter = "indent",
            IndentAfter = new string[1] { ":" },
            BlockOpen = "",
            BlockClose = "",
            ControlKeywords = W("if elif else for while break continue return try except finally raise with yield await pass match case"),
            Keywords = W("and as assert async class def del from global import in is lambda nonlocal not or"),
            Literals = W("True False None"),
            Builtins = W("self cls print len range enumerate zip map filter open int str float list dict set tuple bool type isinstance super object"),
            LineComments = new string[1] { "#" },
            Strings = new StringRule[4]
            {
                new StringRule
                {
                    Start = "\"\"\"",
                    End = "\"\"\"",
                    Multiline = true,
                    Prefixes = "rRbBfFuU"
                },
                new StringRule
                {
                    Start = "'''",
                    End = "'''",
                    Multiline = true,
                    Prefixes = "rRbBfFuU"
                },
                new StringRule
                {
                    Start = "\"",
                    End = "\"",
                    Prefixes = "rRbBfFuU"
                },
                new StringRule
                {
                    Start = "'",
                    End = "'",
                    Prefixes = "rRbBfFuU"
                }
            }
        };
        yield return new LanguageDefinition
        {
            Name = "Go",
            Extensions = new string[1] { ".go" },
            ControlKeywords = W("if else switch case default for break continue return goto fallthrough select defer go"),
            Keywords = W("chan const func import interface map package range struct type var"),
            Types = W("bool byte complex64 complex128 error float32 float64 int int8 int16 int32 int64 rune string uint uint8 uint16 uint32 uint64 uintptr any"),
            Literals = W("true false nil iota"),
            Builtins = W("append cap close copy delete len make new panic print println recover"),
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[3]
            {
                new StringRule
                {
                    Start = "`",
                    End = "`",
                    Escape = "",
                    Multiline = true
                },
                DQ,
                SQ
            }
        };
        yield return new LanguageDefinition
        {
            Name = "Rust",
            Extensions = new string[1] { ".rs" },
            UppercaseIdentifiersAreTypes = true,
            ControlKeywords = W("if else match for while loop break continue return yield await"),
            Keywords = W("as async const crate dyn enum extern fn impl in let mod move mut pub ref self Self static struct super trait type unsafe use where macro_rules"),
            Types = W("bool char f32 f64 i8 i16 i32 i64 i128 isize str u8 u16 u32 u64 u128 usize String Vec Option Result Box"),
            Literals = W("true false None Some Ok Err"),
            Rules = new RegexRule[3]
            {
                R("'[a-zA-Z_]\\w*(?!')", TokenKind.Type),
                R("#!?\\[[^\\]]*\\]", TokenKind.Decorator),
                R("[a-zA-Z_]\\w*!", TokenKind.Function)
            },
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[3]
            {
                new StringRule
                {
                    Start = "r#\"",
                    End = "\"#",
                    Escape = "",
                    Multiline = true,
                    Prefixes = "b"
                },
                new StringRule
                {
                    Start = "\"",
                    End = "\"",
                    Multiline = true,
                    Prefixes = "b"
                },
                SQ
            },
            AutoClosePairs = new string[4] { "()", "[]", "{}", "\"\"" }
        };
        yield return new LanguageDefinition
        {
            Name = "Swift",
            Extensions = new string[1] { ".swift" },
            DecoratorPrefix = "@",
            UppercaseIdentifiersAreTypes = true,
            ControlKeywords = W("if else guard switch case default for while repeat break continue return throw do try catch defer fallthrough where in"),
            Keywords = W("associatedtype class deinit enum extension fileprivate func import init inout internal let open operator private protocol public rethrows\n                static struct subscript typealias var async await actor some any final lazy mutating override required weak unowned convenience dynamic indirect"),
            Types = W("Int Double Float String Bool Character Array Dictionary Set Optional Any AnyObject Void"),
            Literals = W("true false nil self Self super"),
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[2]
            {
                new StringRule
                {
                    Start = "\"\"\"",
                    End = "\"\"\"",
                    Multiline = true
                },
                DQ
            }
        };
        yield return new LanguageDefinition
        {
            Name = "PHP",
            Extensions = new string[3] { ".php", ".phtml", ".php8" },
            VariablePrefix = "$",
            CaseSensitive = false,
            Preprocessor = null,
            ControlKeywords = W("if else elseif switch case default for foreach while do break continue return throw try catch finally match yield endif endforeach endwhile"),
            Keywords = W("abstract and array as class clone const declare echo enum extends final fn function global goto implements include include_once instanceof\n                insteadof interface isset list namespace new or print private protected public readonly require require_once static trait unset use var xor"),
            Types = W("int float bool string void mixed never object iterable callable self parent"),
            Literals = W("true false null"),
            Rules = new RegexRule[1] { R("<\\?php|<\\?=|\\?>", TokenKind.Preprocessor) },
            LineComments = new string[2] { "//", "#" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[2] { DQ, SQStr }
        };
        yield return new LanguageDefinition
        {
            Name = "Ruby",
            Extensions = new string[4] { ".rb", ".rake", ".gemspec", ".ru" },
            FileNames = new string[2] { "Rakefile", "Gemfile" },
            Formatter = "none",
            ControlKeywords = W("if elsif else unless case when while until for break next redo retry return yield begin rescue ensure raise then do end"),
            Keywords = W("alias and class def defined? module not or self super undef BEGIN END __FILE__ __LINE__ require require_relative include extend attr_accessor attr_reader attr_writer private protected public lambda proc"),
            Literals = W("true false nil"),
            IdentifierChars = "?!",
            Rules = new RegexRule[2]
            {
                R("@@?\\w+|\\$\\w+", TokenKind.Variable),
                R(":[a-zA-Z_]\\w*[?!]?", TokenKind.Literal)
            },
            LineComments = new string[1] { "#" },
            BlockComments = new BlockRule[1]
            {
                new BlockRule
                {
                    Start = "=begin",
                    End = "=end"
                }
            },
            Strings = new StringRule[3] { DQ, SQStr, Backtick },
            IndentAfter = new string[2] { "do", "then" }
        };
        yield return new LanguageDefinition
        {
            Name = "SQL",
            Extensions = new string[5] { ".sql", ".ddl", ".dml", ".psql", ".pgsql" },
            CaseSensitive = false,
            VariablePrefix = "@",
            Formatter = "none",
            HighlightFunctions = true,
            ControlKeywords = W("BEGIN END IF ELSE WHILE RETURN CASE WHEN THEN TRY CATCH GOTO BREAK CONTINUE"),
            Keywords = W("ADD ALL ALTER AND ANY AS ASC BACKUP BETWEEN BY CASCADE CHECK COLUMN COMMIT CONSTRAINT CREATE CROSS DATABASE DEFAULT DELETE DESC DISTINCT\n                DROP EXEC EXECUTE EXISTS FOREIGN FROM FULL FUNCTION GRANT GROUP HAVING IN INDEX INNER INSERT INTERSECT INTO IS JOIN KEY LEFT LIKE LIMIT MERGE NOT\n                NULL OFFSET ON OR ORDER OUTER OVER PARTITION PRIMARY PROCEDURE REFERENCES REPLACE REVOKE RIGHT ROLLBACK ROWNUM SELECT SET TABLE TOP TRANSACTION\n                TRIGGER TRUNCATE UNION UNIQUE UPDATE USE VALUES VIEW WHERE WITH DECLARE FETCH NEXT ROWS ONLY RETURNS OUTPUT"),
            Types = W("BIGINT BINARY BIT BOOLEAN CHAR DATE DATETIME DATETIME2 DECIMAL FLOAT INT INTEGER MONEY NCHAR NUMERIC NVARCHAR REAL SMALLINT TEXT TIME TIMESTAMP TINYINT UNIQUEIDENTIFIER VARBINARY VARCHAR XML JSON SERIAL"),
            Literals = W("TRUE FALSE"),
            Builtins = W("COUNT SUM AVG MIN MAX COALESCE ISNULL CAST CONVERT GETDATE NOW LEN SUBSTRING UPPER LOWER ROW_NUMBER RANK"),
            Rules = new RegexRule[1] { R("\\[[^\\]]*\\]", TokenKind.Variable) },
            LineComments = new string[1] { "--" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[2]
            {
                new StringRule
                {
                    Start = "'",
                    End = "'",
                    Escape = "",
                    DoubledEndEscapes = true,
                    Prefixes = "N"
                },
                new StringRule
                {
                    Start = "\"",
                    End = "\"",
                    Escape = "",
                    Kind = TokenKind.Variable
                }
            },
            AutoClosePairs = new string[2] { "()", "''" }
        };
        yield return new LanguageDefinition
        {
            Name = "HTML",
            Extensions = new string[8] { ".html", ".htm", ".xhtml", ".shtml", ".cshtml", ".razor", ".vue", ".svelte" },
            Markup = true,
            CaseSensitive = false,
            Formatter = "none",
            BlockComments = new BlockRule[1]
            {
                new BlockRule
                {
                    Start = "<!--",
                    End = "-->"
                }
            },
            AutoClosePairs = new string[3] { "\"\"", "''", "<>" }
        };
        yield return new LanguageDefinition
        {
            Name = "XML",
            Extensions = new string[22]
            {
                ".xml", ".xaml", ".axaml", ".csproj", ".vbproj", ".fsproj", ".vcxproj", ".props", ".targets", ".config",
                ".resx", ".svg", ".xsd", ".xsl", ".xslt", ".nuspec", ".manifest", ".plist", ".slnx", ".wsdl",
                ".rss", ".kml"
            },
            Markup = true,
            Formatter = "xml",
            BlockComments = new BlockRule[2]
            {
                new BlockRule
                {
                    Start = "<!--",
                    End = "-->"
                },
                new BlockRule
                {
                    Start = "<![CDATA[",
                    End = "]]>",
                    Kind = TokenKind.String
                }
            },
            AutoClosePairs = new string[2] { "\"\"", "''" }
        };
        yield return new LanguageDefinition
        {
            Name = "CSS",
            Extensions = new string[4] { ".css", ".scss", ".sass", ".less" },
            HighlightFunctions = true,
            IdentifierChars = "-",
            VariablePrefix = "$",
            Rules = new RegexRule[7]
            {
                R("@[\\w-]+", TokenKind.Keyword),
                R("#[0-9a-fA-F]{3,8}\\b", TokenKind.Number),
                R("--[\\w-]+", TokenKind.Variable),
                R("[a-zA-Z-]+(?=\\s*:[^:])", TokenKind.Attribute),
                R("[.#][a-zA-Z_][\\w-]*", TokenKind.Type),
                R("::?[a-zA-Z-]+", TokenKind.Decorator),
                R("!important", TokenKind.ControlKeyword)
            },
            Literals = W("inherit initial unset auto none transparent currentColor"),
            BlockComments = new BlockRule[1] { CBlock },
            LineComments = Array.Empty<string>(),
            Strings = new StringRule[2] { DQ, SQStr },
            Operators = "+>~*=:"
        };
        yield return new LanguageDefinition
        {
            Name = "JSON",
            Extensions = new string[9] {
                ".json",
                ".jsonc",
                ".json5",
                ".geojson",
                ".webmanifest",
                ".har",
                ".sarif",
                ".babelrc",
                ".eslintrc" },
            Formatter = "json",
            HighlightFunctions = false,
            Rules = new RegexRule[1] { R("\"(?:[^\"\\\\]|\\\\.)*\"(?=\\s*:)", TokenKind.Attribute) },
            Literals = W("true false null"),
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[1] { DQ },
            Operators = ":",
            AutoClosePairs = new string[3] { "[]", "{}", "\"\"" }
        };
        yield return new LanguageDefinition
        {
            Name = "YAML",
            Extensions = new string[2] { ".yml", ".yaml" },
            Formatter = "none",
            HighlightFunctions = false,
            BlockOpen = "",
            BlockClose = "",
            Rules = new RegexRule[4]
            {
                R("(---|\\.\\.\\.)\\s*$", TokenKind.Keyword, lineStart: true),
                R("[&*][\\w-]+", TokenKind.Variable),
                R("!!?[\\w/]+", TokenKind.Type),
                R("(?:-\\s+)?[^\\s:#'\"\\-][^:#]*?(?=:(\\s|$))", TokenKind.Attribute)
            },
            Literals = W("true false null yes no on off True False Null ~"),
            LineComments = new string[1] { "#" },
            Strings = new StringRule[2]
            {
                DQ,
                new StringRule
                {
                    Start = "'",
                    End = "'",
                    Escape = "",
                    DoubledEndEscapes = true
                }
            },
            Operators = ":-|>"
        };
        yield return new LanguageDefinition
        {
            Name = "Markdown",
            Extensions = new string[4] { ".md", ".markdown", ".mdx", ".mkd" },
            Formatter = "none",
            HighlightFunctions = false,
            Operators = "",
            BlockOpen = "",
            BlockClose = "",
            BlockComments = new BlockRule[2]
            {
                new BlockRule
                {
                    Start = "```",
                    End = "```",
                    Kind = TokenKind.String
                },
                new BlockRule
                {
                    Start = "<!--",
                    End = "-->"
                }
            },
            Rules = new RegexRule[9]
            {
                R("#{1,6}\\s.*", TokenKind.Heading, lineStart: true),
                R(">.*", TokenKind.Comment, lineStart: true),
                R("(?:[-*+]|\\d+\\.)\\s", TokenKind.Keyword, lineStart: true),
                R("(?:-{3,}|\\*{3,}|_{3,})\\s*$", TokenKind.Keyword, lineStart: true),
                R("`[^`]+`", TokenKind.String),
                R("(\\*\\*|__)(?=\\S).+?(?<=\\S)\\1", TokenKind.Emphasis),
                R("(\\*|_)(?=\\S).+?(?<=\\S)\\1", TokenKind.Emphasis),
                R("!?\\[[^\\]]*\\]\\([^)]*\\)", TokenKind.Link),
                R("<https?://[^>]+>", TokenKind.Link)
            },
            AutoClosePairs = new string[3] { "()", "[]", "``" }
        };
        yield return new LanguageDefinition
        {
            Name = "PowerShell",
            Extensions = new string[3] { ".ps1", ".psm1", ".psd1" },
            CaseSensitive = false,
            VariablePrefix = "$",
            IdentifierChars = "-",
            ControlKeywords = W("if elseif else switch for foreach while do until break continue return throw try catch finally exit trap"),
            Keywords = W("begin class data dynamicparam end enum filter function hidden in param process static using workflow parallel sequence inlinescript configuration"),
            Literals = W("$true $false $null"),
            Types = W("[string] [int] [bool] [array] [hashtable]"),
            Rules = new RegexRule[3]
            {
                R("[A-Z][a-z]+-[A-Z]\\w*", TokenKind.Function),
                R("-[a-zA-Z]+\\b", TokenKind.Attribute),
                R("\\[[\\w.]+(\\[\\])?\\]", TokenKind.Type)
            },
            LineComments = new string[1] { "#" },
            BlockComments = new BlockRule[1]
            {
                new BlockRule
                {
                    Start = "<#",
                    End = "#>"
                }
            },
            Strings = new StringRule[4]
            {
                new StringRule
                {
                    Start = "@\"",
                    End = "\"@",
                    Escape = "",
                    Multiline = true
                },
                new StringRule
                {
                    Start = "@'",
                    End = "'@",
                    Escape = "",
                    Multiline = true
                },
                new StringRule
                {
                    Start = "\"",
                    End = "\"",
                    Escape = "`"
                },
                new StringRule
                {
                    Start = "'",
                    End = "'",
                    Escape = "",
                    DoubledEndEscapes = true
                }
            }
        };
        yield return new LanguageDefinition
        {
            Name = "Shell",
            Extensions = new string[5] { ".sh", ".bash", ".zsh", ".ksh", ".fish" },
            FileNames = new string[4] { ".bashrc", ".zshrc", ".profile", ".bash_profile" },
            VariablePrefix = "$",
            Formatter = "none",
            ControlKeywords = W("if then else elif fi case esac for while until do done break continue return exit in select function"),
            Keywords = W("local export readonly declare typeset unset shift source alias eval exec trap set"),
            Builtins = W("echo printf read cd pwd ls cat grep sed awk find test true false mkdir rm cp mv chmod chown sudo"),
            Rules = new RegexRule[2]
            {
                R("\\$\\{[^}]*\\}|\\$[0-9#?@*$!-]", TokenKind.Variable),
                R("^#!.*", TokenKind.Preprocessor, lineStart: true)
            },
            LineComments = new string[1] { "#" },
            Strings = new StringRule[3]
            {
                DQ,
                new StringRule
                {
                    Start = "'",
                    End = "'",
                    Escape = ""
                },
                Backtick
            },
            HighlightFunctions = false
        };
        yield return new LanguageDefinition
        {
            Name = "Batch",
            Extensions = new string[2] { ".bat", ".cmd" },
            CaseSensitive = false,
            Formatter = "none",
            HighlightFunctions = false,
            Operators = "=<>|&@",
            ControlKeywords = W("if else for in do goto call exit not exist defined errorlevel"),
            Keywords = W("echo set setlocal endlocal shift pause start cd pushd popd rem title cls copy del move md mkdir rd type off on"),
            Rules = new RegexRule[3]
            {
                R("(?:rem\\b|::).*", TokenKind.Comment, lineStart: true, ic: true),
                R(":\\w+", TokenKind.Label, lineStart: true),
                R("%%?~?[\\w:]+%?|![\\w]+!", TokenKind.Variable)
            },
            Strings = new StringRule[1]
            {
                new StringRule
                {
                    Start = "\"",
                    End = "\"",
                    Escape = ""
                }
            },
            AutoClosePairs = new string[2] { "()", "\"\"" }
        };
        yield return new LanguageDefinition
        {
            Name = "Lua",
            Extensions = new string[1] { ".lua" },
            Formatter = "none",
            ControlKeywords = W("if then else elseif end for while do repeat until break return goto in"),
            Keywords = W("and function local not or"),
            Literals = W("true false nil"),
            Builtins = W("print pairs ipairs type tostring tonumber require setmetatable getmetatable table string math os io coroutine error assert pcall select"),
            BlockComments = new BlockRule[1]
            {
                new BlockRule
                {
                    Start = "--[[",
                    End = "]]"
                }
            },
            LineComments = new string[1] { "--" },
            Strings = new StringRule[3]
            {
                new StringRule
                {
                    Start = "[[",
                    End = "]]",
                    Escape = "",
                    Multiline = true
                },
                DQ,
                SQStr
            },
            IndentAfter = new string[2] { "then", "do" }
        };
        yield return new LanguageDefinition
        {
            Name = "Pascal / Delphi",
            Extensions = new string[8] { ".pas", ".dpr", ".dpk", ".lpr", ".pp", ".lpk", ".dfm", ".lfm" },
            CaseSensitive = false,
            Formatter = "none",
            ControlKeywords = W("if then else case of for to downto do while repeat until begin end try except finally raise exit break continue with"),
            Keywords = W("and array as asm class const constructor destructor dispinterface div file function goto implementation in inherited initialization finalization\n                inline interface is label library mod nil not object or out packed procedure program property record resourcestring set shl shr string threadvar type\n                unit uses var xor private protected public published strict override virtual abstract overload reintroduce static default read write message"),
            Types = W("Integer Cardinal ShortInt SmallInt LongInt Int64 Byte Word LongWord Boolean Char WideChar AnsiChar Real Double Single Extended Currency String AnsiString WideString UnicodeString Pointer Variant TObject"),
            Literals = W("True False nil Self Result"),
            BlockComments = new BlockRule[3]
            {
                new BlockRule
                {
                    Start = "{$",
                    End = "}",
                    Kind = TokenKind.Preprocessor
                },
                new BlockRule
                {
                    Start = "{",
                    End = "}"
                },
                new BlockRule
                {
                    Start = "(*",
                    End = "*)"
                }
            },
            LineComments = new string[1] { "//" },
            Strings = new StringRule[1]
            {
                new StringRule
                {
                    Start = "'",
                    End = "'",
                    Escape = "",
                    DoubledEndEscapes = true
                }
            },
            Rules = new RegexRule[2]
            {
                R("\\$[0-9a-fA-F]+", TokenKind.Number),
                R("#\\d+", TokenKind.Char)
            },
            AutoClosePairs = new string[3] { "()", "[]", "''" }
        };
        yield return new LanguageDefinition
        {
            Name = "F#",
            Extensions = new string[3] { ".fs", ".fsi", ".fsx" },
            Formatter = "none",
            Preprocessor = "#",
            ControlKeywords = W("if then else elif match with for to downto do while try finally raise return yield"),
            Keywords = W("abstract and as assert base begin class default delegate done end exception extern fun function global in inherit inline interface internal lazy let member module mutable namespace new of open override private public rec static struct type upcast downcast use val void when"),
            Types = W("int float string bool unit char byte decimal list array seq option int64 uint obj"),
            Literals = W("true false null None Some"),
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1]
            {
                new BlockRule
                {
                    Start = "(*",
                    End = "*)"
                }
            },
            Strings = new StringRule[2]
            {
                new StringRule
                {
                    Start = "\"\"\"",
                    End = "\"\"\"",
                    Multiline = true
                },
                new StringRule
                {
                    Start = "\"",
                    End = "\"",
                    Prefixes = "$@"
                }
            }
        };
        yield return new LanguageDefinition
        {
            Name = "R",
            Extensions = new string[3] { ".r", ".R", ".rmd" },
            Formatter = "braces",
            ControlKeywords = W("if else for while repeat break next return function"),
            Literals = W("TRUE FALSE NULL NA NaN Inf T F"),
            Builtins = W("c list data.frame library require print paste mean sum length vector matrix apply sapply lapply"),
            IdentifierChars = ".",
            LineComments = new string[1] { "#" },
            Strings = new StringRule[2] { DQ, SQStr },
            Operators = "+-*/^=<>!&|~$@:"
        };
        yield return new LanguageDefinition
        {
            Name = "Dart",
            Extensions = new string[1] { ".dart" },
            DecoratorPrefix = "@",
            UppercaseIdentifiersAreTypes = true,
            ControlKeywords = W("if else switch case default for while do break continue return goto try catch finally throw rethrow await yield"),
            Keywords = W("abstract as assert async class const covariant deferred dynamic enum export extends extension external factory final get hide implements import in interface is late library mixin new on operator part required sealed set show static super sync this typedef var with"),
            Types = W("int double num String bool void List Map Set Future Stream Object dynamic"),
            Literals = W("true false null"),
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[4]
            {
                new StringRule
                {
                    Start = "'''",
                    End = "'''",
                    Multiline = true
                },
                new StringRule
                {
                    Start = "\"\"\"",
                    End = "\"\"\"",
                    Multiline = true
                },
                DQ,
                SQStr
            }
        };
        yield return new LanguageDefinition
        {
            Name = "Assembly",
            Extensions = new string[5] { ".asm", ".s", ".nasm", ".masm", ".a51" },
            CaseSensitive = false,
            Formatter = "none",
            HighlightFunctions = false,
            IdentifierChars = ".$",
            Keywords = W("mov movzx movsx lea push pop add sub mul imul div idiv inc dec neg and or xor not shl shr sal sar rol ror cmp test jmp je jne jz jnz jg jge jl jle\n                ja jae jb jbe jc jnc js jns call ret enter leave nop int syscall sysenter hlt loop rep repe repne movsb movsw movsd stosb lodsb cmov xchg cpuid\n                cdq cqo cwd sete setne"),
            Builtins = W("eax ebx ecx edx esi edi esp ebp rax rbx rcx rdx rsi rdi rsp rbp r8 r9 r10 r11 r12 r13 r14 r15 ax bx cx dx al ah bl bh cl ch dl dh cs ds es fs gs ss rip eip xmm0 xmm1 xmm2 xmm3 ymm0"),
            Types = W("byte word dword qword tword ptr db dw dd dq dt resb resw resd resq"),
            Rules = new RegexRule[3]
            {
                R("[\\w.$]+:", TokenKind.Label, lineStart: true),
                R(
                    "\\.?(section|segment|global|extern|bits|org|align|equ|times|include|macro|endm|proc|endp|data|text|bss)\\b",
                    TokenKind.Preprocessor,
                    lineStart: false,
                    ic: true),
                R("[0-9][0-9a-fA-F]*[hH]\\b", TokenKind.Number)
            },
            LineComments = new string[1] { ";" },
            Strings = new StringRule[2] { DQ, SQStr },
            AutoClosePairs = new string[3] { "[]", "\"\"", "''" }
        };
        yield return new LanguageDefinition
        {
            Name = "INI / TOML",
            Extensions = new string[9] { ".ini", ".cfg", ".conf", ".toml", ".editorconfig", ".properties", ".gitconfig", ".env", ".reg" },
            FileNames = new string[2] { ".gitattributes", ".npmrc" },
            Formatter = "none",
            HighlightFunctions = false,
            Operators = "=:",
            Rules = new RegexRule[2]
            {
                R("\\[\\[?[^\\]]*\\]\\]?", TokenKind.Type, lineStart: true),
                R("[^=:\\s;#\\[][^=:]*?(?=\\s*[=:])", TokenKind.Attribute, lineStart: true)
            },
            Literals = W("true false yes no on off"),
            LineComments = new string[2] { ";", "#" },
            Strings = new StringRule[3]
            {
                new StringRule
                {
                    Start = "\"\"\"",
                    End = "\"\"\"",
                    Multiline = true
                },
                DQ,
                new StringRule
                {
                    Start = "'",
                    End = "'",
                    Escape = ""
                }
            },
            AutoClosePairs = new string[2] { "[]", "\"\"" }
        };
        yield return new LanguageDefinition
        {
            Name = "Dockerfile",
            Extensions = new string[1] { ".dockerfile" },
            FileNames = new string[2] { "Dockerfile", "Containerfile" },
            CaseSensitive = false,
            Formatter = "none",
            VariablePrefix = "$",
            HighlightFunctions = false,
            Keywords = W("FROM RUN CMD LABEL MAINTAINER EXPOSE ENV ADD COPY ENTRYPOINT VOLUME USER WORKDIR ARG ONBUILD STOPSIGNAL HEALTHCHECK SHELL AS"),
            Rules = new RegexRule[1] { R("\\$\\{[^}]*\\}", TokenKind.Variable) },
            LineComments = new string[1] { "#" },
            Strings = new StringRule[2] { DQ, SQStr }
        };
        yield return new LanguageDefinition
        {
            Name = "Makefile",
            Extensions = new string[2] { ".mk", ".mak" },
            FileNames = new string[3] { "Makefile", "makefile", "GNUmakefile" },
            Formatter = "none",
            HighlightFunctions = false,
            Keywords = W("include ifeq ifneq ifdef ifndef else endif define endef export override .PHONY"),
            Rules = new RegexRule[3]
            {
                R("[\\w.%/-]+(?=\\s*:(?!=))", TokenKind.Label, lineStart: true),
                R("\\$[({][^)}]*[)}]|\\$[@<^*?%]", TokenKind.Variable),
                R("[\\w.-]+(?=\\s*[:+?]?=)", TokenKind.Attribute, lineStart: true)
            },
            LineComments = new string[1] { "#" },
            Strings = new StringRule[2] { DQ, SQStr }
        };
        yield return new LanguageDefinition
        {
            Name = "HLSL / GLSL",
            Extensions = new string[15]
            {
                ".hlsl", ".hlsli", ".fx", ".fxh", ".glsl", ".vert", ".frag", ".geom", ".comp", ".tesc",
                ".tese", ".shader", ".cginc", ".wgsl", ".metal"
            },
            Preprocessor = "#",
            ControlKeywords = W("if else switch case default for while do break continue return goto discard"),
            Keywords = W("cbuffer tbuffer struct uniform in out inout const static register layout precision highp mediump lowp attribute varying shared groupshared packoffset return"),
            Types = W("void bool int uint float double half vec2 vec3 vec4 ivec2 ivec3 ivec4 bvec2 bvec3 bvec4 mat2 mat3 mat4 float2 float3 float4 float2x2 float3x3 float4x4\n                int2 int3 int4 uint2 uint3 uint4 half2 half3 half4 sampler2D samplerCube Texture2D TextureCube SamplerState RWTexture2D StructuredBuffer"),
            Literals = W("true false"),
            Builtins = W("mul dot cross normalize length saturate lerp mix clamp step smoothstep texture tex2D sin cos pow abs max min floor frac fract"),
            LineComments = new string[1] { "//" },
            BlockComments = new BlockRule[1] { CBlock },
            Strings = new StringRule[1] { DQ }
        };
        yield return new LanguageDefinition
        {
            Name = "Haskell",
            Extensions = new string[2] { ".hs", ".lhs" },
            Formatter = "none",
            UppercaseIdentifiersAreTypes = true,
            IdentifierChars = "'",
            ControlKeywords = W("if then else case of let in where do"),
            Keywords = W("class data default deriving import infix infixl infixr instance module newtype qualified as hiding type forall"),
            Literals = W("True False Nothing Just"),
            LineComments = new string[1] { "--" },
            BlockComments = new BlockRule[1]
            {
                new BlockRule
                {
                    Start = "{-",
                    End = "-}"
                }
            },
            Strings = new StringRule[2] { DQ, SQ }
        };
        yield return new LanguageDefinition
        {
            Name = "Diff",
            Extensions = new string[2] { ".diff", ".patch" },
            Formatter = "none",
            HighlightFunctions = false,
            Operators = "",
            Rules = new RegexRule[5]
            {
                R("(\\+\\+\\+|---)\\s.*", TokenKind.Heading, lineStart: true),
                R("@@.*@@.*", TokenKind.Preprocessor, lineStart: true),
                R("\\+.*", TokenKind.Inserted, lineStart: true),
                R("-.*", TokenKind.Deleted, lineStart: true),
                R("(diff|index)\\s.*", TokenKind.Keyword, lineStart: true)
            },
            AutoClosePairs = Array.Empty<string>()
        };
        yield return new LanguageDefinition
        {
            Name = "GraphQL",
            Extensions = new string[2] { ".graphql", ".gql" },
            DecoratorPrefix = "@",
            VariablePrefix = "$",
            UppercaseIdentifiersAreTypes = true,
            Keywords = W("query mutation subscription fragment on type interface union enum input scalar schema extend implements directive repeatable"),
            Types = W("Int Float String Boolean ID"),
            Literals = W("true false null"),
            LineComments = new string[1] { "#" },
            Strings = new StringRule[2]
            {
                new StringRule
                {
                    Start = "\"\"\"",
                    End = "\"\"\"",
                    Multiline = true
                },
                DQ
            }
        };
    }
}
