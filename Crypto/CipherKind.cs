using System.Security.Cryptography;

namespace XUI.Crypto;

/// <summary>
/// Symmetric block ciphers supported by <see cref="XCrypto"/> (password-based, via PBKDF2 key derivation).
/// </summary>
public enum CipherKind
{
    Aes,
    AesGcm,
    TripleDes,
    Des,
    Rc2
}
