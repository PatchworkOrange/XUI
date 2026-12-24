using XUI.Forms;

namespace XUI.Spreadsheet;

internal sealed partial class FindReplaceForm : XForm
{
    private readonly XSpreadsheet _sheet = null!;

    private bool _replaceMode;

    // Designed (Replace mode) positions; Find-only mode moves rows up from these.
    private readonly Dictionary<Control, Point> _designed = new Dictionary<Control, Point>();

    private FindOptions Options => new FindOptions(_case.Checked, _whole.Checked, !_values.Checked, _all.Checked);

    public FindReplaceForm()
    {
        InitializeComponent();
        foreach (Control c in _content.Controls)
        {
            _designed[c] = c.Location;
        }
    }

    public FindReplaceForm(XSpreadsheet sheet)
        : this()
    {
        _sheet = sheet;
        Font = sheet.Font;
        Layout2();
    }

    private void NextButton_Click(object? sender, EventArgs e)
    {
        Go(_sheet.FindNext(_find.Text, Options), "No more matches.");
    }

    private void PreviousButton_Click(object? sender, EventArgs e)
    {
        Go(_sheet.FindNext(_find.Text, Options, backwards: true), "No more matches.");
    }

    private void ReplaceButton_Click(object? sender, EventArgs e)
    {
        bool replaced = _sheet.ReplaceNext(_find.Text, _replace.Text, Options);
        _status.Text = replaced ? "Replaced one." : "\"" + _find.Text + "\" isn't in the active cell; moved to the next match.";
    }

    private void ReplaceAllButton_Click(object? sender, EventArgs e)
    {
        int num = _sheet.ReplaceAll(_find.Text, _replace.Text, Options);
        _status.Text = (num == 0) ? ("Couldn't find \"" + _find.Text + "\".") : $"Replaced {num:N0} cell{((num == 1) ? "" : "s")}.";
    }

    private void CloseButton_Click(object? sender, EventArgs e)
    {
        Hide();
    }

    private void Find_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Return)
        {
            e.SuppressKeyPress = true;
            _next.PerformClick();
        }
    }

    private void Replace_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Return)
        {
            e.SuppressKeyPress = true;
            _one.PerformClick();
        }
    }

    private void FindReplaceForm_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            e.SuppressKeyPress = true;
            Hide();
        }
    }

    private void FindReplaceForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }
    }

    private void Go(bool found, string none)
    {
        if (!found)
        {
            _status.Text = "Couldn't find \"" + _find.Text + "\".";
            return;
        }

        int count = _sheet.FindAll(_find.Text, Options).Count;
        _status.Text = $"{_sheet.Sheet.Name}!{_sheet.ActiveCell} · {count:N0} match{((count == 1) ? "" : "es")}";
    }

    public void SetMode(bool replace, string seed)
    {
        _replaceMode = replace;
        if (_find.Text.Length == 0)
        {
            int length = seed.Length;
            if (length > 0 && length < 60)
            {
                _find.Text = seed;
            }
        }

        Text = (replace ? "Find and replace" : "Find");
        Layout2();
        _find.Focus();
    }

    /// <summary>
    /// The designer holds the Replace layout; Find-only hides the Replace row and buttons, moves the option rows up
    /// by one row and puts Close where Replace was.
    /// </summary>
    private void Layout2()
    {
        int shift = _replaceMode ? 0 : _designed[_replace].Y - _designed[_find].Y;
        _replace.Visible = _replaceMode;
        _one.Visible = _replaceMode;
        _every.Visible = _replaceMode;
        foreach (Control c in new Control[] { _case, _whole, _values, _all, _status })
        {
            c.Location = new Point(_designed[c].X, _designed[c].Y - shift);
        }

        _close.Location = _replaceMode ? _designed[_close] : _designed[_one];
        int height = Math.Max(_status.Bottom + LogicalToDeviceUnits(4), _close.Bottom + LogicalToDeviceUnits(8)) + LogicalToDeviceUnits(6);
        SetDialogContentSize(new Size(_designed[_next].X + _next.Width + LogicalToDeviceUnits(16), height));
    }
}
