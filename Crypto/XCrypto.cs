using System.Security.Cryptography;
using System.Text;

namespace XUI.Crypto;

/// <summary>
/// A broad encrypt/decrypt/hash toolkit: modern symmetric ciphers (AES-CBC, AES-GCM, 3DES, DES, RC2) with
/// password-based PBKDF2 key derivation, RSA (encrypt/decrypt and sign/verify), a full set of hashes and HMACs,
/// plus classic ciphers and encodings (Caesar, ROT13, Atbash, Vigenère, XOR, Base64/Base32/Hex, Morse…).
/// Everything is pure .NET with no external dependencies, so it is fully unit-testable.
/// </summary>
public static class XCrypto
{
    private static readonly Encoding Utf8 = new UTF8Encoding(false);

    // ───────────────────────── symmetric (password-based) ─────────────────────────

    /// <summary>
    /// Encrypt bytes with a password. Output layout: [4-byte magic][16-byte salt][algo IV/nonce][ciphertext(+tag)].
    /// </summary>
    public static byte[] Encrypt(CipherKind kind, byte[] plain, string password, int iterations = 100_000)
    {
        ArgumentNullException.ThrowIfNull(plain);
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        using var ms = new MemoryStream();
        ms.Write("APX1"u8);
        ms.Write(salt);
        if (kind == CipherKind.AesGcm)
        {
            byte[] key = DeriveKey(password, salt, 32, iterations);
            byte[] nonce = RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize);
            byte[] cipher = new byte[plain.Length];
            byte[] tag = new byte[AesGcm.TagByteSizes.MaxSize];
            using (var gcm = new AesGcm(key, tag.Length))
            {
                gcm.Encrypt(nonce, plain, cipher, tag);
            }

            ms.Write(nonce);
            ms.Write(tag);
            ms.Write(cipher);
            return ms.ToArray();
        }

        using SymmetricAlgorithm algo = Create(kind);
        byte[] k = DeriveKey(password, salt, algo.KeySize / 8, iterations);
        algo.Key = k;
        algo.GenerateIV();
        ms.Write(algo.IV);
        using (var enc = algo.CreateEncryptor())
        {
            using (var cs = new CryptoStream(ms, enc, CryptoStreamMode.Write, leaveOpen: true))
            {
                cs.Write(plain, 0, plain.Length);
            }
        }

