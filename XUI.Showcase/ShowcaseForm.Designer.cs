namespace XUI.Showcase;

partial class ShowcaseForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        HeaderLabel = new XUI.Controls.XLabel();
        IntroLabel = new XUI.Controls.XLabel();
        ResetButton = new XUI.Controls.XButton();
        ThemeLabel = new XUI.Controls.XLabel();
        ThemePicker = new XUI.Controls.XComboBox();
        ShapeLabel = new XUI.Controls.XLabel();
        ShapePicker = new XUI.Controls.XComboBox();
        RadiusLabel = new XUI.Controls.XLabel();
        RadiusSlider = new XUI.Controls.XTrackBar();
        CurveLabel = new XUI.Controls.XLabel();
        CurvePicker = new XUI.Controls.XComboBox();
        DurationLabel = new XUI.Controls.XLabel();
        DurationSlider = new XUI.Controls.XTrackBar();
        MotionHint = new XUI.Controls.XLabel();
        PreviewPanel = new XUI.Controls.XPanel();
        PreviewTitle = new XUI.Controls.XLabel();
        CaptionLabel = new XUI.Controls.XLabel();
        CaptionBox = new XUI.Controls.XTextBox();
        ActiveCheck = new XUI.Controls.XCheckBox();
        GradientSwitch = new XUI.Controls.XToggleSwitch();
        LevelLabel = new XUI.Controls.XLabel();
        LevelSlider = new XUI.Controls.XTrackBar();
        PreviewProgress = new XUI.Controls.XProgressBar();
        SampleButton = new XUI.Controls.XButton();
        StatusLabel = new XUI.Controls.XLabel();
        PreviewPanel.SuspendLayout();
        SuspendLayout();

        // HeaderLabel
        HeaderLabel.Location = new Point(28, 21);
        HeaderLabel.Name = "HeaderLabel";
        HeaderLabel.TabIndex = 0;
        HeaderLabel.Text = "Control studio";
        HeaderLabel.Style = XUI.Controls.LabelStyle.Title;

        // IntroLabel
        IntroLabel.Location = new Point(31, 72);
        IntroLabel.Name = "IntroLabel";
        IntroLabel.TabIndex = 1;
        IntroLabel.Text = "XUI   /   Appearance and motion";
        IntroLabel.Style = XUI.Controls.LabelStyle.Muted;

        // ResetButton
        ResetButton.Location = new Point(692, 34);
        ResetButton.Name = "ResetButton";
        ResetButton.Size = new Size(138, 36);
        ResetButton.TabIndex = 2;
        ResetButton.Text = "Reset defaults";
        ResetButton.Click += ResetButton_Click;

        // ThemeLabel
        ThemeLabel.Location = new Point(32, 121);
        ThemeLabel.Name = "ThemeLabel";
        ThemeLabel.TabIndex = 3;
        ThemeLabel.Text = "Theme";

        // ThemePicker
        ThemePicker.Location = new Point(32, 146);
        ThemePicker.Name = "ThemePicker";
        ThemePicker.Size = new Size(230, 32);
        ThemePicker.AccessibleName = "Theme";
        ThemePicker.TabIndex = 4;
        ThemePicker.SelectedIndexChanged += Settings_Changed;

        // ShapeLabel
        ShapeLabel.Location = new Point(32, 201);
        ShapeLabel.Name = "ShapeLabel";
        ShapeLabel.TabIndex = 5;
        ShapeLabel.Text = "Corner shape";

        // ShapePicker
        ShapePicker.Location = new Point(32, 226);
        ShapePicker.Name = "ShapePicker";
        ShapePicker.Size = new Size(230, 32);
        ShapePicker.AccessibleName = "Corner shape";
        ShapePicker.TabIndex = 6;
        ShapePicker.SelectedIndexChanged += Settings_Changed;

        // RadiusLabel
        RadiusLabel.Location = new Point(32, 280);
        RadiusLabel.Name = "RadiusLabel";
        RadiusLabel.TabIndex = 7;
        RadiusLabel.Text = "Corner size   8 px";

        // RadiusSlider
        RadiusSlider.Location = new Point(28, 304);
        RadiusSlider.Name = "RadiusSlider";
        RadiusSlider.Size = new Size(238, 30);
        RadiusSlider.AccessibleName = "Corner size";
        RadiusSlider.TabIndex = 8;
        RadiusSlider.Maximum = 24;
        RadiusSlider.Value = 8;
        RadiusSlider.ValueChanged += Settings_Changed;

        // CurveLabel
        CurveLabel.Location = new Point(32, 359);
        CurveLabel.Name = "CurveLabel";
        CurveLabel.TabIndex = 9;
        CurveLabel.Text = "Animation curve";

        // CurvePicker
        CurvePicker.Location = new Point(32, 384);
        CurvePicker.Name = "CurvePicker";
        CurvePicker.Size = new Size(230, 32);
        CurvePicker.AccessibleName = "Animation curve";
        CurvePicker.TabIndex = 10;
        CurvePicker.SelectedIndexChanged += Settings_Changed;

        // DurationLabel
        DurationLabel.Location = new Point(32, 443);
        DurationLabel.Name = "DurationLabel";
        DurationLabel.TabIndex = 11;
        DurationLabel.Text = "Duration   150 ms";

        // DurationSlider
        DurationSlider.Location = new Point(28, 466);
        DurationSlider.Name = "DurationSlider";
        DurationSlider.Size = new Size(238, 30);
        DurationSlider.AccessibleName = "Animation duration";
        DurationSlider.TabIndex = 12;
        DurationSlider.Maximum = 600;
        DurationSlider.SmallChange = 10;
        DurationSlider.LargeChange = 50;
        DurationSlider.Value = 150;
        DurationSlider.ValueChanged += Settings_Changed;

        // MotionHint
        MotionHint.Location = new Point(32, 510);
        MotionHint.Name = "MotionHint";
        MotionHint.TabIndex = 13;
        MotionHint.Text = "Set duration to zero for instant changes.";
        MotionHint.Style = XUI.Controls.LabelStyle.Caption;

        // PreviewPanel
        PreviewPanel.Controls.Add(PreviewTitle);
        PreviewPanel.Controls.Add(CaptionLabel);
        PreviewPanel.Controls.Add(CaptionBox);
        PreviewPanel.Controls.Add(ActiveCheck);
        PreviewPanel.Controls.Add(GradientSwitch);
        PreviewPanel.Controls.Add(LevelLabel);
        PreviewPanel.Controls.Add(LevelSlider);
        PreviewPanel.Controls.Add(PreviewProgress);
        PreviewPanel.Controls.Add(SampleButton);
        PreviewPanel.Location = new Point(296, 119);
        PreviewPanel.Name = "PreviewPanel";
        PreviewPanel.Size = new Size(534, 422);
        PreviewPanel.TabIndex = 14;

        // PreviewTitle
        PreviewTitle.Location = new Point(26, 22);
        PreviewTitle.Name = "PreviewTitle";
        PreviewTitle.TabIndex = 15;
        PreviewTitle.Text = "Live preview";
        PreviewTitle.Style = XUI.Controls.LabelStyle.Heading;

        // CaptionLabel
        CaptionLabel.Location = new Point(28, 73);
        CaptionLabel.Name = "CaptionLabel";
        CaptionLabel.TabIndex = 16;
        CaptionLabel.Text = "Button text";

        // CaptionBox
        CaptionBox.Location = new Point(28, 98);
        CaptionBox.Name = "CaptionBox";
        CaptionBox.Size = new Size(476, 36);
        CaptionBox.AccessibleName = "Button text";
        CaptionBox.TabIndex = 17;
        CaptionBox.Text = "Apply changes";
        CaptionBox.ShowClearButton = true;
        CaptionBox.MaxLength = 38;
        CaptionBox.TextChanged += Settings_Changed;

        // ActiveCheck
        ActiveCheck.Location = new Point(28, 159);
        ActiveCheck.Name = "ActiveCheck";
        ActiveCheck.Size = new Size(140, 29);
        ActiveCheck.TabIndex = 18;
        ActiveCheck.Text = "Enabled";
        ActiveCheck.Checked = true;
        ActiveCheck.CheckedChanged += Settings_Changed;

        // GradientSwitch
        GradientSwitch.Location = new Point(247, 159);
        GradientSwitch.Name = "GradientSwitch";
        GradientSwitch.Size = new Size(214, 29);
        GradientSwitch.TabIndex = 19;
        GradientSwitch.Text = "Use gradient";
        GradientSwitch.CheckedChanged += Settings_Changed;

        // LevelLabel
        LevelLabel.Location = new Point(28, 216);
        LevelLabel.Name = "LevelLabel";
        LevelLabel.TabIndex = 20;
        LevelLabel.Text = "Progress   65%";

        // LevelSlider
        LevelSlider.Location = new Point(24, 241);
        LevelSlider.Name = "LevelSlider";
        LevelSlider.Size = new Size(484, 32);
        LevelSlider.AccessibleName = "Progress";
        LevelSlider.TabIndex = 21;
        LevelSlider.Value = 65;
        LevelSlider.ValueChanged += Settings_Changed;

        // PreviewProgress
        PreviewProgress.Location = new Point(28, 283);
        PreviewProgress.Name = "PreviewProgress";
        PreviewProgress.Size = new Size(476, 12);
        PreviewProgress.AccessibleName = "Progress preview";
        PreviewProgress.TabIndex = 22;
        PreviewProgress.Value = 65;

        // SampleButton
        SampleButton.Location = new Point(28, 340);
        SampleButton.Name = "SampleButton";
        SampleButton.Size = new Size(476, 48);
        SampleButton.TabIndex = 23;
        SampleButton.Text = "Apply changes";
        SampleButton.Style = XUI.Controls.ButtonStyle.Primary;
        SampleButton.ToolTipText = "Preview the selected appearance.";
        SampleButton.Click += SampleButton_Click;

        // StatusLabel
        StatusLabel.Location = new Point(297, 566);
        StatusLabel.Name = "StatusLabel";
        StatusLabel.TabIndex = 24;
        StatusLabel.Text = "Ready";
        StatusLabel.Style = XUI.Controls.LabelStyle.Accent;

        // ShowcaseForm
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(32, 32, 32);
        ClientSize = new Size(862, 612);
        Controls.Add(HeaderLabel);
        Controls.Add(IntroLabel);
        Controls.Add(ResetButton);
        Controls.Add(ThemeLabel);
        Controls.Add(ThemePicker);
        Controls.Add(ShapeLabel);
        Controls.Add(ShapePicker);
        Controls.Add(RadiusLabel);
        Controls.Add(RadiusSlider);
        Controls.Add(CurveLabel);
        Controls.Add(CurvePicker);
        Controls.Add(DurationLabel);
        Controls.Add(DurationSlider);
        Controls.Add(MotionHint);
        Controls.Add(PreviewPanel);
        Controls.Add(StatusLabel);
        ForeColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Name = "ShowcaseForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "XUI Control Studio";
        Load += ShowcaseForm_Load;
        PreviewPanel.ResumeLayout(false);
        PreviewPanel.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    private XUI.Controls.XLabel HeaderLabel;
    private XUI.Controls.XLabel IntroLabel;
    private XUI.Controls.XButton ResetButton;
    private XUI.Controls.XLabel ThemeLabel;
    private XUI.Controls.XComboBox ThemePicker;
    private XUI.Controls.XLabel ShapeLabel;
    private XUI.Controls.XComboBox ShapePicker;
    private XUI.Controls.XLabel RadiusLabel;
    private XUI.Controls.XTrackBar RadiusSlider;
    private XUI.Controls.XLabel CurveLabel;
    private XUI.Controls.XComboBox CurvePicker;
    private XUI.Controls.XLabel DurationLabel;
    private XUI.Controls.XTrackBar DurationSlider;
    private XUI.Controls.XLabel MotionHint;
    private XUI.Controls.XPanel PreviewPanel;
    private XUI.Controls.XLabel PreviewTitle;
    private XUI.Controls.XLabel CaptionLabel;
    private XUI.Controls.XTextBox CaptionBox;
    private XUI.Controls.XCheckBox ActiveCheck;
    private XUI.Controls.XToggleSwitch GradientSwitch;
    private XUI.Controls.XLabel LevelLabel;
    private XUI.Controls.XTrackBar LevelSlider;
    private XUI.Controls.XProgressBar PreviewProgress;
    private XUI.Controls.XButton SampleButton;
    private XUI.Controls.XLabel StatusLabel;
}
