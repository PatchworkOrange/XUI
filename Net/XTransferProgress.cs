namespace XUI.Net;

public sealed record XTransferProgress(string Name, long Transferred, long Total)
{
    public double Fraction => (Total <= 0) ? 0.0 : Math.Clamp((double)Transferred / (double)Total, 0.0, 1.0);

    public override string ToString()
    {
        return $"{Name}: {XTorrent.HumanSize(Transferred)} / {XTorrent.HumanSize(Total)} ({Fraction:P0})";
    }
}
