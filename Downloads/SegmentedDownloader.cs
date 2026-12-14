using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace XUI.Downloads;

/// <summary>
/// Multi-segment HTTP downloader with byte-range resume:
/// parallel range requests into a preallocated .part file, per-segment progress
/// persisted to a JSON sidecar (pause/resume across sessions), device-wide speed
/// pacing, and a single-stream fallback for servers without range support.
/// </summary>
public static partial class SegmentedDownloader
{
    private static readonly long MinSegmentSize = 256 * 1024;

    /// <summary>
    /// Probes total length and range support with a 1-byte range request.
    /// </summary>
    public static async Task<(long? Length, bool SupportsRanges)> ProbeAsync(
        string url, DownloadOptions? options = null, CancellationToken ct = default)
    {
        options ??= new DownloadOptions();
        using var client = CreateClient(options);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Range = new RangeHeaderValue(0, 0);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct)
            .ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.PartialContent)
        {
            return (response.Content.Headers.ContentRange?.Length, true);
        }

        if (response.StatusCode == HttpStatusCode.OK)
        {
            return (response.Content.Headers.ContentLength, false);
        }

        response.EnsureSuccessStatusCode();
        return (response.Content.Headers.ContentLength, false);
    }

    public static async Task<DownloadResult> DownloadAsync(
        string url,
        string destinationPath,
        DownloadOptions? options = null,
        IProgress<DownloadProgress>? progress = null,
        CancellationToken ct = default)
    {
        options ??= new DownloadOptions();
        string fullDest = Path.GetFullPath(destinationPath);
        string? dir = Path.GetDirectoryName(fullDest);
        if (dir != null)
        {
            Directory.CreateDirectory(dir);
        }

        string partPath = fullDest + ".part";
        string metaPath = partPath + ".json";

        var (totalLength, supportsRanges) = await ProbeAsync(url, options, ct).ConfigureAwait(false);

        // Unknown length (or no ranges): single-stream download; resume only via
        // a fresh Range request when the server turns out to support it mid-flight
        // is not attempted — partial files are restarted for unknown-length bodies.
        if (totalLength == null || !supportsRanges || totalLength <= 0)
        {
            return await DownloadSingleStreamAsync(url, fullDest, partPath, totalLength ?? -1, options, progress, ct)
                .ConfigureAwait(false);
        }

        long total = totalLength.Value;
        var state = LoadState(metaPath, url, total);
        if (state == null)
        {
            int segments = (int)Math.Clamp(total / MinSegmentSize, 1, Math.Max(1, options.Segments));
            state = BuildSegments(url, total, segments);
            if (File.Exists(partPath))
            {
                File.Delete(partPath);
            }
        }

        // Preallocate the part file to full length when starting fresh or resuming.
        using (var fs = new FileStream(partPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite))
        {
            if (fs.Length < total)
            {
                fs.SetLength(total);
            }
        }

        SaveState(metaPath, state);

        var sync = new object();
        long downloadedTotal = state.Segments.Sum(s => s.Downloaded);
        var pacing = new PacingState();
        long lastReportBytes = downloadedTotal;
        long lastReportTicks = Stopwatch.GetTimestamp();
        double smoothedSpeed = 0;

        void ReportProgress(bool force = false)
        {
            long nowTicks = Stopwatch.GetTimestamp();
            if (!force && nowTicks - lastReportTicks < Stopwatch.Frequency / 4)
            {
                return;
            }

            double seconds = (nowTicks - lastReportTicks) / (double)Stopwatch.Frequency;
            long current;
            lock (sync)
            {
                current = downloadedTotal;
            }

            if (seconds > 0.05)
            {
                double instant = (current - lastReportBytes) / seconds;
                smoothedSpeed = smoothedSpeed == 0 ? instant : smoothedSpeed * 0.6 + instant * 0.4;
                lastReportBytes = current;
                lastReportTicks = nowTicks;
            }

            double eta = smoothedSpeed > 0 && total > current
                ? (total - current) / smoothedSpeed
                : -1;
            progress?.Report(new DownloadProgress(current, total, smoothedSpeed, eta));
        }

        var segmentSnapshot = state.Segments.ToArray();
        try
        {
            await Parallel.ForEachAsync(segmentSnapshot, new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(1, options.Segments),
                CancellationToken = ct,
            }, async (segment, token) =>
            {
                long segmentIndex = Array.IndexOf(segmentSnapshot, segment);
                long already = segment.Downloaded;
                if (already >= segment.End - segment.Start + 1)
                {
                    return;
                }

                using var client = CreateClient(options);
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Range = new RangeHeaderValue(
                    segment.Start + already, segment.End);
                using var response = await client.SendAsync(
                    request, HttpCompletionOption.ResponseContentRead, token).ConfigureAwait(false);
                if (response.StatusCode != HttpStatusCode.PartialContent)
                {
                    throw new HttpRequestException(
                        $"Server did not return Partial Content for a range request (got {(int)response.StatusCode}).");
                }

                response.EnsureSuccessStatusCode();

                using var partStream = new FileStream(partPath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
                using var content = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
                var buffer = new byte[options.BufferSize];
                long segmentDone = already;
                int read;
                while ((read = await content.ReadAsync(buffer.AsMemory(), token).ConfigureAwait(false)) > 0)
                {
                    partStream.Seek(segment.Start + segmentDone, SeekOrigin.Begin);
                    partStream.Write(buffer, 0, read);
                    segmentDone += read;
                    lock (sync)
                    {
                        downloadedTotal += read;
                        state.Segments[(int)segmentIndex] = segment with
                        {
                            Downloaded = segmentDone
                        };
                    }

                    await PaceAsync(options, pacing, sync, downloadedTotal, token).ConfigureAwait(false);
                    ReportProgress();
                }

                partStream.Flush(flushToDisk: true);
                lock (sync)
                {
                    SaveState(metaPath, state);
                }
            }).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            lock (sync)
            {
                SaveState(metaPath, state);
            }

            ReportProgress(force: true);
            return new DownloadResult(false, downloadedTotal, "Canceled");
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidOperationException)
        {
            lock (sync)
            {
                SaveState(metaPath, state);
            }

            return new DownloadResult(false, downloadedTotal, ex.Message);
        }

        ReportProgress(force: true);
        File.Move(partPath, fullDest, overwrite: true);
        try
        {
            File.Delete(metaPath);
        }
        catch (IOException)
        {
        }

        return new DownloadResult(true, total, null);
    }

    private static async Task PaceAsync(
        DownloadOptions options, PacingState pacing, object sync, long downloadedTotal, CancellationToken ct)
    {
        long max = options.MaxBytesPerSecond;
        if (max <= 0)
        {
            return;
        }

        long current;
        lock (sync)
        {
            current = downloadedTotal;
        }

        double expectedSeconds = Math.Max(0, current - pacing.BytesAtStart) / (double)max;
        double elapsed = pacing.Watch.Elapsed.TotalSeconds;
        double delay = expectedSeconds - elapsed;
        if (delay > 0.005)
        {
            await Task.Delay(TimeSpan.FromSeconds(delay), ct).ConfigureAwait(false);
        }
    }

    private static async Task<DownloadResult> DownloadSingleStreamAsync(
        string url, string fullDest, string partPath, long knownTotal,
        DownloadOptions options, IProgress<DownloadProgress>? progress, CancellationToken ct)
    {
        using var client = CreateClient(options);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = await client.SendAsync(
            request, HttpCompletionOption.ResponseContentRead, ct).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        long total = response.Content.Headers.ContentLength ?? knownTotal;

        long written = 0;
        var watch = Stopwatch.StartNew();
        long lastBytes = 0;
        long lastTicks = Stopwatch.GetTimestamp();
        double speed = 0;
        try
        {
            await using (var file = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await using (var content = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
                {
                    var buffer = new byte[options.BufferSize];
                    int read;
                    while ((read = await content.ReadAsync(buffer.AsMemory(), ct).ConfigureAwait(false)) > 0)
                    {
                        await file.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                        written += read;
                        long nowTicks = Stopwatch.GetTimestamp();
                        if (nowTicks - lastTicks > Stopwatch.Frequency / 4)
                        {
                            double secs = (nowTicks - lastTicks) / (double)Stopwatch.Frequency;
                            double instant = secs > 0 ? (written - lastBytes) / secs : 0;
                            speed = speed == 0 ? instant : speed * 0.6 + instant * 0.4;
                            lastBytes = written;
                            lastTicks = nowTicks;
                            double eta = speed > 0 && total > written ? (total - written) / speed : -1;
                            progress?.Report(new DownloadProgress(written, total, speed, eta));
                        }
                    }

                    await file.FlushAsync(ct).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException)
        {
            return new DownloadResult(false, written, "Canceled");
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            return new DownloadResult(false, written, ex.Message);
        }

        File.Move(partPath, fullDest, overwrite: true);
        return new DownloadResult(true, written, null);
    }

    private static HttpClient CreateClient(DownloadOptions options)
    {
        var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
        return client;
    }

    private static SegmentedDownloadState BuildSegments(string url, long total, int segments)
    {
        var state = new SegmentedDownloadState
        {
            Url = url,
            TotalLength = total
        };
        long baseSize = total / segments;
        long start = 0;
        for (int i = 0; i < segments; i++)
        {
            long end = i == segments - 1 ? total - 1 : start + baseSize - 1;
            state.Segments.Add(new SegmentState(start, end, 0));
            start = end + 1;
        }

        return state;
    }

    private static SegmentedDownloadState? LoadState(string metaPath, string url, long total)
    {
        try
        {
            if (!File.Exists(metaPath))
            {
                return null;
            }

            var state = JsonSerializer.Deserialize<SegmentedDownloadState>(File.ReadAllText(metaPath));
            if (state == null || state.Url != url || state.TotalLength != total)
            {
                return null;
            }

            return state;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static void SaveState(string metaPath, SegmentedDownloadState state)
    {
        try
        {
            File.WriteAllText(metaPath, JsonSerializer.Serialize(state));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best-effort: resume falls back to a fresh download.
        }
    }
}
