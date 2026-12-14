namespace XUI.Cognition;

/// <summary>
/// The registered specialist regions ("brain cells") and their routing keywords.
/// </summary>
public static class BrainRegions
{
    public static IReadOnlyList<BrainRegion> All
 { get; } =
    [
        new("programming", "Programming", "Code, translation between languages, debugging, corpus/symbols",
            ["code", "function", "compile", "debug", "refactor", "translate code", "program in", ".cs", ".cpp", ".pas", ".java"],
            ["corpus search", "symbol definitions", "file tools", "LLM translation", "VS/MSBuild/PowerShell execution"]),
        new("mathematics", "Mathematics", "Arithmetic, algebra, calculus basics, number theory",
            ["math", "calculate", "equation", "integral", "derivative", "probability", "sqrt", "percent of", "gcd", "how much is"],
            ["expression evaluator", "functions & constants", "gcd/lcm", "percent-of"]),
        new("logic", "Logic", "Propositional logic, truth tables, syllogisms, fallacies",
            ["logic", "truth table", "syllogism", "fallacy", "entails", "implies"],
            ["propositional parser", "full truth-table generation"]),
        new("spatial", "Spatial Awareness", "Geometry, coordinates, vectors, rotations",
            [
                "distance between",
                "area of",
                "perimeter",
                "angle",
                "rotate",
                "midpoint",
                "dot product",
                "cross product",
                "hypotenuse",
                "radius",
                "coordinate"],
            ["2D geometry", "vector ops", "angle/radian conversion"]),
        new("vision", "Vision", "Seeing images: layout, colour, light, form",
            ["image", "picture", "photo", "look at", "describe this", "seeing"],
            ["dimensions & format", "colour/brightness stats", "quadrant light map", "ASCII rendering"]),
        new("drawing", "Drawing", "Making pictures: ASCII, SVG, PNG",
            ["draw", "sketch", "picture of", "illustration"],
            ["ASCII art", "SVG export", "PNG render"]),
        new("music", "Music", "Theory, guitar tablature, chord voicings, transposition between instruments",
            ["chord", "guitar", "tab", "tablature", "scale", "voicing", "transpose", "fret", "melody"],
            ["chord identification", "scale spelling", "tab transposition"]),
        new("memory", "Memory", "Stored learning: facts, brain store by category+alphabet",
            ["remember", "recall", "what do you know", "stored"],
            ["fact memory", "brain-store retrieval (/remember)"]),
        new("self", "Self", "Metacognition: growth, learning status, self-improvement",
            ["how have you grown", "self-improve", "yourself", "status report"],
            ["growth report", "autonomous cycles", "exam history"]),
    ];

    public static BrainRegion? ById(string id) =>
        All.FirstOrDefault(r => string.Equals(r.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Best-matching region for free text by keyword hits (null when nothing claims it).
    /// </summary>
    public static BrainRegion? Route(string text)
    {
        BrainRegion? best = null;
        int bestScore = 0;
        foreach (var region in All)
        {
            int score = region.Keywords.Count(k => text.Contains(k, StringComparison.OrdinalIgnoreCase));
            if (score > bestScore)
            {
                bestScore = score;
                best = region;
            }
        }

        return bestScore > 0 ? best : null;
    }

    public static string SummaryText() =>
        "Brain regions online:\n" +
        string.Join("\n", All.Select(r => $"• {r.DisplayName} — {r.Domain}"));
}
