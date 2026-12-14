using System.Security.Cryptography;

namespace XUI.Crypto;

/// <summary>
/// Classic / educational ciphers and text encodings supported by <see cref="XCrypto"/>.
/// </summary>
public enum ClassicCipher
{
    Caesar,
    Rot13,
    Atbash,
    Vigenere,
    Xor,
    Base64,
    Base32,
    Hex,
    Binary,
    A1Z26,
    Morse
}
