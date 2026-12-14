using System.IO.Compression;
using System.Text;

namespace XUI.Pdf;

public sealed class PdfBuilder
{
    private readonly List<PdfPageCanvas> _pages = new List<PdfPageCanvas>();

    public string Title { get; set; } = "";

    public string Creator { get; set; } = "XUI";

    public int PageCount => _pages.Count;

    public PdfPageCanvas AddPage(double width, double height)
    {
        PdfPageCanvas pdfPageCanvas = new PdfPageCanvas(width, height);
        _pages.Add(pdfPageCanvas);
        return pdfPageCanvas;
    }

    public byte[] Build()
    {
        List<byte[]> objs = new List<byte[]>();
        int first = 6;
        string value = string.Join(" ", _pages.Select((PdfPageCanvas _, int i) => $"{first + i * 2 + 1} 0 R"));
        int nextImage = first + _pages.Count * 2;
        List<List<int>> list = _pages
            .Select((PdfPageCanvas p) => p.Images.Select(((byte[] Data, int Width, int Height) _) => nextImage++).ToList())
            .ToList();
        Obj("<< /Type /Catalog /Pages 2 0 R >>");
        Obj($"<< /Type /Pages /Kids [{value}] /Count {_pages.Count} >>");
        Obj("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        Obj("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");
        Obj($"<< /Title {PdfContent.Literal(Title)} /Creator {PdfContent.Literal(Creator)} /Producer (XUI) /CreationDate (D:{DateTime.Now:yyyyMMddHHmmss}) >>");
        for (int num = 0; num < _pages.Count; num++)
        {
            PdfPageCanvas pdfPageCanvas = _pages[num];
            byte[] bytes = Encoding.Latin1.GetBytes(pdfPageCanvas.Content.ToString());
            byte[] array;
            using (MemoryStream memoryStream = new MemoryStream())
            {
                using (ZLibStream zLibStream = new ZLibStream(memoryStream, CompressionLevel.Optimal, leaveOpen: true))
                {
                    zLibStream.Write(bytes);
                }

                array = memoryStream.ToArray();
            }

            List<byte[]> list2 = objs;
            byte[] bytes2 = Encoding.Latin1.GetBytes($"<< /Length {array.Length} /Filter /FlateDecode >>\nstream\n");
            byte[] array2 = array;
            byte[] bytes3 = Encoding.Latin1.GetBytes("\nendstream");
            int num2 = 0;
            byte[] array3 = new byte[bytes2.Length + array2.Length + bytes3.Length];
            ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(bytes2);
            readOnlySpan.CopyTo(new Span<byte>(array3).Slice(num2, readOnlySpan.Length));
            num2 += readOnlySpan.Length;
            ReadOnlySpan<byte> readOnlySpan2 = new ReadOnlySpan<byte>(array2);
            readOnlySpan2.CopyTo(new Span<byte>(array3).Slice(num2, readOnlySpan2.Length));
            num2 += readOnlySpan2.Length;
            ReadOnlySpan<byte> readOnlySpan3 = new ReadOnlySpan<byte>(bytes3);
            readOnlySpan3.CopyTo(new Span<byte>(array3).Slice(num2, readOnlySpan3.Length));
            num2 += readOnlySpan3.Length;
            list2.Add(array3);
            string value2 = ((pdfPageCanvas.Images.Count == 0)
                ? ""
                : (" /XObject << " + string.Join(" ", list[num].Select((int n, int k) => $"/Im{k} {n} 0 R")) + " >>"));
            Obj($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PdfContent.N(pdfPageCanvas.Width)} {PdfContent.N(pdfPageCanvas.Height)}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >>{value2} >> /Contents {first + num * 2} 0 R >>");
        }

        foreach (PdfPageCanvas page in _pages)
        {
            foreach (var image in page.Images)
            {
                byte[] item = image.Data;
                int item2 = image.Width;
                int item3 = image.Height;
                List<byte[]> list3 = objs;
                byte[] array3 = Encoding.Latin1.GetBytes($"<< /Type /XObject /Subtype /Image /Width {item2} /Height {item3} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /FlateDecode /Length {item.Length} >>\nstream\n");
                byte[] bytes3 = item;
                byte[] array2 = Encoding.Latin1.GetBytes("\nendstream");
                int num2 = 0;
                byte[] bytes2 = new byte[array3.Length + bytes3.Length + array2.Length];
                ReadOnlySpan<byte> readOnlySpan3 = new ReadOnlySpan<byte>(array3);
                readOnlySpan3.CopyTo(new Span<byte>(bytes2).Slice(num2, readOnlySpan3.Length));
                num2 += readOnlySpan3.Length;
                ReadOnlySpan<byte> readOnlySpan2 = new ReadOnlySpan<byte>(bytes3);
                readOnlySpan2.CopyTo(new Span<byte>(bytes2).Slice(num2, readOnlySpan2.Length));
                num2 += readOnlySpan2.Length;
                ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array2);
                readOnlySpan.CopyTo(new Span<byte>(bytes2).Slice(num2, readOnlySpan.Length));
                num2 += readOnlySpan.Length;
                list3.Add(bytes2);
            }
        }

        MemoryStream outp = new MemoryStream();
        try
        {
            W("%PDF-1.4\n%âãÏÓ\n");
            List<long> list4 = new List<long>();
            for (int num3 = 0; num3 < objs.Count; num3++)
            {
                list4.Add(outp.Position);
                W($"{num3 + 1} 0 obj\n");
                outp.Write(objs[num3]);
                W("\nendobj\n");
            }

            long position = outp.Position;
            W($"xref\n0 {objs.Count + 1}\n0000000000 65535 f \n");
            foreach (long item4 in list4)
            {
                W($"{item4:D10} 00000 n \n");
            }

            W($"trailer\n<< /Size {objs.Count + 1} /Root 1 0 R /Info 5 0 R >>\nstartxref\n{position}\n%%EOF\n");
            return outp.ToArray();
        }
        finally
        {
            if (outp != null)
            {
                ((IDisposable)outp).Dispose();
            }
        }

        void Obj(string s)
        {
            objs.Add(Encoding.Latin1.GetBytes(s));
        }

        void W(string s)
        {
            outp.Write(Encoding.Latin1.GetBytes(s));
        }
    }
}
