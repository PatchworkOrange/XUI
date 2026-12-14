using System.ComponentModel;
using XUI.Forms;

namespace XUI.Scheduling;

/// <summary>
/// "Open this occurrence or the series?" for a recurring appointment.
/// </summary>
[ToolboxItem(false)]
internal sealed partial class RecurringItemChoiceForm : XForm
{
    public RecurringItemChoiceForm()
    {
        InitializeComponent();
    }

    public RecurringItemChoiceForm(string subject, string verb)
        : this()
    {
        Text = $"{verb} recurring item";
        _message.Text = $"\"{(subject.Length > 0 ? subject : "(no subject)")}\" is a recurring appointment.";
        _one.Text = $"{verb} this occurrence";
        _all.Text = $"{verb} the series";
    }

    /// <summary>
    /// True when the whole series was chosen.
    /// </summary>
    public bool Series => _all.Checked;
}
