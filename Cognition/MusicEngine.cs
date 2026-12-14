using System.Text;
using System.Text.RegularExpressions;

namespace XUI.Cognition;

/// <summary>
/// Deterministic music cell: chord identification from note names, scale
/// spelling, semitone transposition, and common guitar voicings.
/// </summary>
public static partial class MusicEngine
{
    private static readonly string[] SharpNames = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];
    private static readonly string[] FlatNames = ["C", "Db", "D", "Eb", "E", "F", "Gb", "G", "Ab", "A", "Bb", "B"];

    private static int Mask(params int[] intervals)
    {
        int m = 0;
        foreach (int i in intervals)
        {
            m |= 1 << i;
        }

        return m;
    }

    private static readonly Dictionary<int, string> QualityByIntervalSet = new()
    {
        [Mask(0, 4, 7)] = "major",
        [Mask(0, 3, 7)] = "minor",
        [Mask(0, 3, 6)] = "diminished",
        [Mask(0, 4, 8)] = "augmented",
        [Mask(0, 4, 7, 10)] = "dominant 7",
        [Mask(0, 4, 7, 11)] = "major 7",
        [Mask(0, 3, 7, 10)] = "minor 7",
        [Mask(0, 3, 6, 9)] = "diminished 7",
        [Mask(0, 3, 6, 10)] = "half-diminished 7",
        [Mask(0, 5, 7)] = "sus4 (no 3rd)",
        [Mask(0, 2, 7)] = "sus2 (no 3rd)",
        [Mask(0)] = "single note / power-root only",
        [Mask(0, 7)] = "power chord (root+5th)",
    };

    private static readonly Dictionary<string, string> GuitarVoicings = new(StringComparer.OrdinalIgnoreCase)
    {
        ["C"] = "C major (open): x32010 — ring on A-string 3rd fret.",
        ["G"] = "G major (open): 320003 — the campfire classic.",
        ["D"] = "D major (open): xx0232.",
        ["A"] = "A major (open): x02220 (or barre 577655).",
        ["E"] = "E major (open): 022100.",
        ["Am"] = "A minor (open): x02210.",
        ["Em"] = "E minor (open): 022000.",
        ["Dm"] = "D minor (open): xx0231.",
        ["F"] = "F major: 133211 (full barre) — or easy F: xx3211.",
        ["Bm"] = "B minor: x24432 (barre).",
        ["Cmaj7"] = "C major 7: x32000.",
        ["G7"] = "G dominant 7: 320001.",
        ["D7"] = "D dominant 7: xx0212.",
        ["A7"] = "A dominant 7: x02020.",
        ["E7"] = "E dominant 7: 020100.",
    };

    public static bool TryAnswer(string text, out string answer)
    {
        answer = "";

        // "what chord is C E G" / "identify chord C E G B"
        var chordMatch = Regex.Match(
            text,
            @"(?i)(?:what chord is|identify(?: the)? chord|chord\s*(?:is|:|of)?)\s+((?:[A-G](?:#|b)?\s*)+)$");
        // Also accept a bare note list after 'chord' anywhere with >=3 notes at end.
        string? noteListText = null;
        if (chordMatch.Success)
        {
            noteListText = chordMatch.Groups[1].Value;
        }
        else if (text.Contains("chord", StringComparison.OrdinalIgnoreCase))
        {
            var tail = Regex.Match(text, @"((?:[A-G](?:#|b)?[\s,]+){2,}[A-G](?:#|b)?)\s*\.?\s*$", RegexOptions.IgnoreCase);
            if (tail.Success)
            {
                noteListText = tail.Groups[1].Value;
            }
        }

        if (noteListText != null)
        {
            var pcs = ParseNotes(noteListText);
            if (pcs.Count >= 2)
            {
                answer = IdentifyChord(pcs, text);
                return true;
            }
        }

        // "C major scale" / "A minor scale" / "D dorian scale"
        var scaleMatch = Regex.Match(
            text,
            @"(?i)\b([A-G](?:#|b)?)\s+(major|minor|dorian|mixolydian|lydian|phrygian|locrian|aeolian|ionian)\s+scale",
            RegexOptions.IgnoreCase);
        if (!scaleMatch.Success)
        {
            scaleMatch = Regex.Match(
                text,
                @"(?i)\bscale\s+(?:of\s+)?([A-G](?:#|b)?)\s+(major|minor|dorian|mixolydian|lydian|phrygian|locrian|aeolian|ionian)",
                RegexOptions.IgnoreCase);
        }

        if (scaleMatch.Success && TryNoteIndex(scaleMatch.Groups[1].Value, out int rootPc))
        {
            string mode = scaleMatch.Groups[2].Value.ToLowerInvariant();
            int[] steps = mode switch
            {
                "major" or "ionian" => [0, 2, 4, 5, 7, 9, 11],
                "minor" or "aeolian" => [0, 2, 3, 5, 7, 8, 10],
                "dorian" => [0, 2, 3, 5, 7, 9, 10],
                "mixolydian" => [0, 2, 4, 5, 7, 9, 10],
                "lydian" => [0, 2, 4, 6, 7, 9, 11],
                "phrygian" => [0, 1, 3, 5, 7, 8, 10],
                "locrian" => [0, 1, 3, 5, 6, 8, 10],
                _ => [0, 2, 4, 5, 7, 9, 11],
            };
            bool flatKey = scaleMatch.Groups[1].Value.Contains('b');
            var names = steps.Select(s => (flatKey ? FlatNames : SharpNames)[(rootPc + s) % 12]);
            answer = $"{scaleMatch.Groups[1].Value} {mode} scale: {string.Join(" – ", names)}.";
            return true;
        }

        // Transpose notes: "transpose C E G up 2" / "transpose ... down 3 semitones"
        var trMatch = Regex.Match(text, @"(?i)transpose\s+(.+?)\s+(up|down)\s+(\d+)", RegexOptions.IgnoreCase);
        if (trMatch.Success)
        {
            var pcs = ParseNotes(trMatch.Groups[1].Value);
            if (pcs.Count > 0 && int.TryParse(trMatch.Groups[3].Value, out int n))
            {
                int delta = trMatch.Groups[2].Value.Equals("down", StringComparison.OrdinalIgnoreCase) ? -n : n;
                var moved = pcs.Select(pc => SharpNames[(pc + delta) % 12]);
                answer = $"Transposed {delta:+#;-#;0} semitones: {string.Join(", ", moved)}.";
                return true;
            }
        }

        // Guitar voicing: "voicing for Am" / "guitar chord Am" / "how to play C on guitar"
        var voicingMatch = Regex.Match(
            text,
            @"(?i)(?:voicing for|guitar chord|how to play|fingering for)\s+([A-G](?:#|b)?(?:maj7|m7|7|min|maj|dim|aug|m)?)\b",
            RegexOptions.IgnoreCase);
        if (voicingMatch.Success)
        {
            string want = voicingMatch.Groups[1].Value.Trim();
            // Normalize 'min' -> 'm'
            string key = want
                .Replace("min", "m", StringComparison.OrdinalIgnoreCase)
                .Replace("maj", "maj", StringComparison.OrdinalIgnoreCase);
            if (GuitarVoicings.TryGetValue(key, out string? v))
            {
                answer = $"{key}: {v}";
                return true;
            }

            // Falls through to chord spelling from root+quality.
            if (TryNoteIndex(want, out int rpc) || TryNoteIndex(Regex.Match(want, @"^[A-G](?:#|b)?").Value, out rpc))
            {
                bool minor = key.EndsWith('m') && !key.Contains("maj", StringComparison.OrdinalIgnoreCase);
                int[] iv = minor ? [0, 3, 7] : [0, 4, 7];
                var notes = iv.Select(i => SharpNames[(rpc + i) % 12]);
                answer = $"{want} triad notes: {string.Join(", ", notes)}. A common guitar shape is a barre/root-position voicing built from those notes — ask me for a specific open chord (C, G, Am…) for exact frets.";
                return true;
            }
        }

        return false;
    }

    private static string IdentifyChord(List<int> orderedPcs, string original)
    {
        var set = orderedPcs.Distinct().ToList();
        int mask = 0;
        foreach (int pc in set)
        {
            mask |= 1 << pc;
        }

        // Try each note as root; normalized interval mask.
        string? best = null;
        foreach (int root in set)
        {
            int norm = 0;
            foreach (int pc in set)
            {
                norm |= 1 << ((pc - root + 12) % 12);
            }

            if (QualityByIntervalSet.TryGetValue(norm, out string? q))
            {
                string rootName = SharpNames[root];
                best = q is "major" ? $"{rootName} major" : q is "minor" ? $"{rootName} minor" : $"{rootName} {q}";
                if (root == set[0])
                {
                    break; // root-position reading preferred
                }
            }
        }

        var spelled = set.Select(pc => SharpNames[pc]);
        var sb = new StringBuilder($"Notes: {string.Join(", ", spelled)}.");
        if (best != null)
        {
            sb.Append($" That spells {best}.");
        }
        else
        {
            sb.Append(" I don't recognise that as a standard triad/seventh chord — it may be an extension, cluster, or poly-chord.");
        }

        if (GuitarVoicings.TryGetValue(best ?? "", out string? v))
        {
            sb.Append($" On guitar: {v}");
        }

        return sb.ToString();
    }

    private static List<int> ParseNotes(string text)
    {
        var result = new List<int>();
        foreach (Match m in NotePattern().Matches(text))
        {
            if (TryNoteIndex(m.Value, out int pc) && !result.Contains(pc))
            {
                result.Add(pc);
            }
        }

        return result;
    }

    private static bool TryNoteIndex(string note, out int pc)
    {
        pc = -1;
        if (note.Length == 0)
        {
            return false;
        }

        int basePc = note[0].ToString().ToUpperInvariant() switch
        {
            "C" => 0,
            "D" => 2,
            "E" => 4,
            "F" => 5,
            "G" => 7,
            "A" => 9,
            "B" => 11,
            _ => -1,
        };
        if (basePc < 0)
        {
            return false;
        }

        pc = basePc;
        if (note.Length > 1)
        {
            if (note[1] == '#')
            {
                pc++;
            }
            else if (note[1] == 'b' || note[1] == '♭')
            {
                pc--;
            }
        }

        pc = ((pc % 12) + 12) % 12;
        return true;
    }

    [GeneratedRegex(@"\b[A-G](?:#|b|♯|♭)?\b")]
    private static partial Regex NotePattern();
}
