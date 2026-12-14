namespace XUI.Media;

/// <summary>
/// PCM format of a WAV stream.
/// </summary>
public sealed record XWavFormat(int SampleRate, int Channels, int BitsPerSample, bool IsFloat = false)
{
    public int BlockAlign => Channels * (BitsPerSample / 8);
    public int ByteRate => SampleRate * BlockAlign;

    public override string ToString() => $"{SampleRate} Hz, {Channels}ch, {BitsPerSample}-bit{(IsFloat ? " float" : "")}";
}
