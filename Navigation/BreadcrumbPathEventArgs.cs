using System.ComponentModel;

namespace XUI.Navigation;

public class BreadcrumbPathEventArgs(string path) : CancelEventArgs
{
    /// <summary>
    /// The new path; change it to redirect.
    /// </summary>
    public string Path { get; set; } = path;
}
