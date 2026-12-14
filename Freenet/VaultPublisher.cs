using System.Text;
using System.Text.Json;

namespace XUI.Freenet;

/// <summary>
/// Publishes byte payloads into a <see cref="ChunkStore"/> and fetches them back by
/// URI (`fredvault://&lt;manifestChunkId&gt;/&lt;name&gt;`), verifying every chunk.
/// </summary>
public static class VaultPublisher
{
    public const int ChunkSize = 256 * 1024;

    public static (string Uri, VaultManifest Manifest) Publish(ChunkStore store, byte[] data, string name)
    {
        var chunkIds = new List<string>();
        if (data.Length == 0)
        {
            chunkIds.Add(store.PutChunk([]));
        }
        else
        {
            for (int offset = 0; offset < data.Length; offset += ChunkSize)
            {
                int length = Math.Min(ChunkSize, data.Length - offset);
                chunkIds.Add(store.PutChunk(data.AsSpan(offset, length).ToArray()));
            }
        }

        string rootHash = ChunkStore.HashOf(
            Encoding.UTF8.GetBytes(string.Join("\n", chunkIds)));
        var manifest = new VaultManifest(name, data.Length, chunkIds, rootHash);
        string manifestJson = JsonSerializer.Serialize(manifest);
        string manifestId = store.PutChunk(Encoding.UTF8.GetBytes(manifestJson));
        string uri = $"fredvault://{manifestId}/{Uri.EscapeDataString(name)}";
        return (uri, manifest);
    }

    public static (string Name, byte[] Data) Fetch(ChunkStore store, string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed) || parsed.Scheme != "fredvault")
        {
            throw new ArgumentException($"Not a fredvault:// URI: {uri}", nameof(uri));
        }

        string manifestId = parsed.Host;
        byte[] manifestBytes = store.GetChunk(manifestId);
        var manifest = JsonSerializer.Deserialize<VaultManifest>(Encoding.UTF8.GetString(manifestBytes))
            ?? throw new InvalidDataException("Vault manifest is corrupt.");

        using var ms = new MemoryStream();
        foreach (string chunkId in manifest.ChunkIds)
        {
            byte[] chunk = store.GetChunk(chunkId);
            ms.Write(chunk, 0, chunk.Length);
        }

        byte[] data = ms.ToArray();
        if (data.Length != manifest.TotalSize)
        {
            throw new InvalidDataException("Vault payload size mismatch after reassembly.");
        }

        string name = parsed.AbsolutePath.Length > 1
            ? Uri.UnescapeDataString(parsed.AbsolutePath[1..])
            : manifest.Name;
        return (name, data);
    }

    /// <summary>
    /// Serializes a manifest to its stored JSON form.
    /// </summary>
    public static string SerializeManifest(VaultManifest manifest) => JsonSerializer.Serialize(manifest);

    public static VaultManifest DeserializeManifest(string json) =>
        JsonSerializer.Deserialize<VaultManifest>(json)
        ?? throw new InvalidDataException("Vault manifest is corrupt.");
}
