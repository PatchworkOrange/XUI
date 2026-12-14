namespace XUI.Pdf;

public sealed class PdfPasswordException(bool wrongPassword) : Exception(wrongPassword
    ? "The password is incorrect."
    : "This document is protected by a password.")
{
    public bool WrongPassword { get; } = wrongPassword;
}
