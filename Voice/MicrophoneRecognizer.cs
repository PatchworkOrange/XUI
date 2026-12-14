using System.Speech.Recognition;

namespace XUI.Voice;

/// <summary>
/// Live dictation from the default microphone (Windows SAPI) using the
/// best-matching installed recognizer for the speaker's culture (see
/// VoiceService.CreateBestEngine). Loads free dictation plus a constrained
/// command grammar so key phrases ("play", "who am I", "turn on the
/// camera"…) get a recognition boost even with an unfamiliar accent.
/// Low-confidence dictation raises <see cref="LowConfidence"/> instead of
/// FinalResult so hosts can ask for a repeat rather than act on garbage.
/// Construction throws when no audio input/recognizer is available.
/// </summary>
public sealed class MicrophoneRecognizer : IDisposable
{
    private readonly SpeechRecognitionEngine? _engine;
    private readonly bool _useWhisper;
    private Thread? _whisperThread;
    private volatile bool _whisperStop;
    private volatile bool _paused;

    /// <summary>
    /// The gigantic recognition vocabulary: every phrase category Eve acts on,
    /// so the constrained grammar boosts exactly the words she must not miss
    /// (dictation still covers everything else). Keep in sync with
    /// ChatCommandParser's naturals — a phrase here should route somewhere.
    /// </summary>
    private static readonly string[] CommandPhrases =
    [
        // identity & memory
        "who am i", "do you know who i am", "eve who am i", "eve do you know who i am",
        "who are you", "what is your name", "what's your name",
        "what can you do", "help", "show me your commands", "list commands", "open the help",
        "who is speaking", "remember my voice as", "this is", "i am", "my name is",
        "what do you know about me", "what do you remember", "recall", "forget that", "remember that",
        // greetings & small talk
        "hello eve", "hi eve", "hey eve", "good morning eve", "good afternoon eve", "good evening eve",
        "good night eve", "goodbye eve", "how are you", "how are you doing", "thank you", "thanks eve",
        "tell me a joke", "tell me something funny", "say that again", "repeat that", "never mind",
        "stop listening", "start listening",
        // time & date
        "what is the time", "what time is it", "what is the date", "what day is today", "what day is it",
        "what is today",
        // media transport & volume
        "play", "play music", "play the video", "play the music", "pause", "pause the video",
        "pause the music", "resume", "stop", "stop the music", "stop the video", "stop playing",
        "turn up the volume", "turn down the volume", "louder", "quieter", "mute", "unmute",
        "set the volume",
        // camera & people
        "turn on the camera", "turn off the camera", "start the camera", "stop the camera",
        "take a picture", "take a photo", "take a snapshot", "take a selfie", "cheese",
        "who is on screen", "who is in this picture", "who is in the picture", "look at this picture",
        "describe this picture", "who is this",
        // tabs & browser dock
        "switch to the browser tab", "switch to the media tab", "switch to the camera tab",
        "switch to the canvas tab", "switch to the ideas tab", "open the browser",
        "go back", "go forward", "reload the page", "refresh the page", "search the browser dock for",
        "focus the input", "focus the chat box",
        // open & close programs
        "open notepad", "open calculator", "open paint", "open file explorer", "open explorer",
        "open spotify", "open youtube", "open visual studio", "open code",
        "close notepad", "launch notepad", "start notepad",
        // web & information question shapes (prefixes get boosted; dictation carries the payload)
        "search the web for", "search for", "look up", "find on the internet", "check online for",
        "search github for", "find on github", "what is", "who is", "who was", "when did", "when was",
        "where is", "why is", "how do i", "how does", "how much is", "explain", "describe",
        "tell me about", "what does that mean", "what is the capital of", "who wrote",
        // mathematics & logic shapes
        "calculate", "truth table for", "distance between", "area of", "perimeter of",
        "midpoint of", "dot product of", "cross product of", "hypotenuse",
        // drawing
        "draw a heart", "draw a cat", "draw a star", "draw a house", "draw a tree", "draw an owl",
        "draw a circle", "draw a triangle", "draw a rectangle", "draw a spiral", "draw something",
        // music
        "what chord is", "guitar chord", "transpose", "chord voicing", "guitar tab",
        // files, code & self
        "read the file", "find in my code", "search my files", "search my code", "learn this",
        "study this", "how have you grown", "what have you learned", "check your status",
        "self improve", "start self improvement", "open the growth lab", "open the eve lab",
        "start the turing test", "open the grand examination",
        // speech culture
        "use british english", "use american english", "use australian english",
        "install british speech recognition", "install american speech recognition",
        // Eve-prefixed variants (wake word included in the utterance)
        "eve play", "eve pause", "eve stop", "eve who am i", "eve take a picture",
        "eve turn on the camera", "eve turn off the camera", "eve turn up the volume",
        "eve turn down the volume", "eve switch to the media tab", "eve switch to the camera tab",
        "eve switch to the browser tab", "eve open notepad", "eve what is the time",
        "eve mute", "eve stop listening", "eve draw a heart",
        // everyday assistant
        "set a timer", "remind me to", "what is the weather", "how is the weather", "tell me the news",
        "search the news for", "what is my name", "how old are you", "are you alive",
        "do you like music", "sing a song", "play something", "play some music", "next track",
        "previous track", "skip this song", "shuffle", "repeat the song", "rewind", "fast forward",
        // learning & self
        "learn this file", "study this topic", "remember this", "forget everything", "reset your brain",
        "how smart are you", "show me your growth", "improve yourself", "build upon yourself",
        "inspect the other ais", "ask the other models", "synthesize the answers",
        // people & camera extras
        "turn the camera on", "show me the camera", "look at the camera", "smile for the picture",
        "who is this person", "describe this person", "how many people do you see", "count the people",
        // files & code
        "read my notes", "open my downloads", "find the file", "translate this to python",
        "translate this to java", "translate this to csharp", "debug this code", "explain this code",
    ];

