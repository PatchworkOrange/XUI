namespace XUI.Barcodes;

/// <summary>
/// QR error correction: about 7 %, 15 %, 25 % or 30 % of the symbol can be damaged and still read.
/// </summary>
public enum QrErrorCorrection
{
    L,
    M,
    Q,
    H
}
