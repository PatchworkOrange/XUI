using System.Text;

namespace XUI.Metadata;

/// <summary>
/// Generates declarations for a <see cref="ParsedType"/> in four dialects:
/// Raw (reconstructed signatures), C#, VB.NET and VB6. C#/VB share the model with
/// syntax translation; VB6 output is best-effort (GUIDs, enums, types, commented signatures,
/// since VB6 cannot express WinRT classes).
/// </summary>
public static class ApiCodeGen
{
    // ---------------------------------------------------------------- raw

    public static string FormatRaw(ParsedType t)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"// {t.FullName}  ({t.Kind})");
        sb.AppendLine($"namespace {t.Namespace}");
        string head = t.Kind switch
        {
            "Interface" => $"interface {t.Name}",
            "Struct" => $"struct {t.Name}",
            "Enum" => $"enum {t.Name}",
            "Delegate" => $"delegate {t.Name}",
            _ => $"{(t.IsStatic ? "static " : "")}{(t.IsSealed ? "sealed " : "")}{(t.IsAbstract ? "abstract " : "")}class {t.Name}",
        };
        if (t.BaseType.Length > 0 && t.BaseType != "System.Object" && t.Kind is "Class" or "Struct")
        {
            head += $" : {t.BaseType}";
        }

        if (t.Interfaces.Count > 0)
        {
            head += (head.Contains(':') ? ", " : " : ") + string.Join(", ", t.Interfaces);
        }

        sb.AppendLine(head);
        sb.AppendLine("{");
        foreach (var m in t.Members)
        {
            sb.AppendLine($"    {m.RawSignature};");
        }

        sb.AppendLine("}");
        return sb.ToString();
    }

    // ---------------------------------------------------------------- C#

    public static string FormatCSharp(ParsedType t)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"// {t.FullName} (from WinMD)");
        sb.AppendLine("using System;");
        sb.AppendLine("using System.Collections.Generic;");
        if (t.Namespace.Length > 0)
        {
            sb.AppendLine($"using {t.Namespace};");
        }

        sb.AppendLine();

        if (t.Kind == "Enum")
        {
            sb.AppendLine($"public enum {t.Name}");
            sb.AppendLine("{");
            foreach (var m in t.Members.Where(m => m.Kind == "EnumMember"))
            {
                sb.AppendLine($"    {m.Name} = {m.ConstValue},");
            }

            sb.AppendLine("}");
            return sb.ToString();
        }

        if (t.Kind == "Delegate")
        {
            var inv = t.Members.FirstOrDefault(m => m.Kind == "Method");
            if (inv != null)
            {
                sb.AppendLine($"public delegate {MapCSharp(inv.TypeName)} {t.Name}({ParamsCSharp(inv)});");
            }
            else
            {
                sb.AppendLine($"public delegate void {t.Name}();");
            }

            return sb.ToString();
        }

        string mods = t.IsStatic ? "static " : t.IsSealed ? "sealed " : t.IsAbstract ? "abstract " : "";
        string kw = t.Kind switch
        {
            "Interface" => "interface",
            "Struct" => "struct",
            _ => "class",
        };
        var bases = new List<string>();
        if (t.BaseType.Length > 0 && t.BaseType != "System.Object" && t.BaseType != "System.ValueType" && t.BaseType != "System.Enum")
        {
            bases.Add(MapCSharp(t.BaseType));
        }

        bases.AddRange(t.Interfaces.Select(MapCSharp));
        sb.AppendLine($"public {mods}{kw} {t.Name}{(bases.Count > 0 ? " : " + string.Join(", ", bases) : "")}");
        sb.AppendLine("{");
        foreach (var m in t.Members)
        {
            switch (m.Kind)
            {
                case "Method":
                    {
                        string name = m.Name == ".ctor" ? t.Name : m.Name;
                        if (m.Name == ".cctor")
                        {
                            continue;
                        }

                        string ret = m.Name == ".ctor" ? "" : MapCSharp(m.TypeName) + " ";
                        sb.AppendLine($"    public {(m.IsStatic ? "static " : "")}{ret}{name}({ParamsCSharp(m)});");
                        break;
                    }

                case "Property":
                    sb.AppendLine($"    public {(m.IsStatic ? "static " : "")}{MapCSharp(m.TypeName)} {m.Name} {{ get; {(m.HasSetter ? "set; " : "")}}}");
                    break;
                case "Event":
                    sb.AppendLine($"    public event {MapCSharp(m.TypeName)} {m.Name};");
                    break;
                case "Field":
                    sb.AppendLine($"    public {(m.IsStatic ? "static " : "")}{MapCSharp(m.TypeName)} {m.Name}{(m.ConstValue is { } cv ? $" = {cv}" : "")};");
                    break;
            }
        }

        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string ParamsCSharp(ParsedMember m) =>
        string.Join(", ", m.Parameters.Select(p =>
        {
            string dir = p.IsOut ? "out " : p.IsRef ? "ref " : "";
            return $"{dir}{MapCSharp(p.Type)} {p.Name}";
        }));

    // ---------------------------------------------------------------- VB.NET

    public static string FormatVbNet(ParsedType t)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"' {t.FullName} (from WinMD)");
        sb.AppendLine("Imports System");
        sb.AppendLine("Imports System.Collections.Generic");
        if (t.Namespace.Length > 0)
        {
            sb.AppendLine($"Imports {t.Namespace}");
        }

        sb.AppendLine();

        void Block(string header, Action<StringBuilder> body)
        {
            sb.AppendLine(header);
            body(sb);
            sb.AppendLine(header.StartsWith("Public Enum")
                ? "End Enum"
                : header.StartsWith("Public Structure")
                    ? "End Structure"
                    : header.StartsWith("Public Interface") ? "End Interface" : "End Class");
        }

        if (t.Kind == "Enum")
        {
            Block($"Public Enum {t.Name}", b =>
            {
                foreach (var m in t.Members.Where(m => m.Kind == "EnumMember"))
                {
                    b.AppendLine($"    {m.Name} = {m.ConstValue}");
                }
            });
            return sb.ToString();
        }

        if (t.Kind == "Delegate")
        {
            var inv = t.Members.FirstOrDefault(m => m.Kind == "Method");
            if (inv != null)
            {
                sb.AppendLine($"Public Delegate {MapVbNet(inv.TypeName)} {t.Name}({ParamsVbNet(inv)})");
            }
            else
            {
                sb.AppendLine($"Public Delegate Sub {t.Name}()");
            }

            return sb.ToString();
        }

        string kw = t.Kind switch
        {
            "Interface" => "Interface",
            "Struct" => "Structure",
            _ => "Class",
        };
        string mods = t.IsStatic ? "NotInheritable " : t.IsSealed ? "NotInheritable " : t.IsAbstract ? "MustInherit " : "";
        var bases = new List<string>();
        if (t.BaseType.Length > 0 && t.BaseType != "System.Object" && t.BaseType != "System.ValueType" && t.BaseType != "System.Enum")
        {
            bases.Add(MapVbNet(t.BaseType));
        }

        bases.AddRange(t.Interfaces.Select(MapVbNet));
        string header = $"Public {mods}{kw} {t.Name}" + (bases.Count > 0 ? $" Inherits {string.Join(", ", bases.Take(1))}" : "");
        if (bases.Count > 1)
        {
            header += $" Implements {string.Join(", ", bases.Skip(1))}";
        }

        Block(header, b =>
        {
            foreach (var m in t.Members)
            {
                switch (m.Kind)
                {
                    case "Method":
                        {
                            if (m.Name == ".cctor")
                            {
                                continue;
                            }

                            string name = m.Name == ".ctor" ? t.Name : m.Name;
                            string st = m.IsStatic ? "Shared " : "";
                            if (m.Name == ".ctor")
                            {
                                b.AppendLine($"    Public {st}Sub New({ParamsVbNet(m)})");
                            }
                            else if (m.TypeName == "void")
                            {
                                b.AppendLine($"    Public {st}Sub {name}({ParamsVbNet(m)})");
                            }
                            else
                            {
                                b.AppendLine($"    Public {st}Function {name}({ParamsVbNet(m)}) As {MapVbNet(m.TypeName)}");
                            }

                            break;
                        }

                    case "Property":
                        b.AppendLine($"    Public {(m.IsStatic ? "Shared " : "")}{(m.HasSetter ? "" : "ReadOnly ")}{MapVbNet(m.TypeName)} {m.Name}");
                        break;
                    case "Event":
                        b.AppendLine($"    Public Event {m.Name} As {MapVbNet(m.TypeName)}");
                        break;
                    case "Field":
                        b.AppendLine($"    Public {(m.IsStatic ? "Shared " : "")}{MapVbNet(m.TypeName)} {m.Name}{(m.ConstValue is { } cv ? $" = {cv}" : "")}");
                        break;
                }
            }
        });
        return sb.ToString();
    }

    private static string ParamsVbNet(ParsedMember m) =>
        string.Join(", ", m.Parameters.Select(p =>
            $"{(p.IsOut || p.IsRef ? "ByRef" : "ByVal")} {p.Name} As {MapVbNet(p.Type)}" + (p.IsOptional ? " Optional" : "")));

    // ---------------------------------------------------------------- VB6

    public static string FormatVb6(ParsedType t)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"' {t.FullName} — VB6 declarations (best effort)");
        sb.AppendLine("' VB6 cannot express WinRT classes/interfaces; GUIDs, enums and structs are emitted as code, members as comments.");

        if (t.Kind == "Enum")
        {
            sb.AppendLine($"Public Enum {t.Name}");
            foreach (var m in t.Members.Where(m => m.Kind == "EnumMember"))
            {
                sb.AppendLine($"    {m.Name} = {m.ConstValue}");
            }

            sb.AppendLine("End Enum");
            return sb.ToString();
        }

        if (t.Kind == "Struct")
        {
            sb.AppendLine($"Public Type {t.Name}");
            foreach (var m in t.Members.Where(m => m.Kind == "Field"))
            {
                sb.AppendLine($"    {m.Name} As {MapVb6Type(m.TypeName)}");
            }

            sb.AppendLine("End Type");
            return sb.ToString();
        }

        foreach (var m in t.Members)
        {
            switch (m.Kind)
            {
                case "Method":
                    sb.AppendLine($"' {m.RawSignature}  (COM vtable method — call via interface pointer, not Declare)");
                    break;
                case "Property":
                    sb.AppendLine($"' Property {m.Name} As {MapVb6Type(m.TypeName)}");
                    break;
                case "Event":
                    sb.AppendLine($"' Event {m.Name} As {MapVb6Type(m.TypeName)}");
                    break;
                case "Field":
                    if (m.ConstValue is { } cv)
                    {
                        sb.AppendLine($"Public Const {m.Name} = {cv}");
                    }

                    break;
            }
        }

        return sb.ToString();
    }

    // ---------------------------------------------------------------- type mapping

    /// <summary>
    /// Maps a decoded metadata type name to its C# projection name.
    /// </summary>
    public static string MapCSharp(string type)
    {
        string t = type;
        bool byRef = t.StartsWith("ref ", StringComparison.Ordinal);
        if (byRef)
        {
            t = t[4..];
        }

        string mapped = MapWinRtGenerics(t);
        mapped = mapped switch
        {
            "Windows.Foundation.Uri" => "System.Uri",
            "Windows.Foundation.DateTime" => "System.DateTimeOffset",
            "Windows.Foundation.TimeSpan" => "System.TimeSpan",
            "Windows.Foundation.HResult" => "int",
            "Windows.Foundation.IInspectable" => "object",
            "Windows.Foundation.EventRegistrationToken" => "System.EventHandler",
            "Windows.UI.Xaml.DependencyObject" => "Windows.UI.Xaml.DependencyObject",
            _ => mapped,
        };
        return byRef ? "ref " + mapped : mapped;
    }

    private static string MapWinRtGenerics(string t)
    {
        // IVector`1<T> -> IList<T>, IVectorView`1<T> -> IReadOnlyList<T>, IMap`2<K,V> -> IDictionary<K,V>, IReference<T> -> T?
        foreach (var (prefix, repl) in new[]
        {
            ("Windows.Foundation.Collections.IVectorView`1<", "System.Collections.Generic.IReadOnlyList<"),
            ("Windows.Foundation.Collections.IVector`1<", "System.Collections.Generic.IList<"),
            ("Windows.Foundation.Collections.IMapView`2<", "System.Collections.Generic.IReadOnlyDictionary<"),
            ("Windows.Foundation.Collections.IMap`2<", "System.Collections.Generic.IDictionary<"),
            ("Windows.Foundation.Collections.IIterable`1<", "System.Collections.Generic.IEnumerable<"),
            ("Windows.Foundation.Collections.IIterator`1<", "System.Collections.Generic.IEnumerator<"),
        })
        {
            if (t.StartsWith(prefix, StringComparison.Ordinal))
            {
                return repl + t[prefix.Length..];
            }
        }

        if (t.StartsWith("Windows.Foundation.IReference`1<", StringComparison.Ordinal) && t.EndsWith('>'))
        {
            string arg = t["Windows.Foundation.IReference`1<".Length..^1];
            return IsValueTypeName(arg) ? $"{arg}?" : arg;
        }

        return t;
    }

    private static bool IsValueTypeName(string t) => t is
        "bool" or "byte" or "sbyte" or "short" or "ushort" or "int" or "uint" or "long" or "ulong" or
        "float" or "double" or "decimal" or "char" or "System.DateTimeOffset" or "System.TimeSpan" or "System.Guid";

    /// <summary>
    /// Maps a decoded metadata type name to its VB.NET projection name.
    /// </summary>
    public static string MapVbNet(string type)
    {
        string t = MapCSharp(type);
        return t switch
        {
            "string" => "String",
            "bool" => "Boolean",
            "byte" => "Byte",
            "sbyte" => "SByte",
            "short" => "Int16",
            "ushort" => "UInt16",
            "int" => "Integer",
            "uint" => "UInteger",
            "long" => "Int64",
            "ulong" => "UInt64",
            "float" => "Single",
            "double" => "Double",
            "decimal" => "Decimal",
            "object" => "Object",
            "void" => "Void",
            "char" => "Char",
            "System.Uri" => "Uri",
            "System.DateTimeOffset" => "DateTimeOffset",
            "System.TimeSpan" => "TimeSpan",
            "System.Guid" => "Guid",
            "System.Collections.Generic.IList<" => "IList<",
            _ => t,
        };
    }

    /// <summary>
    /// Maps a decoded metadata type name to its VB6 type name.
    /// </summary>
    public static string MapVb6Type(string type)
    {
        string t = type.StartsWith("ref ", StringComparison.Ordinal) ? type[4..] : type;
        int lt = t.IndexOf('<');
        string core = lt >= 0 ? t[..lt] : t;
        return core switch
        {
            "string" => "String",
            "bool" => "Integer",
            "byte" or "sbyte" => "Byte",
            "short" or "ushort" or "int" or "uint" => "Long",
            "long" or "ulong" => "Currency",
            "float" => "Single",
            "double" => "Double",
            "decimal" => "Currency",
            "char" => "Integer",
            "System.DateTimeOffset" => "Date",
            "object" => "Object",
            _ => t.EndsWith("[]") ? "Variant" : "Long",
        };
    }
}
