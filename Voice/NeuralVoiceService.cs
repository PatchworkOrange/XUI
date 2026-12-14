using System.Diagnostics;
using System.Media;

namespace XUI.Voice;

/// <summary>
/// Realistic neural speech via a local Piper install (offline, no cloud):
/// renders text to a WAV with the piper binary + voice model, then plays it.
/// Eve's voice lives under her home (E:\___EVE___\Voice by default) next to
/// piper.exe and en_US-kristin-medium.onnx; %LOCALAPPDATA%\Eve\Voice and a
/// Voice folder beside the exe are also probed. When Piper isn't installed
/// <see cref="IsAvailable"/> is false and callers fall back to SAPI.
/// </summary>
public static class NeuralVoiceService
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    /// <summary>
    /// Cached probe result (null = not probed yet).
    /// </summary>
    private static (string Exe, string Model, string Config)? _found;

    private static bool _probed;

    public static bool IsAvailable => Find() != null;

    /// <summary>
    /// Human-readable description of the installed neural voice, if any.
    /// </summary>
    public static string? Describe()
    {
        var found = Find();
        return found == null ? null : $"Piper neural voice: {Path.GetFileName(found.Value.Model)}";
    }

    private static (string Exe, string Model, string Config)? Find()
    {
        if (_probed)
        {
            return _found;
        }

        _probed = true;

        foreach (string root in CandidateRoots())
        {
            string? exe = FirstExisting(
                Path.Combine(root, "piper", "piper.exe"),
                Path.Combine(root, "piper.exe"));
            if (exe == null)
            {
                continue;
            }

            // Female voices first (kristin verified working), then any model present.
            string? model = FirstExisting(
                Path.Combine(root, "en_US-kristin-medium.onnx"),
                Path.Combine(root, "en_US-amy-medium.onnx"),
                Path.Combine(root, "en_US-lessac-medium.onnx"));
            if (model == null)
            {
                try
                {
                    model = Directory.EnumerateFiles(root, "*.onnx").FirstOrDefault();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }

            if (model == null)
            {
                continue;
            }

            string config = model + ".json";
            if (!File.Exists(config))
            {
                continue;
            }

            _found = (exe, model, config);
            return _found;
        }

        return null;
    }

    private static IEnumerable<string> CandidateRoots()
    {
        string? env = Environment.GetEnvironmentVariable("EVE_VOICE_DIR");
        if (!string.IsNullOrWhiteSpace(env))
        {
            yield return env;
        }

        yield return @"E:\___EVE___\Voice";
        yield return Path.Combine(AppContext.BaseDirectory, "Voice");
        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Eve", "Voice");
    }

    private static string? FirstExisting(params string[] candidates) =>
        candidates.FirstOrDefault(File.Exists);

    /// <summary>
    /// Speaks with Piper and plays the result. Rate maps to Piper's
    /// length-scale (lower = faster): rate 0 ≈ natural, +2 brisk.
    /// Returns false when Piper is unavailable or synthesis/playback fails,
    /// so the caller can fall back to SAPI.
    /// </summary>
    public static async Task<bool> TrySpeakAsync(string text, int rate = 1, CancellationToken ct = default)
    {
        var found = Find();
        if (found == null || string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        await Gate.WaitAsync(ct).ConfigureAwait(false);
        string wav = "";
        CancellationTokenRegistration killRegistration = default;
        try
        {
            wav = Path.Combine(Path.GetTempPath(), $"eve-voice-{Guid.NewGuid():N}.wav");
            double lengthScale = Math.Clamp(1.05 - rate * 0.07, 0.7, 1.3);

            var psi = new ProcessStartInfo(found.Value.Exe)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            psi.ArgumentList.Add("--model");
            psi.ArgumentList.Add(found.Value.Model);
            psi.ArgumentList.Add("--config");
            psi.ArgumentList.Add(found.Value.Config);
            psi.ArgumentList.Add("--output_file");
            psi.ArgumentList.Add(wav);
            psi.ArgumentList.Add("--length-scale");
            psi.ArgumentList.Add(lengthScale.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));

            using var process = Process.Start(psi);
            if (process == null)
            {
                return false;
            }

            killRegistration = ct.Register(() =>
            {
                try
                {
                    process.Kill();
                }
                catch (InvalidOperationException)
                {
                }
            });
            Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
            Task<string> stderrTask = process.StandardError.ReadToEndAsync(ct);
            await process.StandardInput.WriteAsync(text.AsMemory(), ct).ConfigureAwait(false);
            process.StandardInput.Close();
            bool exited = await Task.Run(() => process.WaitForExit(120_000), ct).ConfigureAwait(false);
            if (!exited)
            {
                try
                {
                    process.Kill();
                }
                catch (InvalidOperationException)
                {
                }

                _ = SafeRead(stderrTask);
                return false;
            }

            _ = SafeRead(stderrTask);
            _ = SafeRead(stdoutTask);
            if (process.ExitCode != 0 || !File.Exists(wav))
            {
                return false;
            }

            using var player = new SoundPlayer(wav);
            player.Play();
            await Task.Delay(EstimateDuration(wav) + TimeSpan.FromMilliseconds(400), ct).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex) when (ex is IOException
            or UnauthorizedAccessException
            or InvalidOperationException
            or System.ComponentModel.Win32Exception)
        {
            return false;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        finally
        {
            killRegistration.Dispose();
            try
            {
                if (wav.Length > 0 && File.Exists(wav))
                {
                    File.Delete(wav);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }

            Gate.Release();
        }
    }

    private static TimeSpan EstimateDuration(string wav)
    {
        try
        {
            long len = new FileInfo(wav).Length;
            // 22050 Hz × 16-bit mono ≈ 44100 bytes/sec of audio payload.
            double seconds = Math.Max(0, len - 44) / 44100.0;
            return TimeSpan.FromSeconds(Math.Clamp(seconds, 0.2, 120));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return TimeSpan.FromSeconds(2);
        }
    }

    private static string SafeRead(Task<string> task)
    {
        try
        {
            return task.GetAwaiter().GetResult();
        }
        catch (Exception)
        {
            return "";
        }
    }
}
