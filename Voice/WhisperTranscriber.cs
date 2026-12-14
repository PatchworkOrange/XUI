using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace XUI.Voice;

/// <summary>
/// Offline neural speech-to-text via a local whisper.cpp install
/// (Eve's home Voice\whisper: main.exe/whisper-cli.exe + ggml model).
/// Dramatically more robust than Windows SAPI dictation with a far USB mic
/// and accented speech. Falls back to SAPI when not installed.
/// </summary>
public static class WhisperTranscriber
{
    private static (string Exe, string Model)? _found;
    private static bool _probed;

    public static bool IsAvailable => Find() != null;

    public static string? Describe() => Find() is { } f ? $"Whisper ({Path.GetFileName(f.Model)})" : null;

    private static (string Exe, string Model)? Find()
    {
        if (_probed)
        {
            return _found;
        }

        _probed = true;
        foreach (string root in CandidateRoots())
        {
            string? exe = FirstExisting(
                Path.Combine(root, "whisper", "whisper-cli.exe"),
                Path.Combine(root, "whisper", "main.exe"),
                Path.Combine(root, "whisper-cli.exe"),
                Path.Combine(root, "main.exe"));
            if (exe == null)
            {
                continue;
            }

            string whisperDir = Path.GetDirectoryName(exe)!;
            string? model = FirstExisting(
                Path.Combine(whisperDir, "ggml-base.en.bin"),
                Path.Combine(root, "ggml-base.en.bin"),
                Path.Combine(whisperDir, "ggml-small.en.bin"),
                Path.Combine(whisperDir, "ggml-tiny.en.bin"));
            model ??= TryFindAnyModel(whisperDir) ?? TryFindAnyModel(root);
            if (model == null)
            {
                continue;
            }

            _found = (exe, model);
            return _found;
        }

        return null;
    }

    private static string? TryFindAnyModel(string dir)
    {
        try
        {
            return Directory.Exists(dir)
                ? Directory.EnumerateFiles(dir, "ggml-*.bin").OrderBy(p => p.Length).FirstOrDefault()
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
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
    /// Transcribes a WAV file; null when whisper is unavailable or nothing was recognised.
    /// </summary>
    public static async Task<string?> TranscribeAsync(string wavPath, CancellationToken ct = default)
    {
        var found = Find();
        if (found == null || !File.Exists(wavPath))
        {
            return null;
        }

        string whisperInput = ResampleTo16k(wavPath);
        try
        {
            return await TranscribeCoreAsync(found.Value.Exe, found.Value.Model, whisperInput, ct).ConfigureAwait(false);
        }
        finally
        {
            if (!string.Equals(whisperInput, wavPath, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    File.Delete(whisperInput);
                }
                catch (IOException)
                {
                }
            }
        }
    }

    /// <summary>
    /// whisper.cpp's main rejects non-16 kHz WAVs ("must be 16 kHz") — resample PCM16 here.
    /// </summary>
    private static string ResampleTo16k(string sourcePath)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(sourcePath);
            if (bytes.Length < 44)
            {
                return sourcePath;
            }

            int channels = 1;
            int rate = 16000;
            int dataStart = -1;
            int dataLen = 0;
            int pos = 12;
            while (pos + 8 <= bytes.Length)
            {
                string id = Encoding.ASCII.GetString(bytes, pos, 4);
                int size = BitConverter.ToInt32(bytes, pos + 4);
                if (id == "fmt " && size >= 16 && pos + 24 <= bytes.Length)
                {
                    channels = Math.Max(1, (int)BitConverter.ToUInt16(bytes, pos + 10));
                    rate = BitConverter.ToInt32(bytes, pos + 12);
                    if (BitConverter.ToUInt16(bytes, pos + 22) != 16)
                    {
                        return sourcePath;
                    }
                }
                else if (id == "data")
                {
                    dataStart = pos + 8;
                    dataLen = Math.Min(size, bytes.Length - dataStart);
                    break;
                }

                pos += 8 + size + (size & 1);
            }

            if (dataStart < 0 || rate <= 0)
            {
                return sourcePath;
            }

            if (rate == 16000 && channels == 1)
            {
                return sourcePath;
            }

            var mono = new List<short>();
            int frameBytes = 2 * channels;
            for (int i = 0; i + frameBytes <= dataLen; i += frameBytes)
            {
                int sum = 0;
                for (int ch = 0; ch < channels; ch++)
                {
                    sum += BitConverter.ToInt16(bytes, dataStart + i + ch * 2);
                }

                mono.Add((short)(sum / channels));
            }

            var resampled = new List<short>();
            double step = rate / 16000.0;
            for (double p = 0; p + 1 < mono.Count; p += step)
            {
                int i0 = (int)p;
                double frac = p - i0;
                resampled.Add((short)(mono[i0] * (1 - frac) + mono[i0 + 1] * frac));
            }

            string outPath = Path.Combine(Path.GetTempPath(), $"eve-whisper16k-{Guid.NewGuid():N}.wav");
            using (var fs = File.Create(outPath))
            {
                using (var bw = new BinaryWriter(fs))
                {
                    bw.Write("RIFF"u8);
                    bw.Write(36 + resampled.Count * 2);
                    bw.Write("WAVE"u8);
                    bw.Write("fmt "u8);
                    bw.Write(16);
                    bw.Write((short)1);
                    bw.Write((short)1);
                    bw.Write(16000);
                    bw.Write(32000);
                    bw.Write((short)2);
                    bw.Write((short)16);
                    bw.Write("data"u8);
                    bw.Write(resampled.Count * 2);
                    foreach (short s in resampled)
                    {
                        bw.Write(s);
                    }
                }
            }

            return outPath;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return sourcePath;
        }
    }

    private static async Task<string?> TranscribeCoreAsync(string exe, string model, string wavPath, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (string arg in new[] { "-m", model, "-f", wavPath, "-l", "en", "-nt", "-t", "4" })
        {
            psi.ArgumentList.Add(arg);
        }

        using var process = Process.Start(psi);
        if (process == null)
        {
            return null;
        }

        using var killReg = ct.Register(() =>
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
        bool exited;
        try
        {
            exited = await Task.Run(() => process.WaitForExit(120_000), ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }

        if (!exited)
        {
            try
            {
                process.Kill();
            }
            catch (InvalidOperationException)
            {
            }

            return null;
        }

        string stdout = SafeRead(stdoutTask);
        _ = SafeRead(stderrTask);
        if (process.ExitCode != 0 && stdout.Trim().Length == 0)
        {
            return null;
        }

        return CleanTranscript(stdout);
    }

    /// <summary>
    /// Strips whisper timestamp brackets/segment markers, joins lines into one transcript.
    /// </summary>
    public static string? CleanTranscript(string stdout)
    {
        if (string.IsNullOrWhiteSpace(stdout))
        {
            return null;
        }

        if (stdout.Contains("usage:", StringComparison.OrdinalIgnoreCase))
        {
            return null; // bad-flag help dump, not speech
        }

        var parts = new List<string>();
        foreach (string rawLine in stdout.Replace("\r\n", "\n").Split('\n'))
        {
            string line = Regex.Replace(rawLine.Trim(), @"^\[[^\]]*\]\s*", "").Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith("ggml_", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            parts.Add(line);
        }

        string joined = string.Join(" ", parts).Trim();
        return joined.Length > 0 ? joined : null;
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