    private Grammar? _commandsGrammar;
    private string[] _commandPhrases = CommandPhrases;

    public MicrophoneRecognizer()
    {
        _useWhisper = WhisperTranscriber.IsAvailable;
        if (_useWhisper)
        {
            return; // whisper mode: no SAPI engine at all
        }

        _engine = VoiceService.CreateBestEngine();
        var dictation = new DictationGrammar { Name = "dictation" };
        _engine.LoadGrammar(dictation);
        LoadCommandsGrammar(_commandPhrases);

        _engine.SpeechHypothesized += (_, e) => InterimResult?.Invoke(e.Result.Text);
        _engine.SpeechRecognized += (_, e) =>
        {
            if (e.Result == null || string.IsNullOrWhiteSpace(e.Result.Text))
            {
                return;
            }

            bool isCommandGrammar = string.Equals(e.Result.Grammar?.Name, "eve-commands", StringComparison.Ordinal);
            double threshold = isCommandGrammar ? 0.10 : 0.35;
            if (e.Result.Confidence >= threshold)
            {
                FinalResult?.Invoke(e.Result.Text);
            }
            else
            {
                LowConfidence?.Invoke(e.Result.Text);
            }
        };
    }

    private void LoadCommandsGrammar(string[] phrases)
    {
        if (_engine == null)
        {
            return;
        }

        var choices = new Choices(phrases);
        _commandsGrammar = new Grammar(new GrammarBuilder(choices)) { Name = "eve-commands" };
        _engine.LoadGrammar(_commandsGrammar);
    }

