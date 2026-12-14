using XUI.Scheduling;

namespace XUI.Design;

public sealed class XSchedulerDesigner : XDataDesigner
{
    protected override string DataProperty => "AppointmentData";

    protected override string EditVerb => "Edit appointments…";

    protected override string FileFilter => "iCalendar|*.ics";

    protected override (Control, Func<string>, string) CreateEditor(string data)
    {
        XScheduler xScheduler = (XScheduler)Control;
        XScheduler ed = new XScheduler
        {
            View = xScheduler.View
        };
        if (data.Length > 0)
        {
            ed.AppointmentData = data;
        }

        return (ed, () => (ed.Appointments.Count == 0)
            ? ""
            : ed.ExportICalendar(), "Drag across empty time to add an appointment, double-click one to edit it.");
    }

    protected override string ImportFile(string path)
    {
        return File.ReadAllText(path);
    }
}
