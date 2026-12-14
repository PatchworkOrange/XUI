using System.Runtime.InteropServices;

namespace XUI.Controls.MediaFoundation;

/// <summary>
/// IMMDeviceEnumerator (mmdeviceapi.h), method order per header.
/// </summary>
[ComImport]
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMMDeviceEnumerator
{
    void EnumAudioEndpoints(int dataFlow, uint stateMask, out object devices);
    void GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
}
