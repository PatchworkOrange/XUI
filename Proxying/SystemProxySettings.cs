using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace XUI.Proxying;

/// <summary>
/// Reads/writes the per-user WinINET proxy settings
/// (HKCU\...\Internet Settings) and notifies WinINET so running browsers pick
/// up changes. Used to apply the rotated proxy system-wide; callers should
/// snapshot with <see cref="GetCurrent"/> first and <see cref="Restore"/> on exit.
/// </summary>
public static class SystemProxySettings
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";

    public static SystemProxyState GetCurrent()
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
        if (key == null)
        {
            return new SystemProxyState(false, null, null);
        }

        bool enabled = Convert.ToInt32(key.GetValue("ProxyEnable") ?? 0) != 0;
        string? server = key.GetValue("ProxyServer") as string;
        string? over = key.GetValue("ProxyOverride") as string;
        return new SystemProxyState(enabled, server, over);
    }

    /// <summary>
    /// Routes Windows HTTP/HTTPS traffic through the given proxy.
    /// </summary>
    public static void Apply(ProxyEndpoint proxy)
    {
        string server = proxy.Scheme.StartsWith("socks", StringComparison.OrdinalIgnoreCase)
            ? $"socks={proxy.Host}:{proxy.Port}"
            : $"{proxy.Host}:{proxy.Port}";
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath, writable: true)
            ?? throw new InvalidOperationException("Internet Settings key unavailable.");
        key.SetValue("ProxyEnable", 1, RegistryValueKind.DWord);
        key.SetValue("ProxyServer", server);
        key.SetValue("ProxyOverride", "<local>");
        NotifyChanged();
    }

    /// <summary>
    /// Disables the per-user proxy (direct connections).
    /// </summary>
    public static void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath, writable: true);
        key?.SetValue("ProxyEnable", 0, RegistryValueKind.DWord);
        NotifyChanged();
    }

    /// <summary>
    /// Restores a previously captured <see cref="SystemProxyState"/>.
    /// </summary>
    public static void Restore(SystemProxyState state)
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath, writable: true);
        if (key == null)
        {
            return;
        }

        key.SetValue("ProxyEnable", state.Enabled ? 1 : 0, RegistryValueKind.DWord);
        if (state.Server != null)
        {
            key.SetValue("ProxyServer", state.Server);
        }

        if (state.Override != null)
        {
            key.SetValue("ProxyOverride", state.Override);
        }

        NotifyChanged();
    }

    private static void NotifyChanged()
    {
        const int InternetOptionSettingsChanged = 39;
        const int InternetOptionRefresh = 37;
        InternetSetOption(IntPtr.Zero, InternetOptionSettingsChanged, IntPtr.Zero, 0);
        InternetSetOption(IntPtr.Zero, InternetOptionRefresh, IntPtr.Zero, 0);
    }

    [DllImport("wininet.dll", SetLastError = true)]
    private static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);
}
