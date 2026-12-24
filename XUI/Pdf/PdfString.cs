using System.Text;

namespace XUI.Pdf;

internal sealed class PdfString(byte[] bytes)
{
    public byte[] Bytes { get; set; } = bytes;

    public override string ToString()
    {
        return Encoding.Latin1.GetString(Bytes);
    }
}
