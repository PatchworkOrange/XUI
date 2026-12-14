using System.Security.Cryptography;
using System.Text;

namespace XUI.PE;

/// <summary>
/// Import hash (imphash): MD5 over the ordered "dll.function" import list with
/// extensions stripped and names lower-cased — a stable signature for comparing
/// import tables across related binaries.
/// </summary>
public static class ImphashCalculator
{
    public static string Compute(PeFileInfo info)
    {
        var sb = new StringBuilder();
        foreach (var import in info.Imports)
        {
            if (sb.Length > 0)
            {
                sb.Append(',');
            }

            string dll = Path.GetFileNameWithoutExtension(import.Dll.ToLowerInvariant());
            string func = import.Name != null
                ? import.Name.ToLowerInvariant()
                : $"ord{import.Ordinal}";
            sb.Append(dll).Append('.').Append(func);
        }

        byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
