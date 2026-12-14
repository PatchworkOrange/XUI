using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;

namespace XUI.Metadata;

public static partial class WinmdParser
{
    private sealed class TypeNameProvider(MetadataReader reader) : ISignatureTypeProvider<string, object?>
    {
        public string GetArrayType(string elementType, ArrayShape shape) => $"{elementType}[]";
        public string GetByReferenceType(string fullType) => $"ref {fullType}";
        public string GetFunctionPointerType(MethodSignature<string> signature) => "delegate* unmanaged";

        public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) =>
            $"{StripArity(genericType)}<{string.Join(", ", typeArguments)}>";

        public string GetGenericMethodParameter(object? genericContext, int index) => GenericParam(index);
        public string GetGenericTypeParameter(object? genericContext, int index) => GenericParam(index);
        private static string GenericParam(int i) => i == 0 ? "T" : $"T{i}";
        public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType;
        public string GetPinnedType(string elementType) => elementType;
        public string GetPointerType(string elementType) => $"{elementType}*";

        public string GetPrimitiveType(PrimitiveTypeCode code) => code switch
        {
            PrimitiveTypeCode.Boolean => "bool",
            PrimitiveTypeCode.Char => "char",
            PrimitiveTypeCode.SByte => "sbyte",
            PrimitiveTypeCode.Byte => "byte",
            PrimitiveTypeCode.Int16 => "short",
            PrimitiveTypeCode.UInt16 => "ushort",
            PrimitiveTypeCode.Int32 => "int",
            PrimitiveTypeCode.UInt32 => "uint",
            PrimitiveTypeCode.Int64 => "long",
            PrimitiveTypeCode.UInt64 => "ulong",
            PrimitiveTypeCode.Single => "float",
            PrimitiveTypeCode.Double => "double",
            PrimitiveTypeCode.IntPtr => "nint",
            PrimitiveTypeCode.UIntPtr => "nuint",
            PrimitiveTypeCode.String => "string",
            PrimitiveTypeCode.Object => "object",
            PrimitiveTypeCode.Void => "void",
            PrimitiveTypeCode.TypedReference => "TypedReference",
            _ => $"prim{(int)code}",
        };

        public string GetSZArrayType(string elementType) => $"{elementType}[]";

        public string GetTypeFromDefinition(MetadataReader reader2, TypeDefinitionHandle handle, byte rawTypeKind) =>
            FullNameOf(reader2, handle);

        public string GetTypeFromReference(MetadataReader reader2, TypeReferenceHandle handle, byte rawTypeKind) =>
            FullNameOf(reader2, handle);

        public string GetTypeFromSpecification(
            MetadataReader reader2,
            object? genericContext,
            TypeSpecificationHandle handle,
            byte rawTypeKind) => "object";
    }
}
