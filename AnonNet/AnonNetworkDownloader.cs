using System.Security.Cryptography;

namespace XUI.AnonNet;

/// <summary>
/// Downloads a setup artifact with progress reporting and SHA-256 computation.
/// Reuses an existing file when it already matches the expected hash (or when
/// no hash is known and the file is non-empty).
/// </summary>
public static class AnonNetworkDownloader
{
    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("OmniNet64/1.0 (+XUI.AnonNet)");
        return client;
    }

    public static async Task<DownloadResult> DownloadAsync(
        ResolvedArtifact artifact,
        string destPath,
        IProgress<(long Done, long? Total)>? progress = null,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(destPath))!);

        if (File.Exists(destPath))
        {
            var info = new FileInfo(destPath);
            if (info.Length > 0)
            {
                string existingSha = await ComputeSha256Async(destPath, ct).ConfigureAwait(false);
                if (artifact.ExpectedSha256 == null
                    || string.Equals(existingSha, artifact.ExpectedSha256, StringComparison.OrdinalIgnoreCase))
                {
                    progress?.Report((info.Length, info.Length));
                    return new DownloadResult(destPath, info.Length, existingSha);
                }
            }
        }

        using var response = await Http.GetAsync(artifact.Url, HttpCompletionOption.ResponseHeadersRead, ct)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        long? total = response.Content.Headers.ContentLength;

        string tempPath = destPath + ".download";
        try
        {
            await using (var file = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await using (var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
                {
                    var buffer = new byte[81920];
                    long done = 0;
                    int read;
                    while ((read = await stream.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
                    {
                        await file.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                        done += read;
                        progress?.Report((done, total));
                    }
                }
            }

            File.Move(tempPath, destPath, overwrite: true);
        }
        catch
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch (IOException)
            {
            }

            throw;
        }

        long bytes = new FileInfo(destPath).Length;
        string sha256 = await ComputeSha256Async(destPath, ct).ConfigureAwait(false);
        return new DownloadResult(destPath, bytes, sha256);
    }

    public static async Task<string> ComputeSha256Async(string path, CancellationToken ct = default)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        byte[] hash = await SHA256.HashDataAsync(stream, ct).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
