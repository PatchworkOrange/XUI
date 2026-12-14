using XUI.Scheduling;

namespace XUI.Design;

public sealed class XGanttDesigner : XDataDesigner
{
    protected override string DataProperty => "ProjectData";

    protected override string EditVerb => "Edit tasks…";

    protected override string FileFilter => "Microsoft Project XML|*.xml";

    protected override (Control, Func<string>, string) CreateEditor(string data)
    {
        XGantt xGantt = (XGantt)Control;
        XGantt ed = new XGantt
        {
            Zoom = xGantt.Zoom
        };
        if (data.Length > 0)
        {
            ed.ProjectData = data;
        }

        return (ed, () => (ed.Tasks.Count == 0)
            ? ""
            : ed.ToProjectXml(), "Insert adds a task, Tab / Shift+Tab indent, drag bars to move, drag the end dots to link; double-click for the task dialog.");
    }

    protected override string ImportFile(string path)
    {
        return File.ReadAllText(path);
    }
}