        return ms.ToArray();
    }

    /// <summary>
    /// Decrypt bytes produced by <see cref="Encrypt(CipherKind, byte[], string, int)"/>.
    /// </summary>
    public static byte[] Decrypt(CipherKind kind, byte[] blob, string password, int iterations = 100_000)
    {
        ArgumentNullException.ThrowIfNull(blob);
        using var ms = new MemoryStream(blob);
        Span<byte> magic = stackalloc byte[4];
        ms.ReadExactly(magic);
        if (!magic.SequenceEqual("APX1"u8))
        {
            throw new CryptographicException("Not an XCrypto blob (bad magic).");
        }

        byte[] salt = new byte[16];
        ms.ReadExactly(salt);
        if (kind == CipherKind.AesGcm)
        {
            byte[] key = DeriveKey(password, salt, 32, iterations);
            byte[] nonce = new byte[AesGcm.NonceByteSizes.MaxSize];
            ms.ReadExactly(nonce);
            byte[] tag = new byte[AesGcm.TagByteSizes.MaxSize];
            ms.ReadExactly(tag);
            byte[] cipher = new byte[blob.Length - (int)ms.Position];
            ms.ReadExactly(cipher);
            byte[] plain = new byte[cipher.Length];
            using var gcm = new AesGcm(key, tag.Length);
            gcm.Decrypt(nonce, cipher, tag, plain);
            return plain;
        }

        using SymmetricAlgorithm algo = Create(kind);
        algo.Key = DeriveKey(password, salt, algo.KeySize / 8, iterations);
        byte[] iv = new byte[algo.BlockSize / 8];
        ms.ReadExactly(iv);
        algo.IV = iv;
        using var dec = algo.CreateDecryptor();
        using var cs = new CryptoStream(ms, dec, CryptoStreamMode.Read);
        using var outMs = new MemoryStream();
        cs.CopyTo(outMs);
        return outMs.ToArray();
    }

    /// <summary>
    /// Encrypt a string (UTF-8) with a password and return a Base64 blob.
    /// </summary>
    public static string EncryptText(CipherKind kind, string text, string password) =>
        Convert.ToBase64String(Encrypt(kind, Utf8.GetBytes(text), password));

    /// <summary>
    /// Decrypt a Base64 blob produced by <see cref="EncryptText"/> back to a string.
    /// </summary>
    public static string DecryptText(CipherKind kind, string base64, string password) =>
        Utf8.GetString(Decrypt(kind, Convert.FromBase64String(base64), password));

    private static SymmetricAlgorithm Create(CipherKind kind) => kind switch
    {
        CipherKind.Aes => Aes.Create(),
        CipherKind.TripleDes => TripleDES.Create(),
        CipherKind.Des => DES.Create(),
        CipherKind.Rc2 => RC2.Create(),
        _ => throw new NotSupportedException(kind.ToString()),
    };

    private static byte[] DeriveKey(string password, byte[] salt, int bytes, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(Utf8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA256, bytes);

    // ───────────────────────── RSA ─────────────────────────

    /// <summary>
    /// Generate an RSA key pair; returns (publicKeyXml, privateKeyXml).
    /// </summary>
    public static (string publicKey, string privateKey) RsaGenerateKeys(int keySize = 2048)
    {
        using var rsa = RSA.Create(keySize);
        return (rsa.ToXmlString(false), rsa.ToXmlString(true));
    }

    public static byte[] RsaEncrypt(byte[] data, string publicKeyXml)
    {
        using var rsa = RSA.Create();
        rsa.FromXmlString(publicKeyXml);
        return rsa.Encrypt(data, RSAEncryptionPadding.OaepSHA256);
    }

    public static byte[] RsaDecrypt(byte[] data, string privateKeyXml)
    {
        using var rsa = RSA.Create();
        rsa.FromXmlString(privateKeyXml);
        return rsa.Decrypt(data, RSAEncryptionPadding.OaepSHA256);
    }

    public static byte[] RsaSign(byte[] data, string privateKeyXml)
    {
        using var rsa = RSA.Create();
        rsa.FromXmlString(privateKeyXml);
        return rsa.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }

    public static bool RsaVerify(byte[] data, byte[] signature, string publicKeyXml)
    {
        using var rsa = RSA.Create();
        rsa.FromXmlString(publicKeyXml);
        return rsa.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }

    // ───────────────────────── hashes & HMAC ─────────────────────────

    public static byte[] Hash(HashKind kind, byte[] data) => kind switch
    {
        HashKind.Md5 => MD5.HashData(data),
        HashKind.Sha1 => SHA1.HashData(data),
        HashKind.Sha256 => SHA256.HashData(data),
        HashKind.Sha384 => SHA384.HashData(data),
        HashKind.Sha512 => SHA512.HashData(data),
        HashKind.Sha3_256 => SHA3_256.IsSupported
            ? SHA3_256.HashData(data)
            : throw new PlatformNotSupportedException("SHA3-256 not available on this OS."),
        HashKind.Sha3_512 => SHA3_512.IsSupported
            ? SHA3_512.HashData(data)
            : throw new PlatformNotSupportedException("SHA3-512 not available on this OS."),
        HashKind.Crc32 => Crc32(data),
        _ => throw new NotSupportedException(kind.ToString()),
    };

    /// <summary>
    /// Hex-encoded hash of a UTF-8 string.
    /// </summary>
    public static string HashHex(HashKind kind, string text) => Convert.ToHexString(Hash(kind, Utf8.GetBytes(text))).ToLowerInvariant();

    public static byte[] Hmac(HashKind kind, byte[] data, byte[] key) => kind switch
    {
        HashKind.Md5 => HMACMD5.HashData(key, data),
        HashKind.Sha1 => HMACSHA1.HashData(key, data),
        HashKind.Sha256 => HMACSHA256.HashData(key, data),
        HashKind.Sha384 => HMACSHA384.HashData(key, data),
        HashKind.Sha512 => HMACSHA512.HashData(key, data),
        _ => throw new NotSupportedException($"HMAC-{kind}"),
    };

    private static byte[] Crc32(byte[] data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (byte b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
            }
        }

        crc ^= 0xFFFFFFFF;
        return [(byte)(crc >> 24), (byte)(crc >> 16), (byte)(crc >> 8), (byte)crc];
    }

    // ───────────────────────── classic ciphers & encodings ─────────────────────────

    /// <summary>
    /// Apply a classic cipher/encoding. <paramref name="key"/> is used by Caesar (shift), Vigenère and XOR.
    /// </summary>
    public static string ClassicEncode(ClassicCipher cipher, string text, string key = "") => cipher switch
    {
        ClassicCipher.Caesar => Caesar(text, ParseShift(key, 3)),
        ClassicCipher.Rot13 => Caesar(text, 13),
        ClassicCipher.Atbash => Atbash(text),
        ClassicCipher.Vigenere => Vigenere(text, key, encode: true),
        ClassicCipher.Xor => Convert.ToBase64String(Xor(Utf8.GetBytes(text), Utf8.GetBytes(key.Length == 0 ? "key" : key))),
        ClassicCipher.Base64 => Convert.ToBase64String(Utf8.GetBytes(text)),
        ClassicCipher.Base32 => Base32Encode(Utf8.GetBytes(text)),
        ClassicCipher.Hex => Convert.ToHexString(Utf8.GetBytes(text)),
        ClassicCipher.Binary => string.Join(' ', Utf8.GetBytes(text).Select(b => Convert.ToString(b, 2).PadLeft(8, '0'))),
        ClassicCipher.A1Z26 => A1Z26Encode(text),
        ClassicCipher.Morse => MorseEncode(text),
        _ => text,
    };

    /// <summary>
    /// Reverse <see cref="ClassicEncode"/>.
    /// </summary>
    public static string ClassicDecode(ClassicCipher cipher, string text, string key = "") => cipher switch
    {
        ClassicCipher.Caesar => Caesar(text, -ParseShift(key, 3)),
        ClassicCipher.Rot13 => Caesar(text, -13),
        ClassicCipher.Atbash => Atbash(text),
        ClassicCipher.Vigenere => Vigenere(text, key, encode: false),
        ClassicCipher.Xor => Utf8.GetString(Xor(Convert.FromBase64String(text), Utf8.GetBytes(key.Length == 0 ? "key" : key))),
        ClassicCipher.Base64 => Utf8.GetString(Convert.FromBase64String(text)),
        ClassicCipher.Base32 => Utf8.GetString(Base32Decode(text)),
        ClassicCipher.Hex => Utf8.GetString(Convert.FromHexString(text.Replace(" ", ""))),
        ClassicCipher.Binary => Utf8.GetString(text
            .Split([' ', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries)
            .Select(s => Convert.ToByte(s, 2))
            .ToArray()),
        ClassicCipher.A1Z26 => A1Z26Decode(text),
        ClassicCipher.Morse => MorseDecode(text),
        _ => text,
    };

    private static int ParseShift(string key, int fallback) => int.TryParse(key, out var n) ? n : fallback;

    private static string Caesar(string text, int shift)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (c is >= 'a' and <= 'z')
            {
                sb.Append((char)('a' + (((c - 'a' + shift) % 26 + 26) % 26)));
            }
            else if (c is >= 'A' and <= 'Z')
            {
                sb.Append((char)('A' + (((c - 'A' + shift) % 26 + 26) % 26)));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    private static string Atbash(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (c is >= 'a' and <= 'z')
            {
                sb.Append((char)('z' - (c - 'a')));
            }
            else if (c is >= 'A' and <= 'Z')
            {
                sb.Append((char)('Z' - (c - 'A')));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    private static string Vigenere(string text, string key, bool encode)
    {
        if (string.IsNullOrEmpty(key))
        {
            key = "key";
        }

        var sb = new StringBuilder(text.Length);
        int ki = 0;
        foreach (char c in text)
        {
            if (char.IsLetter(c))
            {
                int k = char.ToLowerInvariant(key[ki % key.Length]) - 'a';
                int shift = encode ? k : -k;
                char base_ = char.IsUpper(c) ? 'A' : 'a';
                sb.Append((char)(base_ + (((c - base_ + shift) % 26 + 26) % 26)));
                ki++;
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    private static byte[] Xor(byte[] data, byte[] key)
    {
        byte[] outp = new byte[data.Length];
        for (int i = 0; i < data.Length; i++)
        {
            outp[i] = (byte)(data[i] ^ key[i % key.Length]);
        }

        return outp;
    }

    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    private static string Base32Encode(byte[] data)
    {
        var sb = new StringBuilder();
        int bits = 0;
        int value = 0;
        foreach (byte b in data)
        {
            value = (value << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                sb.Append(Base32Alphabet[(value >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }

        if (bits > 0)
        {
            sb.Append(Base32Alphabet[(value << (5 - bits)) & 31]);
        }

        while (sb.Length % 8 != 0)
        {
            sb.Append('=');
        }

        return sb.ToString();
    }

    private static byte[] Base32Decode(string s)
    {
        s = s.TrimEnd('=').ToUpperInvariant();
        var bytes = new List<byte>();
        int bits = 0;
        int value = 0;
        foreach (char c in s)
        {
            int idx = Base32Alphabet.IndexOf(c);
            if (idx < 0)
            {
                continue;
            }

            value = (value << 5) | idx;
            bits += 5;
            if (bits >= 8)
            {
                bytes.Add((byte)((value >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }

        return bytes.ToArray();
    }

    private static string A1Z26Encode(string text) =>
        string.Join(' ', text.ToLowerInvariant().Where(char.IsLetter).Select(c => (c - 'a' + 1).ToString()));

    private static string A1Z26Decode(string text) =>
        new(text
            .Split([' ', '-', '.'], StringSplitOptions.RemoveEmptyEntries)
            .Where(t => int.TryParse(t, out _))
            .Select(t => (char)('a' + int.Parse(t) - 1))
            .ToArray());

    private static readonly Dictionary<char, string> MorseMap = new()
    {
        ['a'] = ".-",
        ['b'] = "-...",
        ['c'] = "-.-.",
        ['d'] = "-..",
        ['e'] = ".",
        ['f'] = "..-.",
        ['g'] = "--.",
        ['h'] = "....",
        ['i'] = "..",
        ['j'] = ".---",
        ['k'] = "-.-",
        ['l'] = ".-..",
        ['m'] = "--",
        ['n'] = "-.",
        ['o'] = "---",
        ['p'] = ".--.",
        ['q'] = "--.-",
        ['r'] = ".-.",
        ['s'] = "...",
        ['t'] = "-",
        ['u'] = "..-",
        ['v'] = "...-",
        ['w'] = ".--",
        ['x'] = "-..-",
        ['y'] = "-.--",
        ['z'] = "--..",
        ['0'] = "-----",
        ['1'] = ".----",
        ['2'] = "..---",
        ['3'] = "...--",
        ['4'] = "....-",
        ['5'] = ".....",
        ['6'] = "-....",
        ['7'] = "--...",
        ['8'] = "---..",
        ['9'] = "----.",
    };

    private static string MorseEncode(string text)
    {
        var parts = new List<string>();
        foreach (char c in text.ToLowerInvariant())
        {
            if (c == ' ')
            {
                parts.Add("/");
            }
            else if (MorseMap.TryGetValue(c, out var code))
            {
                parts.Add(code);
            }
        }

        return string.Join(' ', parts);
    }

    private static string MorseDecode(string morse)
    {
        var rev = MorseMap.ToDictionary(kv => kv.Value, kv => kv.Key);
        var sb = new StringBuilder();
        foreach (var tok in morse.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (tok == "/")
            {
                sb.Append(' ');
            }
            else if (rev.TryGetValue(tok, out var c))
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }
}
