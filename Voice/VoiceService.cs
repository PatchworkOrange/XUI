using System.Speech.Recognition;
using System.Speech.Synthesis;

namespace XUI.Voice;

/// <summary>
/// Windows SAPI speech I/O: enumerate voices, speak text (async, off the UI
/// thread), render speech to a WAV file, and recognize speech from a WAV file.
/// Live microphone recognition lives in <see cref="MicrophoneRecognizer"/>.
/// </summary>
public static class VoiceService
{
    public static IReadOnlyList<InstalledVoice> GetVoices()
    {
        using var synth = new SpeechSynthesizer();
        return synth.GetInstalledVoices()
            .Select(v => new InstalledVoice(
                v.VoiceInfo.Name,
                v.VoiceInfo.Culture.Name,
                v.VoiceInfo.Gender.ToString()))
            .ToList();
    }

    /// <summary>
    /// The calm female system voice (Zira preferred — the computer-voice sound), else any female voice.
    /// </summary>
    public static string? PreferredFemaleVoice()
    {
        try
        {
            var voices = GetVoices();
            return voices.FirstOrDefault(v => v.Name.Contains("Zira", StringComparison.OrdinalIgnoreCase))?.Name
                ?? voices.FirstOrDefault(v => string.Equals(v.Gender, "Female", StringComparison.OrdinalIgnoreCase))?.Name
                ?? voices.FirstOrDefault()?.Name;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Makes text speakable: full Windows paths shrink to their file name and
    /// URLs shrink to their host, so she never reads "C colon backslash Users
    /// backslash …" aloud. The transcript still shows the real text — this
    /// only affects what is spoken.
    /// </summary>
    public static string SanitizeForSpeech(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        string s = System.Text.RegularExpressions.Regex.Replace(text,
            @"https?://[^\s""'<>\)\]]+",
            m => ShortenUrl(m.Value));
        s = System.Text.RegularExpressions.Regex.Replace(s,
            @"(?:[A-Za-z]:[\\/]|\\\\)[^\s""'<>|]+",
            m => ShortenPath(m.Value));
        return s;
    }

    private static string ShortenUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            string host = uri.Host;
            if (host.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
            {
                host = host[4..];
            }

            return host.Length > 0 ? host : "a web page";
        }
        catch (UriFormatException)
        {
            return "a web page";
        }
    }

    private static string ShortenPath(string path)
    {
        string trimmed = path.TrimEnd('.', ',', ';', ':', ')', ']');
        string trailing = path[trimmed.Length..];
        int cut = trimmed.LastIndexOfAny(['\\', '/']);
        string name = cut >= 0 ? trimmed[(cut + 1)..] : trimmed;
        return (name.Length > 0 ? name : "a file") + trailing;
    }

    private static CancellationTokenSource? _speechCts;

    /// <summary>
    /// Interrupts whatever is currently being spoken (the Stop talking button).
    /// </summary>
    public static void StopSpeaking()
    {
        try
        {
            _speechCts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public static async Task SpeakAsync(string text, string? voiceName = null, int rate = 0, int volume = 100,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        text = SanitizeForSpeech(text);

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var previous = _speechCts;
        _speechCts = linked;
        try
        {
            previous?.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        try
        {
            // Realistic neural voice first (Piper, when installed — Eve's home
            // carries the female kristin model): overrides the robotic SAPI
            // default for the usual null / Zira-female requests, never for an
            // explicitly different named voice.
            bool wantsFemaleOrDefault = string.IsNullOrWhiteSpace(voiceName)
                || voiceName.Contains("Zira", StringComparison.OrdinalIgnoreCase)
                || voiceName.Contains("Female", StringComparison.OrdinalIgnoreCase);
            if (wantsFemaleOrDefault
                && await NeuralVoiceService.TrySpeakAsync(text, rate, linked.Token).ConfigureAwait(false))
            {
                return;
            }

            await SpeakSapiAsync(text, voiceName, rate, volume, linked.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Stopped via StopSpeaking (or the caller's token) — that is success, quietly.
        }
        finally
        {
            if (ReferenceEquals(_speechCts, linked))
            {
                _speechCts = null;
            }
        }
    }

    private static async Task SpeakSapiAsync(string text, string? voiceName, int rate, int volume,
        CancellationToken ct)
    {
        await Task.Run(async () =>
        {
            ct.ThrowIfCancellationRequested();
            using var synth = CreateSynthesizer(voiceName, rate, volume);
            var done = new TaskCompletionSource();
            EventHandler<SpeakCompletedEventArgs> handler = (_, _) => done.TrySetResult();
            synth.SpeakCompleted += handler;
            using var registration = ct.Register(() =>
            {
                try
                {
                    synth.SpeakAsyncCancelAll();
                }
                catch
                {
                }

                done.TrySetCanceled();
            });
            var prompt = new PromptBuilder();
            prompt.AppendText(text);
            synth.SpeakAsync(prompt);
            await done.Task.ConfigureAwait(false);
            synth.SpeakCompleted -= handler;
        }, ct).ConfigureAwait(false);
    }

    public static void SynthesizeToWaveFile(string text, string path,
        string? voiceName = null, int rate = 0, int volume = 100)
    {
        using var synth = CreateSynthesizer(voiceName, rate, volume);
        synth.SetOutputToWaveFile(path);
        try
        {
            synth.Speak(text);
        }
        finally
        {
            synth.SetOutputToNull();
        }
    }

    /// <summary>
    /// Preferred recognition culture ("en-GB", "en-US"…), set from chat ("use British English").
    /// </summary>
    public static string? PreferredRecognitionCulture
 { get; set; }

    /// <summary>
    /// Cultures of recognizers installed on this machine.
    /// </summary>
    public static IReadOnlyList<string> AvailableRecognitionCultures()
    {
        try
        {
            return SpeechRecognitionEngine.InstalledRecognizers()
                .Select(r => r.Culture.Name).Where(n => n.Length > 0).Distinct().ToList();
        }
        catch (Exception)
        {
            return [];
        }
    }

    /// <summary>
    /// Creates the best recognizer for this speaker: the preferred culture if
    /// set and installed, else the Windows UI culture, else en-US, else first.
    /// Accent mismatch is the #1 cause of "she doesn't understand me", so this
    /// choice matters more than any grammar tuning.
    /// </summary>
    internal static SpeechRecognitionEngine CreateBestEngine()
    {
        var installed = SpeechRecognitionEngine.InstalledRecognizers().ToList();
        if (installed.Count == 0)
        {
            return new SpeechRecognitionEngine();
        }

        var info =
            installed.FirstOrDefault(r => PreferredRecognitionCulture != null
                && string.Equals(r.Culture.Name, PreferredRecognitionCulture, StringComparison.OrdinalIgnoreCase))
            ?? installed.FirstOrDefault(r => string.Equals(r.Culture.Name,
                System.Globalization.CultureInfo.CurrentUICulture.Name, StringComparison.OrdinalIgnoreCase))
            ?? installed.FirstOrDefault(r => string.Equals(r.Culture.Name, "en-US", StringComparison.OrdinalIgnoreCase))
            ?? installed[0];
        return new SpeechRecognitionEngine(info);
    }

    /// <summary>
    /// Recognizes the first utterance in a WAV file; null when nothing was understood. Whisper first when installed.
    /// </summary>
    public static string? RecognizeWaveFile(string path, int timeoutSeconds = 30)
    {
        if (WhisperTranscriber.IsAvailable)
        {
            try
            {
                string? whisperText = WhisperTranscriber.TranscribeAsync(path)
                    .GetAwaiter().GetResult();
                if (!string.IsNullOrWhiteSpace(whisperText))
                {
                    return whisperText;
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException
                                       or System.ComponentModel.Win32Exception)
            {
            }
        }

        using var engine = CreateBestEngine();
        engine.LoadGrammar(new DictationGrammar());
        engine.SetInputToWaveFile(path);
        var result = engine.Recognize(TimeSpan.FromSeconds(timeoutSeconds));
        return result?.Text;
    }

    private static SpeechSynthesizer CreateSynthesizer(string? voiceName, int rate, int volume)
    {
        var synth = new SpeechSynthesizer();
        if (!string.IsNullOrWhiteSpace(voiceName))
        {
            try
            {
                synth.SelectVoice(voiceName);
            }
            catch (Exception)
            { /* fall back to the default voice */
            }
        }

        synth.Rate = Math.Clamp(rate, -10, 10);
        synth.Volume = Math.Clamp(volume, 0, 100);
        return synth;
    }
}
