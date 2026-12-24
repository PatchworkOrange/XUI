using System.ComponentModel;

namespace XUI.Controls;

internal static class DesignEnvironment
{
    // Nested controls may have no site, even when their owner is being designed.
    public static bool IsDesignMode(Control control)
    {
        if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
        {
            return true;
        }

        for (Control? current = control; current != null; current = current.Parent)
        {
            if (current.Site?.DesignMode == true)
            {
                return true;
            }
        }

        return false;
    }
}
