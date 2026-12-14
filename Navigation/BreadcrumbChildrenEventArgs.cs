namespace XUI.Navigation;

public class BreadcrumbChildrenEventArgs(string path) : EventArgs
{
    /// <summary>
    /// The path whose children are requested.
    /// </summary>
    public string Path { get; } = path;

    /// <summary>
    /// Fill with child names (not full paths).
    /// </summary>
    public List<string> Children { get; } = [];
}
