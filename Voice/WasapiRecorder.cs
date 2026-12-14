using System.Runtime.InteropServices;
using XUI.Controls.MediaFoundation;

namespace XUI.Voice;

/// <summary>
/// One-shot microphone recording via WASAPI capture (default multimedia
/// input endpoint, PCM16): records N seconds to a WAV file suitable for
/// <see cref="VoicePrintService"/>. Returns null (with the failure in
/// <paramref name="error"/>) when no mic/permission is available — never throws.
/// </summary>
public static class WasapiRecorder
{
    public static string? RecordSeconds(double seconds, out string error, CancellationToken ct = default)
    {
        error = "";
        try
        {
            return RecordInner(seconds, ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return null;
        }
    }

    /// <summary>
    /// Creates a started-ready WASAPI capture client (default input, PCM16 at mix rate/channels).
    /// </summary>
    public static IAudioClient CreateCaptureClient(out IAudioCaptureClient capture, out WaveFormatEx format)
    {
        var enumerator = (IMMDeviceEnumerator)Activator.CreateInstance(
            Type.GetTypeFromCLSID(MfNative.ClsidMmDeviceEnumerator, throwOnError: true)!)!;
        enumerator.GetDefaultAudioEndpoint(1, 1, out IMMDevice device); // eCapture, eMultimedia
        Guid clientIid = MfNative.IidAudioClient;
        device.Activate(ref clientIid, 23, nint.Zero, out nint clientPtr);
        var client = (IAudioClient)Marshal.GetObjectForIUnknown(clientPtr)!;

        client.GetMixFormat(out nint fmtPtr);
        WaveFormatEx mix;
        try
        {
            mix = Marshal.PtrToStructure<WaveFormatEx>(fmtPtr);
        }
        finally
        {
            Marshal.FreeCoTaskMem(fmtPtr);
        }

        format = new WaveFormatEx
        {
            FormatTag = 1,
            Channels = mix.Channels,
            SamplesPerSec = mix.SamplesPerSec,
            BitsPerSample = 16,
            BlockAlign = (ushort)(mix.Channels * 2),
            AvgBytesPerSec = mix.SamplesPerSec * mix.Channels * 2,
            ExtraSize = 0,
        };
        client.Initialize(0, 0, 0, 0, ref format, nint.Zero);
        Guid captureIid = MfNative.IidAudioCaptureClient;
        client.GetService(ref captureIid, out nint capturePtr);
        capture = (IAudioCaptureClient)Marshal.GetObjectForIUnknown(capturePtr)!;
        return client;
    }

    private static string? RecordInner(double seconds, CancellationToken ct)
    {
        var client = CreateCaptureClient(out var capture, out var pcm);
        int frameBytes = pcm.Channels * 2;

        var samples = new List<byte>();
        client.Start();
        try
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            while (watch.Elapsed.TotalSeconds < seconds && !ct.IsCancellationRequested)
            {
                capture.GetNextPacketSize(out uint packetFrames);
                if (packetFrames == 0)
                {
                    Thread.Sleep(10);
                    continue;
                }

                capture.GetBuffer(out nint data, out uint framesToRead, out uint flags, out _, out _);
                long byteCountLong = (long)framesToRead * frameBytes;
                if (byteCountLong < 0 || byteCountLong > 64_000_000)
                {
                    capture.ReleaseBuffer(framesToRead);
                    continue;
                }

                try
                {
                    int byteCount = (int)byteCountLong;
                    var chunk = new byte[byteCount];
                    Marshal.Copy(data, chunk, 0, byteCount);
                    samples.AddRange(chunk);
                }
                finally
                {
                    capture.ReleaseBuffer(framesToRead);
                }

                _ = flags;
            }
        }
        finally
        {
            client.Stop();
        }

        ct.ThrowIfCancellationRequested();
        string path = Path.Combine(Path.GetTempPath(), $"eve-mic-{Guid.NewGuid():N}.wav");
        WriteWav16(path, pcm, samples);
        return path;
    }

    public static void WriteWav16(string path, WaveFormatEx format, List<byte> pcmBytes)
    {
        using var fs = File.Create(path);
        using var bw = new BinaryWriter(fs);
        bw.Write("RIFF"u8);
        bw.Write(36 + pcmBytes.Count);
        bw.Write("WAVE"u8);
        bw.Write("fmt "u8);
        bw.Write(16);
        bw.Write((short)1);
        bw.Write(format.Channels);
        bw.Write(format.SamplesPerSec);
        bw.Write(format.AvgBytesPerSec);
        bw.Write(format.BlockAlign);
        bw.Write((short)16);
        bw.Write("data"u8);
        bw.Write(pcmBytes.Count);
        bw.Write(pcmBytes.ToArray());
    }
}
