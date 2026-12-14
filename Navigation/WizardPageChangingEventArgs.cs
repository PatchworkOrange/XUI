using System.ComponentModel;

namespace XUI.Navigation;

public class WizardPageChangingEventArgs(XWizardPage? oldPage, XWizardPage newPage, WizardDirection direction) : CancelEventArgs
{
    public XWizardPage? OldPage { get; } = oldPage;
    public XWizardPage NewPage { get; } = newPage;
    public WizardDirection Direction { get; } = direction;
}
