namespace XUI.Development;

/// <summary>
/// Built-in language profiles: MASM (x64/x86), NASM (x64/x86), FASM (x64/x86),
/// UASM x64, GCC/Clang C, G++/Clang++ C++, and FreeBASIC — each with build steps
/// using the placeholder templates documented on <see cref="BuildStepDefinition"/>.
/// </summary>
public static class LanguageProfileCatalog
{
    private static readonly string[] AsmKeywords =
    [
        // registers
        "rax", "rbx", "rcx", "rdx", "rsi", "rdi", "rbp", "rsp", "r8", "r9", "r10", "r11", "r12", "r13", "r14", "r15",
        "eax", "ebx", "ecx", "edx", "esi", "edi", "ebp", "esp",
        "ax", "bx", "cx", "dx", "si", "di", "bp", "sp",
        "al", "bl", "cl", "dl", "ah", "bh", "ch", "dh",
        "xmm0", "xmm1", "xmm2", "xmm3", "xmm4", "xmm5", "xmm6", "xmm7", "xmm8", "xmm9", "xmm10", "xmm11", "xmm12", "xmm13", "xmm14", "xmm15",
        "rip", "eip", "rflags", "flags",
        // directives
        ".code", ".data", ".data?", ".const", ".stack", "proc", "endp", "end", "equ", "extrn", "extern",
        "public", "global", "section", "segment", "assume", "include", "includelib", "align", "dup", "ptr",
        "byte", "word", "dword", "qword", "db", "dw", "dd", "dq", "dt", "offset", "addr", "sizeof",
        "invoke", "call", "ret", "retn", "jmp", "je", "jne", "jz", "jnz", "ja", "jb", "jg", "jl", "jge", "jle", "jae", "jbe",
        "mov", "lea", "xor", "add", "sub", "inc", "dec", "cmp", "test", "push", "pop", "nop", "hlt", "leave",
        "and", "or", "shl", "shr", "sar", "rol", "ror", "imul", "mul", "div", "idiv", "neg", "not",
        // NASM/FASM flavour
        "format", "entry", "use64", "use32", "bits", "resb", "resw", "resd", "resq", "times", "macro", "endm",
        "library", "import", "export", "rb", "rw", "rd", "rq",
    ];

    private static readonly string[] CKeywords =
    [
        "auto", "break", "case", "char", "const", "continue", "default", "do", "double", "else", "enum",
        "extern", "float", "for", "goto", "if", "int", "long", "register", "return", "short", "signed",
        "sizeof", "static", "struct", "switch", "typedef", "union", "unsigned", "void", "volatile", "while",
        "bool", "true", "false", "class", "namespace", "new", "delete", "template", "typename", "virtual",
        "override", "constexpr", "noexcept", "nullptr", "this", "public", "private", "protected", "friend",
        "inline", "operator", "using", "try", "catch", "throw",
        "printf", "puts", "putchar", "exit", "malloc", "free", "strlen", "strcpy", "memcpy", "memset",
    ];

    private static readonly string[] LinkArgs =
        [
            "/OUT:\"{OUT}\"",
            "/SUBSYSTEM:{SUBSYSTEM}",
            "/ENTRY:{ENTRY}",
            "/NODEFAULTLIB",
            "{DLLFLAG}",
            "{LIBDIRS}",
            "\"{OBJ}\"",
            "{LIBS}",
            "{RESFILES}",
            "{DEFFILE}"];

    private static BuildStepDefinition[] MasmSteps(string assembler, bool x64) =>
    [
        new("Assemble", [assembler],
            x64
                ? "/c /Fo\"{OBJ}\" {INCDIRS} /I\"{DIR}\" \"{SRC}\""
                : "/c /coff /Fo\"{OBJ}\" {INCDIRS} /I\"{DIR}\" \"{SRC}\""),
        new("Link", ["link.exe"], string.Join(" ", LinkArgs)),
    ];

    public static IReadOnlyList<LanguageProfile> All
 { get; } =
    [
        new("masm-x64", "MASM x64 (ml64)", "Assembly", [".asm", ".inc", ".def", ".rc"],
            AsmKeywords, Is64Bit: true, EntryPoint: "main", MasmSteps("ml64.exe", x64: true)),
        new("masm-x86", "MASM x86 (ml.exe)", "Assembly", [".asm", ".inc", ".def", ".rc"],
            AsmKeywords, Is64Bit: false, EntryPoint: "main", MasmSteps("ml.exe", x64: false)),
        new("nasm-x64", "NASM x64", "Assembly", [".asm", ".inc", ".nasm"],
            AsmKeywords, Is64Bit: true, EntryPoint: "main",
            [
                new("Assemble", ["nasm.exe", "nasmw.exe"], "-f win64 \"{SRC}\" -o \"{OBJ}\""),
                new("Link", ["link.exe"], string.Join(" ", LinkArgs)),
            ]),
        new("nasm-x86", "NASM x86", "Assembly", [".asm", ".inc", ".nasm"],
            AsmKeywords, Is64Bit: false, EntryPoint: "main",
            [
                new("Assemble", ["nasm.exe", "nasmw.exe"], "-f win32 \"{SRC}\" -o \"{OBJ}\""),
                new("Link", ["link.exe"], string.Join(" ", LinkArgs)),
            ]),
        new("fasm-x64", "FASM x64", "Assembly", [".asm", ".inc", ".fasm"],
            AsmKeywords, Is64Bit: true, EntryPoint: "main",
            [new("Assemble+Link", ["fasm.exe", "fasmw.exe"], "\"{SRC}\" \"{OUT}\"")]),
        new("fasm-x86", "FASM x86", "Assembly", [".asm", ".inc", ".fasm"],
            AsmKeywords, Is64Bit: false, EntryPoint: "main",
            [new("Assemble+Link", ["fasm.exe", "fasmw.exe"], "\"{SRC}\" \"{OUT}\"")]),
        new("uasm-x64", "UASM x64", "Assembly", [".asm", ".inc", ".def", ".rc"],
            AsmKeywords, Is64Bit: true, EntryPoint: "main", MasmSteps("uasm64.exe", x64: true)),
        new("gcc-c", "C (GCC/Clang)", "C++", [".c", ".h"],
            CKeywords, Is64Bit: true, EntryPoint: "main",
            [new("Compile+Link", ["gcc.exe", "clang.exe", "cc.exe"], "{SRCS} -o \"{OUT}\"")]),
        new("gpp-cpp", "C++ (G++/Clang++)", "C++", [".cpp", ".cc", ".cxx", ".hpp", ".h"],
            CKeywords, Is64Bit: true, EntryPoint: "main",
            [new("Compile+Link", ["g++.exe", "clang++.exe", "c++.exe"], "{SRCS} -o \"{OUT}\"")]),
        new("freebasic", "FreeBASIC", "Plain Text", [".bas", ".bi"],
            ["dim", "as", "sub", "function", "end", "if", "then", "else", "endif", "for", "next", "do", "loop",
             "print", "input", "open", "close", "declare", "shared", "static", "const", "type", "byval", "byref"],
            Is64Bit: true, EntryPoint: "main",
            [new("Compile+Link", ["fbc.exe", "fbc64.exe"], "-x \"{OUT}\" \"{SRC}\"")]),
    ];

    public static LanguageProfile? ById(string id) =>
        All.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));

    public static LanguageProfile? ForExtension(string path)
    {
        string ext = Path.GetExtension(path);
        return All.FirstOrDefault(p => p.Extensions.Contains(ext, StringComparer.OrdinalIgnoreCase));
    }
}
