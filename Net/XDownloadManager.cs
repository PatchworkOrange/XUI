using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;

namespace XUI.Net;

public sealed class XDownloadManager : IDisposable
{
    private readonly HttpClient _http;

    private readonly List<XDownload> _items = new List<XDownload>();

    private readonly Lock _sync = new Lock();

    private readonly SemaphoreSlim _slots;

    public ISynchronizeInvoke? SynchronizingObject
 { get; set; }

    public int SegmentsPerDownload { get; set; } = 4;

    public IReadOnlyList<XDownload> Items
    {
        get
        {
            using (_sync.EnterScope())
            {
                return _items.ToArray();
            }
        }
    }

    public event EventHandler? DownloadsChanged;

    public XDownloadManager(int maxParallelDownloads = 3)
    {
        _slots = new SemaphoreSlim(Math.Max(1, maxParallelDownloads));
        _http = new HttpClient();
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("XUI/1.0");
    }

    public XDownload Enqueue(string url, string? destDir = null, string? fileName = null)
    {
        Uri url2 = new Uri(url, UriKind.Absolute);
        string path = destDir ?? Directory.GetCurrentDirectory();
        string path2 = fileName ?? SuggestFileName(url2, null);
        XDownload xDownload = new XDownload(url2, Path.Combine(path, path2));
        using (_sync.EnterScope())
        {
            _items.Add(xDownload);
        }

        RaiseChanged();
        return xDownload;
    }

    public async Task StartAsync(XDownload item, IProgress<XDownload>? progress = null)
    {
        item.Cts = new CancellationTokenSource();
        CancellationToken ct = item.Cts.Token;
        await _slots.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
        try
        {
            Set(item, DownloadState.Probing);
            (long total, bool ranges) tuple = await ProbeAsync(item, ct).ConfigureAwait(continueOnCapturedContext: false);
            long total = tuple.total;
            bool ranges = tuple.ranges;
            item.TotalBytes = total;
            item.SupportsResume = ranges;
            Set(item, DownloadState.Running);
            if (!ranges || total <= 0 || SegmentsPerDownload <= 1)
            {
                await DownloadSingleAsync(item, ranges, progress, ct).ConfigureAwait(continueOnCapturedContext: false);
            }
            else
            {
                await DownloadSegmentedAsync(item, total, progress, ct).ConfigureAwait(continueOnCapturedContext: false);
            }

            Set(item, DownloadState.Completed);
        }
        catch (OperationCanceledException)
        {
            Set(item, (item.State == DownloadState.Paused) ? DownloadState.Paused : DownloadState.Canceled);
        }
        catch (Exception ex2)
        {
            Exception ex3 = ex2;
            item.Error = ex3.Message;
            Set(item, DownloadState.Failed);
        }
        finally
        {
            _slots.Release();
        }
    }

    public void Pause(XDownload item)
    {
        item.State = DownloadState.Paused;
        try
        {
            item.Cts?.Cancel();
        }
        catch
        {
        }

        item.RaiseChanged();
    }

    public void Cancel(XDownload item, bool deletePartial = true)
    {
        item.State = DownloadState.Canceled;
        try
        {
            item.Cts?.Cancel();
        }
        catch
        {
        }

        if (deletePartial)
        {
            foreach (string item2 in PartFiles(item, SegmentsPerDownload))
            {
                TryDelete(item2);
            }
        }

        item.RaiseChanged();
    }

