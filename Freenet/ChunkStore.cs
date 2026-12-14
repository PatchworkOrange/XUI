using System.Security.Cryptography;

namespace XUI.Freenet;

/// <summary>
/// Content-addressed encrypted chunk store (the datastore core of a Freenet-style
/// vault): chunk ID = SHA-256(plaintext); the AES-256-GCM key is derived from that
/// hash (CHK-style), so possession of the ID is sufficient to decrypt — integrity
/// is verified on every read. Stored layout: nonce(12) ‖ tag(16) ‖ ciphertext,
/// sharded by the first two hex characters of the ID.
/// </summary>
public sealed class ChunkStore
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public ChunkStore(string rootDirectory)
    {
        RootDirectory = Path.GetFullPath(rootDirectory);
        Directory.CreateDirectory(RootDirectory);
    }

    public string RootDirectory
 { get; }

    public static string HashOf(byte[] data) =>
        Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

    /// <summary>
    /// Encrypts and stores a chunk; returns its hex content ID.
    /// </summary>
    public string PutChunk(byte[] plaintext)
    {
        string id = HashOf(plaintext);
        string path = PathFor(id);
        if (File.Exists(path))
        {
            return id;
        }

        byte[] key = DeriveKey(Convert.FromHexString(id));
        byte[] nonce = RandomNumberGenerator.GetBytes(NonceSize);
        byte[] cipher = new byte[plaintext.Length];
        byte[] tag = new byte[TagSize];
        using (var aes = new AesGcm(key, TagSize))
        {
            aes.Encrypt(nonce, plaintext, cipher, tag);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(nonce);
        stream.Write(tag);
        stream.Write(cipher);
        return id;
    }

    /// <summary>
    /// Reads, decrypts and hash-verifies a chunk. Throws on any mismatch.
    /// </summary>
    public byte[] GetChunk(string id)
    {
        byte[] stored = GetRawChunk(id);
        byte[] key = DeriveKey(Convert.FromHexString(id));
        if (stored.Length < NonceSize + TagSize)
        {
            throw new InvalidDataException($"Chunk {id} is truncated.");
        }

        byte[] nonce = stored.AsSpan(0, NonceSize).ToArray();
        byte[] tag = stored.AsSpan(NonceSize, TagSize).ToArray();
        byte[] cipher = stored.AsSpan(NonceSize + TagSize).ToArray();
        byte[] plain = new byte[cipher.Length];
        using (var aes = new AesGcm(key, TagSize))
        {
            aes.Decrypt(nonce, cipher, tag, plain);
        }

        if (!string.Equals(HashOf(plain), id, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"Chunk {id} failed integrity verification (hash mismatch).");
        }

        return plain;
    }

    public byte[] GetRawChunk(string id)
    {
        string path = PathFor(id);
        if (!File.Exists(path))
        {
            throw new InvalidDataException($"Chunk {id} not found in store.");
        }

        return File.ReadAllBytes(path);
    }

    /// <summary>
    /// Stores an externally received encrypted chunk after verifying it decrypts to the claimed ID.
    /// </summary>
    public void PutRawChunk(string id, byte[] stored)
    {
        // Verify by decrypting (throws on tag/hash mismatch) before persisting.
        string path = PathFor(id);
        if (File.Exists(path))
        {
            return;
        }

        _ = DecryptStored(id, stored);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, stored);
    }

    public bool Exists(string id) => File.Exists(PathFor(id));

    private static byte[] DecryptStored(string id, byte[] stored)
    {
        byte[] key = DeriveKey(Convert.FromHexString(id));
        if (stored.Length < NonceSize + TagSize)
        {
            throw new InvalidDataException($"Chunk {id} is truncated.");
        }

        byte[] nonce = stored.AsSpan(0, NonceSize).ToArray();
        byte[] tag = stored.AsSpan(NonceSize, TagSize).ToArray();
        byte[] cipher = stored.AsSpan(NonceSize + TagSize).ToArray();
        byte[] plain = new byte[cipher.Length];
        using (var aes = new AesGcm(key, TagSize))
        {
            aes.Decrypt(nonce, cipher, tag, plain);
        }

        if (!string.Equals(HashOf(plain), id, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"Chunk {id} failed integrity verification.");
        }

        return plain;
    }

    private static byte[] DeriveKey(byte[] hashBytes)
    {
        byte[] prefix = System.Text.Encoding.ASCII.GetBytes("FREDVAULTCHK");
        byte[] material = new byte[prefix.Length + hashBytes.Length];
        prefix.CopyTo(material, 0);
        hashBytes.CopyTo(material, prefix.Length);
        return SHA256.HashData(material);
    }

    private string PathFor(string id)
    {
        if (id.Length < 2)
        {
            throw new ArgumentException("Chunk ID too short.", nameof(id));
        }

        return Path.Combine(RootDirectory, id[..2], id + ".bin");
    }
}
