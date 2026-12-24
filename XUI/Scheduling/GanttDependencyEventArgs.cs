using System.ComponentModel;

namespace XUI.Scheduling;

public class GanttDependencyEventArgs(GanttDependency dependency) : CancelEventArgs
{
    public GanttDependency Dependency { get; } = dependency;
}
