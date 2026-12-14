#nullable disable

namespace XUI.Navigation;

partial class XNavigationForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        navigationView = new XNavigationView();
        SuspendLayout();
        // 
        // navigationView
        // 
        navigationView.Dock = DockStyle.Fill;
        navigationView.Name = "navigationView";
        navigationView.TabIndex = 0;
        // 
        // XNavigationForm
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(900, 600);
        Controls.Add(navigationView);
        Name = "XNavigationForm";
        ResumeLayout(false);
    }

    /// <summary>
    /// The navigation view (accessible to the designer of derived forms).
    /// </summary>
    protected internal XNavigationView navigationView;
}
