namespace XUI.Cognition;

/// <summary>
/// Eve's "mind" router: dedicated brain cells (regions) with deterministic
/// engines answer first — mathematics, logic, spatial awareness, music,
/// vision, drawing — before any LLM guessing or Markov improvisation.
/// Programming / memory / self regions route to the host's existing systems
/// (corpus, brain store, growth report) and are named here so she knows
/// which part of herself is speaking.
/// </summary>
public static class CognitionService
{
    /// <summary>
    /// Tries the specialist cells in priority order. Returns true with a
    /// computed answer when a cell claims the question; otherwise false and
    /// the caller continues down its normal path (LLM / brain).
    /// </summary>
    public static bool TryRespond(string text, out string regionId, out string answer)
    {
        regionId = "";
        answer = "";
        string t = text.Trim();
        if (t.Length == 0)
        {
            return false;
        }

        // Self-knowledge: "brain cells" / "brain regions" inventory.
        if (t.Contains("brain cell", StringComparison.OrdinalIgnoreCase)
            || t.Contains("brain region", StringComparison.OrdinalIgnoreCase)
            || t.Contains("your brain", StringComparison.OrdinalIgnoreCase)
            || t.Contains("parts of your mind", StringComparison.OrdinalIgnoreCase))
        {
            regionId = "self";
            answer = "My mind, mapped out — dedicated cells, each with real machinery:\n" +
                     BrainRegions.SummaryText() +
                     "\nAsk me \"15% of 200\", \"truth table for P and Q\", \"distance between (0,0) and (3,4)\", " +
                     "\"what chord is C E G\", \"look at <image path>\", or \"draw a heart\" and the right cell answers directly.";
            return true;
        }

        // Deterministic cells, most specific first.
        if (LogicEngine.TryTruthTable(t, out string table))
        {
            regionId = "logic";
            answer = table;
            return true;
        }

        if (SpatialEngine.TryAnswer(t, out string spatial))
        {
            regionId = "spatial";
            answer = spatial;
            return true;
        }

        if (MusicEngine.TryAnswer(t, out string music))
        {
            regionId = "music";
            answer = music;
            return true;
        }

        if (VisionEngine.TryDescribe(t, out string vision))
        {
            regionId = "vision";
            answer = vision;
            return true;
        }

        if (DrawingEngine.TryDrawAscii(t, out string art))
        {
            regionId = "drawing";
            answer = art;
            return true;
        }

        if (MathEngine.TryEvaluate(t, out _, out string math))
        {
            regionId = "mathematics";
            answer = math;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Which region would claim this text (for status/meta displays)?
    /// </summary>
    public static BrainRegion? Route(string text) => BrainRegions.Route(text);

    /// <summary>
    /// Human label for the routed region, e.g. "Mathematics cell".
    /// </summary>
    public static string RegionLabel(string text)
    {
        var region = BrainRegions.Route(text);
        return region == null ? "General" : $"{region.DisplayName} cell";
    }
}
