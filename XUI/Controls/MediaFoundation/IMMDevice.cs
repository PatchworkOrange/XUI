using System.Runtime.InteropServices;

namespace XUI.Controls.MediaFoundation;

/// <summary>
/// IMMDevice (mmdeviceapi.h). Only Activate is called (for IAudioClient).
/// </summary>
[ComImport]
[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMMDevice
{
    void Activate(ref Guid iid, uint clsctx, nint activationParams, out nint service); // void** — wrap with Marshal.GetObjectForIUnknown
    void OpenPropertyStore(int access, out object properties);
    void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    void GetState(out uint state);
}
