namespace XUI.Scheduling;

public static partial class GanttProjectXml
{
    private sealed class Utf8StringWriter : StringWriter
    {
        public override System.Text.Encoding Encoding => System.Text.Encoding.UTF8;
    }
}
