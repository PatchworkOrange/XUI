using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace XUI.Metadata;

/// <summary>
/// Parses ECMA-335 metadata (.winmd, .dll, .exe) into the format-neutral
/// <see cref="ParsedType"/> model using <see cref="MetadataReader"/>.
/// </summary>
public static partial class WinmdParser
{
    public static List<ParsedType> ParseFile(string path)
    {
        using var fs = File.OpenRead(path);
        return ParseStream(fs);
    }

    public static List<ParsedType> ParseStream(Stream stream)
    {
        using var pe = new PEReader(stream, PEStreamOptions.LeaveOpen);
        if (!pe.HasMetadata)
        {
            throw new InvalidDataException("No ECMA-335 metadata found (expected a .winmd, .dll or .exe).");
        }

        var md = pe.GetMetadataReader();
        var provider = new TypeNameProvider(md);
        var result = new List<ParsedType>();

        foreach (var th in md.TypeDefinitions)
        {
            var td = md.GetTypeDefinition(th);
            string ns = md.GetString(td.Namespace);
            string name = StripArity(md.GetString(td.Name));
            string fullName = string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}";
            if (name == "<Module>")
            {
                continue;
            }

            if (td.IsNested)
            {
                var parent = md.GetTypeDefinition(td.GetDeclaringType());
                string pns = md.GetString(parent.Namespace);
                string pname = StripArity(md.GetString(parent.Name));
                fullName = $"{(string.IsNullOrEmpty(pns) ? pname : pns + "." + pname)}.{name}";
            }

            string baseFull = EntityFullName(md, td.BaseType);
            bool isEnum = baseFull == "System.Enum";
            bool isDelegate = baseFull == "System.MulticastDelegate";
            bool isStruct = baseFull == "System.ValueType";
            bool isInterface = (td.Attributes & TypeAttributes.Interface) != 0;
            string kind = isEnum ? "Enum"
                : isDelegate ? "Delegate"
                : isStruct ? "Struct"
                : isInterface ? "Interface"
                : "Class";

            var interfaces = new List<string>();
            foreach (var ih in td.GetInterfaceImplementations())
            {
                string iname = EntityFullName(md, md.GetInterfaceImplementation(ih).Interface);
                if (iname.Length > 0)
                {
                    interfaces.Add(iname);
                }
            }

            // Accessor bookkeeping so properties/events know their accessors (and accessors are not listed twice).
            var propGetter = new HashSet<string>(StringComparer.Ordinal);
            var propSetter = new HashSet<string>(StringComparer.Ordinal);
            var eventAdd = new HashSet<string>(StringComparer.Ordinal);
            var eventRemove = new HashSet<string>(StringComparer.Ordinal);
            foreach (var mh in td.GetMethods())
            {
                var m = md.GetMethodDefinition(mh);
                string mn = md.GetString(m.Name);
                if (mn.StartsWith("get_"))
                {
                    propGetter.Add(mn[4..]);
                }
                else if (mn.StartsWith("set_"))
                {
                    propSetter.Add(mn[4..]);
                }
                else if (mn.StartsWith("add_"))
                {
                    eventAdd.Add(mn[4..]);
                }
                else if (mn.StartsWith("remove_"))
                {
                    eventRemove.Add(mn[7..]);
                }
            }

            var members = new List<ParsedMember>();

            foreach (var mh in td.GetMethods())
            {
                var m = md.GetMethodDefinition(mh);
                string mn = md.GetString(m.Name);
                bool special = (m.Attributes & MethodAttributes.SpecialName) != 0;
                if (special && (mn.StartsWith("get_") || mn.StartsWith("set_") || mn.StartsWith("add_") || mn.StartsWith("remove_")))
                {
                    continue; // surfaced via its property/event below
                }

                var sig = m.DecodeSignature(provider, (object?)null);
                var paramNames = new Dictionary<int, (string Name, ParameterAttributes Attrs)>();
                foreach (var ph in m.GetParameters())
                {
                    var p = md.GetParameter(ph);
                    paramNames[p.SequenceNumber] = (md.GetString(p.Name), p.Attributes);
                }

                var parms = new List<ParsedParam>();
                for (int i = 0; i < sig.ParameterTypes.Length; i++)
                {
                    string ptype = sig.ParameterTypes[i];
                    var (pname, pattrs) = paramNames.TryGetValue(i + 1, out var v) ? v : ($"arg{i + 1}", ParameterAttributes.In);
                    bool isRef = ptype.StartsWith("ref ", StringComparison.Ordinal);
                    if (isRef)
                    {
                        ptype = ptype[4..];
                    }

                    parms.Add(new ParsedParam
                    {
                        Name = pname,
                        Type = ptype,
                        IsIn = (pattrs & ParameterAttributes.In) != 0 || !isRef,
                        IsOut = (pattrs & ParameterAttributes.Out) != 0 || ptype == "ref",
                        IsRef = isRef,
                        IsOptional = (pattrs & ParameterAttributes.Optional) != 0,
                    });
                }

                string displayName = mn == ".ctor" ? name : mn;
                string raw = $"{(m.Attributes.HasFlag(MethodAttributes.Static) ? "static " : "")}{sig.ReturnType} {displayName}({string.Join(", ", parms.Select(p => p.Type + " " + p.Name))})";
                members.Add(new ParsedMember
                {
                    Kind = "Method",
                    Name = mn,
                    RawSignature = raw,
                    TypeName = sig.ReturnType,
                    Parameters = parms,
                    IsStatic = (m.Attributes & MethodAttributes.Static) != 0,
                });
            }

            string? enumUnderlying = null;
            foreach (var ph in td.GetProperties())
            {
                var p = md.GetPropertyDefinition(ph);
                string pname = md.GetString(p.Name);
                string ptype = p.DecodeSignature(provider, (object?)null).ReturnType;
                var acc = p.GetAccessors();
                bool pIsStatic = acc.Getter is MethodDefinitionHandle gh &&
                    (md.GetMethodDefinition(gh).Attributes & MethodAttributes.Static) != 0;
                members.Add(new ParsedMember
                {
                    Kind = "Property",
                    Name = pname,
                    RawSignature = $"{ptype} {pname} {{ {(propGetter.Contains(pname) ? "get; " : "")}{(propSetter.Contains(pname) ? "set; " : "")}}}",
                    TypeName = ptype,
                    HasSetter = propSetter.Contains(pname),
                    IsStatic = pIsStatic,
                });
            }

            foreach (var eh in td.GetEvents())
            {
                var ev = md.GetEventDefinition(eh);
                string ename = md.GetString(ev.Name);
                string etype = EntityFullName(md, ev.Type);
                members.Add(new ParsedMember
                {
                    Kind = "Event",
                    Name = ename,
                    RawSignature = $"event {etype} {ename}",
                    TypeName = etype,
                });
            }

            foreach (var fh in td.GetFields())
            {
                var f = md.GetFieldDefinition(fh);
                string fname = md.GetString(f.Name);
                string ftype = f.DecodeSignature(provider, (object?)null);
                string? constVal = null;
                var ch = f.GetDefaultValue();
                if (!ch.IsNil)
                {
                    var c = md.GetConstant(ch);
                    constVal = FormatConstant(md, c);
                    if (isEnum && fname == "value__")
                    {
                        enumUnderlying = ftype;
                    }
                }

                bool isEnumMember = isEnum && (f.Attributes & FieldAttributes.Literal) != 0;
                members.Add(new ParsedMember
                {
                    Kind = isEnumMember ? "EnumMember" : "Field",
                    Name = fname,
                    RawSignature = constVal is null ? $"{ftype} {fname}" : $"{ftype} {fname} = {constVal}",
                    TypeName = ftype,
                    ConstValue = constVal,
                    IsStatic = (f.Attributes & FieldAttributes.Static) != 0,
                });
            }

            result.Add(new ParsedType
            {
                Name = name,
                FullName = fullName,
                Namespace = ns,
                Kind = kind,
                BaseType = baseFull,
                Interfaces = interfaces,
                IsSealed = (td.Attributes & TypeAttributes.Sealed) != 0,
                IsAbstract = (td.Attributes & TypeAttributes.Abstract) != 0,
                IsStatic = (td.Attributes & TypeAttributes.Abstract) != 0 && (td.Attributes & TypeAttributes.Sealed) != 0 && !isInterface,
                EnumUnderlying = enumUnderlying,
                Members = members,
            });
        }

