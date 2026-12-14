namespace XUI.Editors;

public class CalendarDayFormattingEventArgs(DateTime date) : EventArgs
{
    public DateTime Date { get; } = date;

    public Color BackColor
 { get; set; }

    public Color ForeColor
 { get; set; }

    public bool Bold
 { get; set; }

    public bool Disabled
 { get; set; }
}
