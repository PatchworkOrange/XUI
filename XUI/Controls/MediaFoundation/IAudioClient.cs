using System.Runtime.InteropServices;

namespace XUI.Controls.MediaFoundation;

/// <summary>
/// IAudioClient (audioclient.h), method order per header. Shared-mode rendering at the mix format.
/// </summary>
[ComImport]
[Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IAudioClient
{
    void Initialize(int shareMode, uint streamFlags, ulong bufferDuration, ulong periodicity,
        ref WaveFormatEx format, nint audioSessionGuid);

    void GetBufferSize(out uint frames);
    void GetStreamLatency(out ulong latency);
    void GetCurrentPadding(out uint frames);
    void IsFormatSupported(int shareMode, ref WaveFormatEx format, out nint closestFormat);
    void GetMixFormat(out nint waveFormatEx);
    void GetDevicePeriod(out ulong defaultPeriod, out ulong minimumPeriod);
    void Start();
    void Stop();
    void Reset();
    void SetEventHandle(nint eventHandle);
    void GetService(ref Guid iid, out nint service); // void** — wrap with Marshal.GetObjectForIUnknown
}