    /// <summary>
    /// Rebuilds the command grammar with extra phrases (e.g. "play &lt;local
    /// song&gt;" from the user's music library) so the recognizer snaps garbled
    /// audio to known titles. Call while not listening; takes effect on Start.
    /// </summary>
    public void SetCommandPhrases(IEnumerable<string> extraPhrases)
    {
        var merged = CommandPhrases.Concat(extraPhrases)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (merged.SequenceEqual(_commandPhrases, StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        _commandPhrases = merged;
        if (IsListening)
        {
            return; // applied on next Start via EnsureCommandsGrammar
        }

        _needsGrammarReload = true;
    }

    private bool _needsGrammarReload;

    private void EnsureCommandsGrammar()
    {
        if (_engine == null || !_needsGrammarReload)
        {
            return;
        }

        _needsGrammarReload = false;
        try
        {
            if (_commandsGrammar != null)
            {
                _engine.UnloadGrammar(_commandsGrammar);
            }
        }
        catch (Exception)
        {
        }

        LoadCommandsGrammar(_commandPhrases);
    }

    public event Action<string>? InterimResult;
    public event Action<string>? FinalResult;

    /// <summary>
    /// Raised instead of FinalResult when confidence is too low to act on.
    /// </summary>
    public event Action<string>? LowConfidence;

    /// <summary>
    /// Which engine is listening: "whisper" (neural, preferred) or "sapi".
    /// </summary>
    public string BackendName => _useWhisper ? "whisper" : "sapi";

    /// <summary>
    /// Culture of the recognizer actually in use (e.g. "en-US"), or "whisper" in whisper mode.
    /// </summary>
    public string SelectedCultureName => _useWhisper ? "whisper" : _engine?.RecognizerInfo?.Culture?.Name ?? "";

    public bool IsListening
 { get; private set; }

    /// <summary>
    /// True while paused (session open, recognition held — e.g. while Eve speaks, so she never hears herself).
    /// </summary>
    public bool IsPaused => _paused;

    /// <summary>
    /// Non-throwing probe: is there a recognizer + default audio input on this machine?
    /// </summary>
    public static bool HasDefaultAudioInput()
    {
        if (WhisperTranscriber.IsAvailable)
        {
            return true; // WASAPI capture decides at Start time
        }

        try
        {
            using var engine = VoiceService.CreateBestEngine();
            engine.SetInputToDefaultAudioDevice();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public void Start()
    {
        if (IsListening)
        {
            return;
        }

        if (_useWhisper)
        {
            _whisperStop = false;
            _paused = false;
            _whisperThread = new Thread(WhisperLoop)
            {
                IsBackground = true,
                Name = "EveWhisperMic"
            };
            _whisperThread.Start();
            IsListening = true;
            return;
        }

        EnsureCommandsGrammar();
        _engine!.SetInputToDefaultAudioDevice();
        _engine.RecognizeAsync(RecognizeMode.Multiple);
        IsListening = true;
        _paused = false;
    }

    /// <summary>
    /// Hold recognition without ending the session (no-op unless listening).
    /// </summary>
    public void Pause()
    {
        if (!IsListening || _paused)
        {
            return;
        }

        if (_useWhisper)
        {
            _paused = true;
            return;
        }

        try
        {
            _engine!.RecognizeAsyncStop();
        }
        catch (Exception)
        {
        }

        _paused = true;
    }

    /// <summary>
    /// Resume recognition after <see cref="Pause"/> within the same session.
    /// </summary>
    public void Resume()
    {
        if (!IsListening || !_paused)
        {
            return;
        }

        if (_useWhisper)
        {
            _paused = false;
            return;
        }

        try
        {
            _engine!.RecognizeAsync(RecognizeMode.Multiple);
            _paused = false;
        }
        catch (Exception)
        {
        }
    }

    public void Stop()
    {
        if (!IsListening)
        {
            return;
        }

        if (_useWhisper)
        {
            _whisperStop = true;
            _paused = false;
            try
            {
                _whisperThread?.Join(2500);
            }
            catch (Exception)
            {
            }

            _whisperThread = null;
            IsListening = false;
            return;
        }

        try
        {
            _engine!.RecognizeAsyncStop();
        }
        catch (Exception)
        {
        }

        IsListening = false;
        _paused = false;
    }

    public void Dispose()
    {
        Stop();
        _engine?.Dispose();
    }

    // ------------------------------------------------------------ whisper mode

    private void WhisperLoop()
    {
        XUI.Controls.MediaFoundation.IAudioClient? client = null;
        try
        {
            client = WasapiRecorder.CreateCaptureClient(out var capture, out var format);
            int frameBytes = Math.Max(2, format.Channels * 2);
            var segment = new List<byte>();
            bool speaking = false;
            long lastLoudTick = 0;
            double noiseFloor = 0.008;
            double segmentRmsSum = 0;
            long segmentSamples = 0;
            client.Start();
            while (!_whisperStop)
            {
                if (_paused)
                {
                    // Drain packets instead of sleeping unread: otherwise her own
                    // TTS accumulates in the WASAPI buffer and gets transcribed
                    // back at her the moment she resumes (the scrolling-apology bug).
                    try
                    {
                        capture.GetNextPacketSize(out uint pausedPacketFrames);
                        if (pausedPacketFrames > 0)
                        {
                            capture.GetBuffer(out _, out uint framesToDrop, out _, out _, out _);
                            capture.ReleaseBuffer(framesToDrop);
                        }
                        else
                        {
                            Thread.Sleep(10);
                        }
                    }
                    catch (Exception)
                    {
                        Thread.Sleep(20);
                    }

                    segment.Clear();
                    speaking = false;
                    continue;
                }

                capture.GetNextPacketSize(out uint packetFrames);
                if (packetFrames == 0)
                {
                    Thread.Sleep(10);
                    continue;
                }

                capture.GetBuffer(out nint data, out uint frames, out uint flags, out _, out _);
                long chunkLen = (long)frames * frameBytes;
                if (chunkLen < 0 || chunkLen > 64_000_000)
                {
                    capture.ReleaseBuffer(frames);
                    continue;
                }

                var chunk = new byte[(int)chunkLen];
                try
                {
                    if ((flags & 0x2) == 0 && chunk.Length > 0)
                    {
                        System.Runtime.InteropServices.Marshal.Copy(data, chunk, 0, chunk.Length);
                    }
                }
                finally
                {
                    capture.ReleaseBuffer(frames);
                }

                double rms = (flags & 0x2) != 0 ? 0 : ComputeRms(chunk);
                if (!speaking)
                {
                    noiseFloor = Math.Min(0.05, Math.Max(0.004, Math.Min(noiseFloor * 1.002 + 0.00002, rms > 0 ? rms : noiseFloor)));
                }

                double threshold = Math.Max(0.035, noiseFloor * 4);
                bool loud = rms > threshold;
                long now = Environment.TickCount64;
                if (loud)
                {
                    if (!speaking)
                    {
                        speaking = true;
                        segment.Clear();
                        segmentRmsSum = 0;
                        segmentSamples = 0;
                    }

                    segment.AddRange(chunk);
                    segmentRmsSum += rms * (chunk.Length / 2);
                    segmentSamples += chunk.Length / 2;
                    lastLoudTick = now;
                }
                else if (speaking)
                {
                    segment.AddRange(chunk);
                    if (now - lastLoudTick > 700)
                    {
                        double avgRms = segmentSamples > 0 ? segmentRmsSum / segmentSamples : 0;
                        if (avgRms >= 0.03)
                        {
                            TranscribeSegment(segment, format);
                        }

                        segment.Clear();
                        speaking = false;
                    }
                }

                if (speaking && segment.Count > frameBytes * (int)format.SamplesPerSec * 20)
                {
                    double avgRms = segmentSamples > 0 ? segmentRmsSum / segmentSamples : 0;
                    if (avgRms >= 0.03)
                    {
                        TranscribeSegment(segment, format);
                    }

                    segment.Clear();
                    speaking = false;
                }
            }

            try
            {
                client.Stop();
            }
            catch (Exception)
            {
            }
        }
        catch (Exception ex)
        {
            if (!_whisperStop)
            {
                LowConfidence?.Invoke($"Whisper capture failed: {ex.Message}");
            }
        }
    }

    private static readonly HashSet<string> WhisperHallucinations = new(StringComparer.OrdinalIgnoreCase)
    {
        // Classic Whisper-on-silence/noise hallucinations — never worth acting on.
        "thank you", "thanks", "thank you for watching", "thanks for watching",
        "i'm sorry", "sorry", "you", "bye", "okay", "thank you.", "you're welcome",
    };

    private void TranscribeSegment(List<byte> segment, XUI.Controls.MediaFoundation.WaveFormatEx format)
    {
        int frameBytes = Math.Max(2, format.Channels * 2);
        if (segment.Count < frameBytes * (int)format.SamplesPerSec * 70 / 100)
        {
            return; // <700 ms: noise blip
        }

        string path = Path.Combine(Path.GetTempPath(), $"eve-whisper-{Guid.NewGuid():N}.wav");
        try
        {
            WasapiRecorder.WriteWav16(path, format, segment);
            string? text = WhisperTranscriber.TranscribeAsync(path).GetAwaiter().GetResult();
            if (!string.IsNullOrWhiteSpace(text)
                && !WhisperHallucinations.Contains(text.Trim().TrimEnd('.', '!').ToLowerInvariant()))
            {
                FinalResult?.Invoke(text.Trim());
            }
        }
        catch (Exception)
        { /* transcription hiccup: drop this segment quietly */
        }
        finally
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
            }
        }
    }

    private static double ComputeRms(byte[] chunk)
    {
        if (chunk.Length < 2)
        {
            return 0;
        }

        double sum = 0;
        int n = 0;
        for (int i = 0; i + 1 < chunk.Length; i += 2)
        {
            double s = BitConverter.ToInt16(chunk, i) / 32768.0;
            sum += s * s;
            n++;
        }

        return n == 0 ? 0 : Math.Sqrt(sum / n);
    }
}
