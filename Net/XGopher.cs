using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public static class XGopher
{
    public static async Task<byte[]> FetchAsync(
        string host,
        int port,
        string selector,
        string? searchTerms = null,
        int timeoutMs = 15000,
        CancellationToken ct = default(CancellationToken))
    {
        using TcpClient client = new TcpClient();
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        await client.ConnectAsync(host, port, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        NetworkStream s = client.GetStream();
        string request = ((searchTerms == null) ? (selector + "\r\n") : (selector + "\t" + searchTerms + "\r\n"));
        await s.WriteAsync(Encoding.UTF8.GetBytes(request), linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        using MemoryStream ms = new MemoryStream();
        await s.CopyToAsync(ms, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        return ms.ToArray();
    }

    public static async Task<List<GopherItem>> FetchMenuAsync(
        string host,
        int port = 70,
        string selector = "",
        int timeoutMs = 15000,
        CancellationToken ct = default(CancellationToken))
    {
        byte[] bytes = await FetchAsync(host, port, selector, null, timeoutMs, ct).ConfigureAwait(continueOnCapturedContext: false);
        return ParseMenu(Encoding.UTF8.GetString(bytes));
    }

    public static List<GopherItem> ParseMenu(string menu)
    {
        List<GopherItem> list = new List<GopherItem>();
        string[] array = menu.Split('\n');
        foreach (string text in array)
        {
            string text2 = text.TrimEnd('\r');
            if (text2.Length != 0 && !(text2 == "."))
            {
                char c = text2[0];
                string[] array2 = text2.Substring(1).Split('\t');
                string display = ((array2.Length != 0) ? array2[0] : "");
                string selector = ((array2.Length > 1) ? array2[1] : "");
                string host = ((array2.Length > 2) ? array2[2] : "");
                int port = ((array2.Length > 3 && int.TryParse(array2[3], out var result)) ? result : 70);
                GopherItemType type = (GopherItemType)(Enum.IsDefined(typeof(GopherItemType), (int)c) ? c : '?');
                list.Add(new GopherItem(type, display, selector, host, port));
            }
        }

        return list;
    }

    public static (string Host, int Port, GopherItemType Type, string Selector) ParseUrl(string url)
    {
        string text = (url.StartsWith("gopher://", StringComparison.OrdinalIgnoreCase) ? url.Substring("gopher://".Length) : url);
        int num = text.IndexOf('/');
        string text2 = ((num < 0) ? text : text.Substring(0, num));
        string text3 = ((num < 0) ? "" : text.Substring(num + 1));
        int num2 = text2.IndexOf(':');
        string item = ((num2 < 0) ? text2 : text2.Substring(0, num2));
        int item2 = ((num2 < 0) ? 70 : int.Parse(text2.Substring(num2 + 1)));
        GopherItemType item3 = GopherItemType.Directory;
        string item4 = "";
        if (text3.Length > 0)
        {
            char c = text3[0];
            item3 = (GopherItemType)(Enum.IsDefined(typeof(GopherItemType), (int)c) ? c : '?');
            item4 = text3.Substring(1);
        }

        return (Host: item, Port: item2, Type: item3, Selector: item4);
    }
}
