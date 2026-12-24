using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Showcase;

public partial class ShowcaseForm : Form
{
    private bool _ready;

    public ShowcaseForm()
    {
        InitializeComponent();
    }

    private void ShowcaseForm_Load(object? sender, EventArgs e)
    {
        if (_ready || DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime)
        {
            return;
        }

        ThemePicker.Items.AddRange(ThemeManager.Themes.Select(theme => theme.Name).ToArray());
        ShapePicker.Items.AddRange(Enum.GetNames<CornerShape>());
        CurvePicker.Items.AddRange(Enum.GetNames<Easing>());
        _ready = true;
        ResetPreview();
    }

    private void ResetPreview()
    {
        ThemePicker.SelectedItem = XThemes.BlueSteel.Name;
        ShapePicker.SelectedItem = nameof(CornerShape.Rectangle);
        CurvePicker.SelectedItem = nameof(Easing.EaseOutCubic);
        DurationSlider.Value = 150;
        RadiusSlider.Value = 8;
        LevelSlider.Value = 65;
        CaptionBox.Text = "Apply changes";
        GradientSwitch.Checked = false;
        ActiveCheck.Checked = true;
        ApplySettings();
        StatusLabel.Text = "Ready";
    }

    private void ApplySettings()
    {
        if (!_ready || ThemePicker.SelectedItem is not string themeName ||
            ThemeManager.Find(themeName) is not XTheme theme ||
            !Enum.TryParse(ShapePicker.Text, out CornerShape shape) ||
            !Enum.TryParse(CurvePicker.Text, out Easing easing))
        {
            return;
        }

        ThemeManager.Current = theme;
        BackColor = theme.Window;
        ForeColor = theme.Text;
        PreviewPanel.CornerShape = shape;
        PreviewPanel.CornerRadius = RadiusSlider.Value;
        foreach (var control in PreviewPanel.Controls.OfType<XControl>())
        {
            control.CornerShape = shape;
            control.CornerRadius = RadiusSlider.Value;
            control.AnimationDuration = DurationSlider.Value;
            control.AnimationEasing = easing;
        }

        RadiusSlider.Enabled = shape != CornerShape.Rectangle;
        RadiusLabel.Text = $"Corner size   {RadiusSlider.Value} px";
        DurationLabel.Text = $"Duration   {DurationSlider.Value} ms";
        SampleButton.GradientEnabled = GradientSwitch.Checked;
        SampleButton.Enabled = ActiveCheck.Checked;
        SampleButton.Text = string.IsNullOrWhiteSpace(CaptionBox.Text) ? "Apply changes" : CaptionBox.Text;
        PreviewProgress.Value = LevelSlider.Value;
        LevelLabel.Text = $"Progress   {LevelSlider.Value}%";
    }

    private void Settings_Changed(object? sender, EventArgs e) => ApplySettings();

    private void ResetButton_Click(object? sender, EventArgs e) => ResetPreview();

    private void SampleButton_Click(object? sender, EventArgs e)
    {
        StatusLabel.Text = $"Applied  •  {ThemePicker.Text}  /  {ShapePicker.Text}";
    }

    internal void RunSmokeChecks()
    {
        static void Require(bool passed, string message)
        {
            if (!passed)
            {
                throw new InvalidOperationException(message);
            }
        }

        Require(_ready && SampleButton.CornerShape == CornerShape.Rectangle, "Rectangle default");
        var properties = TypeDescriptor.GetProperties(SampleButton);
        var shape = properties[nameof(XButton.CornerShape)]!;
        shape.SetValue(SampleButton, CornerShape.Rounded);
        Require(shape.ShouldSerializeValue(SampleButton), "Shape serialization");
        shape.ResetValue(SampleButton);
        Require(SampleButton.CornerShape == CornerShape.Rectangle, "Shape reset");

        using var image = new Bitmap(PreviewPanel.Width, PreviewPanel.Height);
        foreach (var theme in ThemeManager.Themes)
        {
            ThemePicker.SelectedItem = theme.Name;
            Require(ReferenceEquals(ThemeManager.Current, theme), theme.Name);
            PreviewPanel.DrawToBitmap(image, PreviewPanel.ClientRectangle);
        }

        foreach (var option in Enum.GetValues<CornerShape>())
        {
            ShapePicker.SelectedItem = option.ToString();
            Require(SampleButton.CornerShape == option, option.ToString());
            PreviewPanel.DrawToBitmap(image, PreviewPanel.ClientRectangle);
        }

        LevelSlider.Value = 82;
        DurationSlider.Value = 0;
        Require(PreviewProgress.Value == 82 && SampleButton.AnimationDuration == 0, "Settings");
        ActiveCheck.Checked = false;
        Require(!SampleButton.Enabled, "Disabled state");
        ResetButton.PerformClick();
        SampleButton.PerformClick();
        Require(StatusLabel.Text.StartsWith("Applied", StringComparison.Ordinal), "Button click");
    }
}
