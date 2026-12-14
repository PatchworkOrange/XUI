namespace XUI.Development;

/// <summary>
/// A text-based RadASM64 project (.rad64proj JSON). Plain data only — opening a
/// project never executes anything; builds run solely on explicit user action.
/// </summary>
public sealed class RadProject
{
    public string Name { get; set; } = "Untitled";
    public string ProfileId { get; set; } = "masm-x64";
    public string OutputName { get; set; } = "";
    public string Subsystem { get; set; } = "Console"; // Console | Windows | DLL
    public string ExtraArgs { get; set; } = "";
    public List<string> Sources { get; set; } = [];
    public List<string> OpenFiles { get; set; } = [];
}
