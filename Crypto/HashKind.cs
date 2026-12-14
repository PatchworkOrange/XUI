using System.Security.Cryptography;

namespace XUI.Crypto;

/// <summary>
/// Hash algorithms supported by <see cref="XCrypto"/>.
/// </summary>
public enum HashKind
{
    Md5,
    Sha1,
    Sha256,
    Sha384,
    Sha512,
    Sha3_256,
    Sha3_512,
    Crc32
}
