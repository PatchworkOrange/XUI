using System.ComponentModel;
using XUI.Forms;
using XUI.Hosts;

namespace XUI.Controls;

/// <summary>
/// Adds or edits one hosts-file entry: IP address, host names, comment and enabled state.
/// </summary>
[ToolboxItem(false)]
internal sealed partial class HostsEntryDialog : XForm
{
    public HostsEntryDialog()
    {
        InitializeComponent();
        _enabledBox.Items.Add("Enabled");
        _enabledBox.Items.Add("Disabled");
        _enabledBox.SelectedIndex = 0;
    }

    public HostsEntryDialog(string title, string ip, string hosts, string comment, bool enabled)
        : this()
    {
        Text = title;
        _ipBox.Text = ip;
        _hostsBox.Text = hosts;
        _commentBox.Text = comment;
        _enabledBox.SelectedIndex = enabled ? 0 : 1;
    }

    public string Ip => _ipBox.Text;

    public string CommentText => _commentBox.Text;

    public bool EnabledValue => _enabledBox.SelectedIndex == 0;

    public List<string> HostsList => _hostsBox.Text
        .Split(new[] { ' ', ',', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .ToList();

    private void OkButton_Click(object? sender, EventArgs e)
    {
        if (!HostsParser.IsValidIp(Ip))
        {
            XMessageBox.Show(this, $"Invalid IP address: '{Ip}'", "Hosts editor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var hosts = HostsList;
        if (hosts.Count == 0)
        {
            XMessageBox.Show(this, "At least one hostname is required.", "Hosts editor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        foreach (string h in hosts)
        {
            if (!HostsParser.IsValidHostname(h))
            {
                XMessageBox.Show(this, $"Invalid hostname: '{h}'", "Hosts editor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
