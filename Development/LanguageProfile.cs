namespace XUI.Development;

/// <summary>
/// A language/toolchain profile (MASM x64, NASM, FASM, GCC, …): editor language
/// name for XCodeEditor, recognised extensions, completion keywords, target
/// bitness/entry default and the ordered build steps.
/// </summary>
public sealed record LanguageProfile(
    string Id,
    string Name,
    string EditorLanguage,
    string[] Extensions,
    string[] Keywords,
    bool Is64Bit,
    string EntryPoint,
    IReadOnlyList<BuildStepDefinition> Steps);
