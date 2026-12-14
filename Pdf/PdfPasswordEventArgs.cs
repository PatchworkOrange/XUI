using System.ComponentModel;

namespace XUI.Pdf;

public class PdfPasswordEventArgs(string fileName, bool wrongPassword) : CancelEventArgs
{
    public string FileName { get; } = fileName;

    public bool WrongPassword { get; } = wrongPassword;

    public string? Password
 { get; set; }
}
