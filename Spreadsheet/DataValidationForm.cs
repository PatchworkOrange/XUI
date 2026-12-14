using XUI.Charts;
using XUI.Controls;
using XUI.Forms;

namespace XUI.Spreadsheet;

internal sealed partial class DataValidationForm : XForm
{
    private readonly XSpreadsheet _sheet = null!;

    private static readonly string[] s_types = new string[7] {
        "Any value",
        "List",
        "Whole number",
        "Decimal",
        "Date",
        "Text length",
        "Custom" };

    private static readonly string[] s_ops = new string[8] {
        "between",
        "not between",
        "equal to",
        "not equal to",
        "greater than",
        "less than",
        "greater than or equal to",
        "less than or equal to" };

    public DataValidationForm()
    {
        InitializeComponent();
    }

    public DataValidationForm(XSpreadsheet sheet, DataValidation? current)
        : this()
    {
        _sheet = sheet;
        Font = sheet.Font;
        _error.ForeColor = ChartPalette.Critical;
        _type.Items.AddRange(s_types);
        _op.Items.AddRange(s_ops);
        DataValidation dataValidation = current ?? new DataValidation
        {
            Type = ValidationType.List
        };
        _type.SelectedIndex = (int)dataValidation.Type;
        _op.SelectedIndex = (int)dataValidation.Operator;
        _v1.Text = dataValidation.Value1;
        _v2.Text = dataValidation.Value2;
        _blank.Checked = dataValidation.AllowBlank;
        _drop.Checked = dataValidation.ShowDropDown;
        _input.Text = dataValidation.InputMessage;
        _errTitle.Text = dataValidation.ErrorTitle;
        _errText.Text = dataValidation.ErrorMessage;
        Sync();
    }

    private void OkButton_Click(object? sender, EventArgs e)
    {
        if (TryApply())
        {
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    private void ClearButton_Click(object? sender, EventArgs e)
    {
        _sheet.ClearValidation();
        DialogResult = DialogResult.OK;
        Close();
    }

    private void Rule_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_sheet != null)
        {
            Sync();
        }
    }

    private void Sync()
    {
        ValidationType validationType = (ValidationType)Math.Max(0, _type.SelectedIndex);
        bool flag = (uint)(validationType - 2) <= 3u;
        bool flag2 = flag;
        int num;
        if (flag2)
        {
            int selectedIndex = _op.SelectedIndex;
            num = ((selectedIndex == 0 || selectedIndex == 1) ? 1 : 0);
        }
        else
        {
            num = 0;
        }

        bool flag3 = (byte)num != 0;
        _op.Enabled = flag2;
        XTextBox v = _v1;
        flag = (_l1.Visible = validationType != ValidationType.Any);
        v.Visible = flag;
        XTextBox v2 = _v2;
        flag = (_l2.Visible = flag3);
        v2.Visible = flag;
        _drop.Enabled = validationType == ValidationType.List;
        XLabel l = _l1;
        ValidationType validationType2 = validationType;
        if (1 == 0)
        {
        }

        string text = validationType2 switch
        {
            ValidationType.List => "Source",
            ValidationType.Custom => "Formula",
            _ => (!flag3) ? "Value" : "Minimum",
        };
        if (1 == 0)
        {
        }

        l.Text = text;
        XTextBox v3 = _v1;
        if (1 == 0)
        {
        }

        text = validationType switch
        {
            ValidationType.List => "Yes, No, Maybe   or   =$A$1:$A$9",
            ValidationType.Custom => "=LEN(A1)<=20",
            ValidationType.Date => "1/1/2026",
            _ => "",
        };
        if (1 == 0)
        {
        }

        v3.PlaceholderText = text;
    }

    internal bool TryApply()
    {
        _error.Text = "";
        ValidationType validationType = (ValidationType)Math.Max(0, _type.SelectedIndex);
        if (validationType != ValidationType.Any && _v1.Text.Trim().Length == 0)
        {
            _error.Text = ((validationType == ValidationType.List) ? "Give the list items or a range." : "Enter a value.");
            return false;
        }

        _sheet.SetValidation(new DataValidation
        {
            Type = validationType,
            Operator = (ValidationOperator)Math.Max(0, _op.SelectedIndex),
            Value1 = _v1.Text.Trim(),
            Value2 = _v2.Text.Trim(),
            AllowBlank = _blank.Checked,
            ShowDropDown = _drop.Checked,
            InputMessage = _input.Text.Trim(),
            ErrorTitle = _errTitle.Text.Trim(),
            ErrorMessage = _errText.Text.Trim()
        });
        return true;
    }
}
