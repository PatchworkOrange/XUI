namespace XUI.Development;

/// <summary>
/// One build step of a <see cref="LanguageProfile"/>: executable candidates and an
/// argument template using placeholders ({SRC}, {SRCS}, {OBJ}, {OUT}, {DIR},
/// {BASE}, {NAME}, {SUBSYSTEM}, {ENTRY}, {LIBDIRS}, {LIBS}, {INCDIRS}, {DEFFILE}).
/// </summary>
public sealed record BuildStepDefinition(
    string Name,
    string[] ExeCandidates,
    string ArgumentsTemplate,
    bool Optional = false);