        return result;
    }

    private static string FormatConstant(MetadataReader md, Constant c)
    {
        var blob = md.GetBlobReader(c.Value);
        object? v = c.TypeCode switch
        {
            ConstantTypeCode.Boolean => blob.ReadBoolean(),
            ConstantTypeCode.Char => $"'{(char)blob.ReadUInt16()}'",
            ConstantTypeCode.SByte => blob.ReadSByte(),
            ConstantTypeCode.Byte => blob.ReadByte(),
            ConstantTypeCode.Int16 => blob.ReadInt16(),
            ConstantTypeCode.UInt16 => blob.ReadUInt16(),
            ConstantTypeCode.Int32 => blob.ReadInt32(),
            ConstantTypeCode.UInt32 => blob.ReadUInt32(),
            ConstantTypeCode.Int64 => blob.ReadInt64(),
            ConstantTypeCode.UInt64 => FormatUInt64(blob.ReadUInt64()),
            ConstantTypeCode.Single => blob.ReadSingle().ToString("R"),
            ConstantTypeCode.Double => blob.ReadDouble().ToString("R"),
            ConstantTypeCode.String => blob.ReadUTF16(blob.Length),
            ConstantTypeCode.NullReference => "null",
            _ => "?",
        };
        return v?.ToString() ?? "null";
    }

    private static string FormatUInt64(ulong v) => v <= int.MaxValue ? ((int)v).ToString() : $"0x{v:X}";

    private static string StripArity(string name)
    {
        int tick = name.LastIndexOf('`');
        if (tick > 0 && name.AsSpan(tick + 1).ToString().All(char.IsDigit))
        {
            return name[..tick];
        }

        return name;
    }

    private static string EntityFullName(MetadataReader md, EntityHandle handle)
    {
        if (handle.IsNil)
        {
            return "";
        }

        return handle.Kind switch
        {
            HandleKind.TypeReference => FullNameOf(md, (TypeReferenceHandle)handle),
            HandleKind.TypeDefinition => FullNameOf(md, (TypeDefinitionHandle)handle),
            HandleKind.TypeSpecification => "object",
            _ => "",
        };
    }

    private static string FullNameOf(MetadataReader md, TypeDefinitionHandle h)
    {
        var t = md.GetTypeDefinition(h);
        string ns = md.GetString(t.Namespace);
        string n = StripArity(md.GetString(t.Name));
        if (t.IsNested)
        {
            var parent = md.GetTypeDefinition(t.GetDeclaringType());
            string pns = md.GetString(parent.Namespace);
            string pn = StripArity(md.GetString(parent.Name));
            string pfull = string.IsNullOrEmpty(pns) ? pn : $"{pns}.{pn}";
            return $"{pfull}.{n}";
        }

        return string.IsNullOrEmpty(ns) ? n : $"{ns}.{n}";
    }

    private static string FullNameOf(MetadataReader md, TypeReferenceHandle h)
    {
        var t = md.GetTypeReference(h);
        string ns = md.GetString(t.Namespace);
        string n = StripArity(md.GetString(t.Name));
        return string.IsNullOrEmpty(ns) ? n : $"{ns}.{n}";
    }
}