    private async Task<(long total, bool ranges)> ProbeAsync(XDownload item, CancellationToken ct)
    {
        using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, item.Url);
        req.Headers.Range = new RangeHeaderValue(0L, 0L);
        using HttpResponseMessage resp = await _http
            .SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct)
            .ConfigureAwait(continueOnCapturedContext: false);
        bool ranges = resp.StatusCode == HttpStatusCode.PartialContent || resp.Headers.AcceptRanges.Contains("bytes");
        long total = resp.Content.Headers.ContentRange?.Length ?? resp.Content.Headers.ContentLength.GetValueOrDefault();
        if (resp.Content.Headers.ContentLength == 1 && resp.Content.Headers.ContentRange == null)
        {
            total = 0L;
        }

        string cd = resp.Content.Headers.ContentDisposition?.FileNameStar ?? resp.Content.Headers.ContentDisposition?.FileName;
        if (cd != null && cd.Length > 0)
        {
            string dir = Path.GetDirectoryName(item.FilePath) ?? ".";
            item.FilePath = Path.Combine(dir, SanitizeName(cd.Trim('"')));
        }

        return (total: total, ranges: ranges);
    }

    private async Task DownloadSingleAsync(XDownload item, bool ranges, IProgress<XDownload>? progress, CancellationToken ct)
    {
        string part = item.FilePath + ".apxpart";
        long have = ((ranges && File.Exists(part)) ? new FileInfo(part).Length : 0);
        if (!ranges)
        {
            TryDelete(part);
        }

        using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, item.Url);
        if (ranges && have > 0)
        {
            req.Headers.Range = new RangeHeaderValue(have, null);
        }

        using HttpResponseMessage resp = await _http
            .SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct)
            .ConfigureAwait(continueOnCapturedContext: false);
        resp.EnsureSuccessStatusCode();
        long cl = default;
        int num;
        if (item.TotalBytes <= 0)
        {
            long? contentLength = resp.Content.Headers.ContentLength;
            if (contentLength.HasValue)
            {
                cl = contentLength.GetValueOrDefault();
                num = 1;
            }
            else
            {
                num = 0;
            }
        }
        else
        {
            num = 0;
        }

        if (num != 0)
        {
            item.TotalBytes = have + cl;
        }

        await using Stream httpStream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
        await using (FileStream fs = new FileStream(part, (have > 0) ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read))
        {
            item.DownloadedBytes = have;
            await PumpAsync(httpStream, fs, item, () => item.DownloadedBytes, (long v) =>
            {
                item.DownloadedBytes = v;
            }, progress, ct).ConfigureAwait(continueOnCapturedContext: false);
        }

        FinalizeFile(item, (new string[] { part }));
    }

    private async Task DownloadSegmentedAsync(XDownload item, long total, IProgress<XDownload>? progress, CancellationToken ct)
    {
        List<(long Start, long End)> ranges = SplitRanges(total, SegmentsPerDownload);
        long[] done = new long[ranges.Count];
        string[] parts = new string[ranges.Count];
        Stopwatch sw = Stopwatch.StartNew();
        long lastBytes = 0L;
        Lock speedLock = new Lock();
        List<Task> tasks = new List<Task>();
        for (int i = 0; i < ranges.Count; i++)
        {
            int idx = i;
            parts[idx] = $"{item.FilePath}.apxpart{idx}";
            tasks.Add(DownloadRangeAsync(item, ranges[idx], parts[idx], ct, (long bytes) =>
            {
                done[idx] = bytes;
                long num = 0L;
                long[] array = done;
                foreach (long num2 in array)
                {
                    num += num2;
                }

                item.DownloadedBytes = num;
                using (speedLock.EnterScope())
                {
                    double totalSeconds = sw.Elapsed.TotalSeconds;
                    if (totalSeconds > 0.4)
                    {
                        item.SpeedBytesPerSec = (double)(num - lastBytes) / totalSeconds;
                        lastBytes = num;
                        sw.Restart();
                    }
                }

                item.RaiseChanged();
                progress?.Report(item);
            }));
        }

        await Task.WhenAll(tasks).ConfigureAwait(continueOnCapturedContext: false);
        FinalizeFile(item, parts);
    }

    private async Task DownloadRangeAsync(XDownload item, (long Start, long End) r, string part, CancellationToken ct, Action<long> report)
    {
        long segTotal = r.End - r.Start + 1;
        long have = (File.Exists(part) ? Math.Min(new FileInfo(part).Length, segTotal) : 0);
        if (have >= segTotal)
        {
            report(have);
            return;
        }

        using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, item.Url);
        req.Headers.Range = new RangeHeaderValue(r.Start + have, r.End);
        using HttpResponseMessage resp = await _http
            .SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct)
            .ConfigureAwait(continueOnCapturedContext: false);
        resp.EnsureSuccessStatusCode();
        await using Stream httpStream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
        await using FileStream fs = new FileStream(part, (have > 0) ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read);
        byte[] buf = new byte[65536];
        long got = have;
        while (true)
        {
            int num;
            int n = (num = await httpStream.ReadAsync(buf, ct).ConfigureAwait(continueOnCapturedContext: false));
            if (num <= 0)
            {
                break;
            }

            await fs.WriteAsync(buf.AsMemory(0, n), ct).ConfigureAwait(continueOnCapturedContext: false);
            got += n;
            report(got);
        }
    }

    private static async Task PumpAsync(
        Stream src,
        Stream dst,
        XDownload item,
        Func<long> get,
        Action<long> set,
        IProgress<XDownload>? progress,
        CancellationToken ct)
    {
        byte[] buf = new byte[65536];
        Stopwatch sw = Stopwatch.StartNew();
        long last = get();
        while (true)
        {
            int num;
            int n = (num = await src.ReadAsync(buf, ct).ConfigureAwait(continueOnCapturedContext: false));
            if (num <= 0)
            {
                break;
            }

            await dst.WriteAsync(buf.AsMemory(0, n), ct).ConfigureAwait(continueOnCapturedContext: false);
            set(get() + n);
            double secs = sw.Elapsed.TotalSeconds;
            if (secs > 0.4)
            {
                item.SpeedBytesPerSec = (double)(get() - last) / secs;
                last = get();
                sw.Restart();
            }

            item.RaiseChanged();
            progress?.Report(item);
        }
    }

    private void FinalizeFile(XDownload item, IReadOnlyList<string> parts)
    {
        TryDelete(item.FilePath);
        if (parts.Count == 1)
        {
            File.Move(parts[0], item.FilePath, overwrite: true);
            return;
        }

        using FileStream destination = new FileStream(item.FilePath, FileMode.Create, FileAccess.Write, FileShare.None);
        foreach (string part in parts)
        {
            using FileStream fileStream = File.OpenRead(part);
            fileStream.CopyTo(destination);
        }

        foreach (string part2 in parts)
        {
            TryDelete(part2);
        }
    }

    public static List<(long Start, long End)> SplitRanges(long total, int segments)
    {
        segments = Math.Max(1, segments);
        if (total <= 0)
        {
            int num = 1;
            List<(long, long)> list = new List<(long, long)>(num);
            CollectionsMarshal.SetCount(list, num);
            CollectionsMarshal.AsSpan(list)[0] = (0L, -1L);
            return list;
        }

        long num2 = total / segments;
        List<(long, long)> list2 = new List<(long, long)>(segments);
        long num3 = 0L;
        for (int i = 0; i < segments; i++)
        {
            long num4 = ((i == segments - 1) ? (total - 1) : (num3 + num2 - 1));
            list2.Add((num3, num4));
            num3 = num4 + 1;
        }

        return list2;
    }

    public static string SuggestFileName(Uri url, string? contentDisposition)
    {
        if (contentDisposition != null && contentDisposition.Length > 0)
        {
            int num = contentDisposition.IndexOf("filename=", StringComparison.OrdinalIgnoreCase);
            if (num >= 0)
            {
                return SanitizeName(contentDisposition.Substring(num + 9).Trim(new char[2] { '"', ' ' }));
            }
        }

        string text = Path.GetFileName(url.LocalPath);
        if (string.IsNullOrWhiteSpace(text))
        {
            text = (string.IsNullOrWhiteSpace(url.Host) ? "download.bin" : (url.Host + ".bin"));
        }

        return SanitizeName(Uri.UnescapeDataString(text));
    }

    private static string SanitizeName(string name)
    {
        char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
        foreach (char oldChar in invalidFileNameChars)
        {
            name = name.Replace(oldChar, '_');
        }

        name = name.Trim();
        return (name.Length == 0) ? "download.bin" : name;
    }

    private IEnumerable<string> PartFiles(XDownload item, int segments)
    {
        yield return item.FilePath + ".apxpart";
        for (int i = 0; i < segments; i++)
        {
            yield return $"{item.FilePath}.apxpart{i}";
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
        }
    }

    private void Set(XDownload item, DownloadState state)
    {
        item.State = state;
        item.RaiseChanged();
        RaiseChanged();
    }

    private void RaiseChanged()
    {
        ISynchronizeInvoke synchronizingObject = SynchronizingObject;
        if (synchronizingObject != null && synchronizingObject.InvokeRequired)
        {
            synchronizingObject.BeginInvoke((Action)(() =>
            {
                DownloadsChanged?.Invoke(this, EventArgs.Empty);
            }), null);
        }
        else
        {
            DownloadsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose()
    {
        using (_sync.EnterScope())
        {
            foreach (XDownload item in _items)
            {
                try
                {
                    item.Cts?.Cancel();
                }
                catch
                {
                }
            }
        }

        _http.Dispose();
        _slots.Dispose();
    }
}
