using System.Text.RegularExpressions;
using XUI.PE;

namespace XUI.Forensics;

/// <summary>
/// PE family clustering ("genealogy"): fingerprints each PE by imports, section
/// layout fingerprints, Rich-header products and sampled strings, then scores
/// pairwise similarity and groups near-relatives with single-linkage clustering.
/// </summary>
public static partial class PeGenealogy
{
    public static GenealogyResult Analyze(IReadOnlyList<string> pePaths, float threshold = 0.65f)
    {
        var fingerprints = new List<PeFingerprint>();
        foreach (string path in pePaths)
        {
            try
            {
                fingerprints.Add(Fingerprint(path));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                       or InvalidDataException or BadImageFormatException)
            {
                // Unreadable/non-PE inputs are skipped.
            }
        }

        int n = fingerprints.Count;
        var similarity = new float[n, n];
        for (int i = 0; i < n; i++)
        {
            similarity[i, i] = 1f;
            for (int j = i + 1; j < n; j++)
            {
                float score = Similarity(fingerprints[i], fingerprints[j]);
                similarity[i, j] = score;
                similarity[j, i] = score;
            }
        }

        // Single-linkage clustering scaled to group indices.
        var parent = Enumerable.Range(0, n).ToArray();
        int Find(int x)
        {
            while (parent[x] != x)
            {
                parent[x] = parent[parent[x]];
                x = parent[x];
            }

            return x;
        }

        void Union(int a, int b)
        {
            int ra = Find(a);
            int rb = Find(b);
            if (ra != rb)
            {
                parent[rb] = ra;
            }
        }

        for (int i = 0; i < n; i++)
        {
            for (int j = i + 1; j < n; j++)
            {
                if (similarity[i, j] >= threshold)
                {
                    Union(i, j);
                }
            }
        }

        var groups = Enumerable.Range(0, n)
            .GroupBy(Find)
            .Select(g => (IReadOnlyList<int>)g.ToList())
            .ToList();

        return new GenealogyResult
        {
            Fingerprints = fingerprints,
            Similarity = similarity,
            Groups = groups,
        };
    }

    public static PeFingerprint Fingerprint(string path)
    {
        var info = PeFileReader.Read(path);
        var deep = PeDeepParser.Parse(info);

        var imports = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var import in info.Imports)
        {
            string dll = Path.GetFileNameWithoutExtension(import.Dll.ToLowerInvariant());
            imports.Add($"{dll}!{(import.Name ?? $"ord{import.Ordinal}").ToLowerInvariant()}");
        }

        var sections = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var section in deep.SectionDetails)
        {
            sections.Add($"{section.Name.ToLowerInvariant()}:{section.Entropy:0.#}:{Math.Round(section.RawSize / 1024.0)}");
        }

        var rich = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string entry in deep.RichEntries)
        {
            var m = RichProductPattern().Match(entry);
            if (m.Success)
            {
                rich.Add(m.Groups[1].Value.ToUpperInvariant());
            }
        }

        var strings = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in PeStringScanner.Scan(info.Bytes, minLength: 6, maxResults: 4000))
        {
            strings.Add(s.Text.ToLowerInvariant());
            if (strings.Count >= 2000)
            {
                break;
            }
        }

        return new PeFingerprint(
            path,
            ImphashCalculator.Compute(info),
            imports,
            sections,
            rich,
            strings);
    }

    /// <summary>
    /// Weighted similarity 0..1 (imports .35, sections .20, rich .15, strings .20, imphash .10).
    /// </summary>
    public static float Similarity(PeFingerprint a, PeFingerprint b)
    {
        float score =
            Jaccard(a.Imports, b.Imports) * 0.35f
            + Jaccard(a.Sections, b.Sections) * 0.20f
            + Jaccard(a.RichProducts, b.RichProducts) * 0.15f
            + Jaccard(a.Strings, b.Strings) * 0.20f;
        if (string.Equals(a.Imphash, b.Imphash, StringComparison.Ordinal))
        {
            score += 0.10f;
        }

        return Math.Clamp(score, 0f, 1f);
    }

    private static float Jaccard(IReadOnlySet<string> a, IReadOnlySet<string> b)
    {
        if (a.Count == 0 && b.Count == 0)
        {
            return 0;
        }

        int intersection = 0;
        foreach (string item in a)
        {
            if (b.Contains(item))
            {
                intersection++;
            }
        }

        int union = a.Count + b.Count - intersection;
        return union == 0 ? 0 : (float)intersection / union;
    }

    [GeneratedRegex(@"Product\s+(0x[0-9A-Fa-f]+)")]
    private static partial Regex RichProductPattern();
}
