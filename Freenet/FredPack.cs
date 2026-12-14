using System.IO.Compression;
using System.Text;

namespace XUI.Freenet;

/// <summary>
/// Portable vault bundles (.fredpack ZIPs): manifest.json plus the encrypted
/// chunk files, for sneakernet/LAN sharing between stores. Imports verify
/// every chunk's hash before accepting it.
/// </summary>
public static class FredPack
{
    public static void Export(ChunkStore store, VaultManifest manifest, string packPath)
    {
        using var archive = ZipFile.Open(packPath, ZipArchiveMode.Create);
        var manifestEntry = archive.CreateEntry("manifest.json");
        using (var writer = new StreamWriter(manifestEntry.Open(), Encoding.UTF8))
        {
            writer.Write(VaultPublisher.SerializeManifest(manifest));
        }

        foreach (string chunkId in manifest.ChunkIds.Distinct())
        {
            var entry = archive.CreateEntry($"chunks/{chunkId}.bin");
            using var stream = entry.Open();
            byte[] raw = store.GetRawChunk(chunkId);
            stream.Write(raw, 0, raw.Length);
        }

        // Also carry the manifest chunk itself so fredvault:// URIs resolve in the target store.
        string manifestJson = VaultPublisher.SerializeManifest(manifest);
        string manifestChunkId = ChunkStore.HashOf(Encoding.UTF8.GetBytes(manifestJson));
        if (!manifest.ChunkIds.Contains(manifestChunkId))
        {
            var entry = archive.CreateEntry($"chunks/{manifestChunkId}.bin");
            using var stream = entry.Open();
            byte[] raw = store.GetRawChunk(manifestChunkId);
            stream.Write(raw, 0, raw.Length);
        }
    }

    public static VaultManifest Import(string packPath, ChunkStore store)
    {
        using var archive = ZipFile.OpenRead(packPath);
        var manifestEntry = archive.GetEntry("manifest.json")
            ?? throw new InvalidDataException("Pack has no manifest.json.");
        VaultManifest manifest;
        using (var reader = new StreamReader(manifestEntry.Open(), Encoding.UTF8))
        {
            manifest = VaultPublisher.DeserializeManifest(reader.ReadToEnd());
        }

        foreach (string chunkId in manifest.ChunkIds.Distinct())
        {
            var entry = archive.GetEntry($"chunks/{chunkId}.bin")
                ?? throw new InvalidDataException($"Pack is missing chunk {chunkId}.");
            using var ms = new MemoryStream();
            entry.Open().CopyTo(ms);
            store.PutRawChunk(chunkId, ms.ToArray()); // verifies hash on decrypt
        }

        // Import any remaining chunk entries (e.g. the manifest chunk itself).
        foreach (var entry in archive.Entries)
        {
            if (!entry.FullName.StartsWith("chunks/", StringComparison.Ordinal))
            {
                continue;
            }

            string fileName = Path.GetFileName(entry.FullName);
            if (!fileName.EndsWith(".bin", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string chunkId = fileName[..^4];
            if (manifest.ChunkIds.Contains(chunkId))
            {
                continue;
            }

            using var ms = new MemoryStream();
            entry.Open().CopyTo(ms);
            store.PutRawChunk(chunkId, ms.ToArray());
        }

        return manifest;
    }
}
