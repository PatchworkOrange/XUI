using System.Globalization;
using System.Text.RegularExpressions;

namespace XUI.Cognition;

/// <summary>
/// Deterministic spatial-awareness cell: 2D geometry and vector operations
/// answered from numbers in the question — distance, midpoint, area,
/// perimeter, hypotenuse, dot/cross products, rotation, angle conversion.
/// </summary>
public static partial class SpatialEngine
{
    public static bool TryAnswer(string text, out string answer)
    {
        answer = "";
        string t = text.Trim().TrimEnd('?');

        // Two coordinate pairs: (1,2) and (3,4) / (1, 2) to (3, 4)
        var pairs = PairPattern().Matches(t);
        if (pairs.Count >= 2 && TryPair(pairs[0], out var a) && TryPair(pairs[1], out var b))
        {
            double dx = b.X - a.X;
            double dy = b.Y - a.Y;
            if (Has(t, "midpoint"))
            {
                answer = $"Midpoint of ({Fmt(a.X)},{Fmt(a.Y)}) and ({Fmt(b.X)},{Fmt(b.Y)}) is ({Fmt((a.X + b.X) / 2)},{Fmt((a.Y + b.Y) / 2)}).";
                return true;
            }

            if (Has(t, "dot product"))
            {
                answer = $"Dot product of ({Fmt(a.X)},{Fmt(a.Y)}) · ({Fmt(b.X)},{Fmt(b.Y)}) = {Fmt(a.X * b.X + a.Y * b.Y)}.";
                return true;
            }

            if (Has(t, "cross product"))
            {
                answer = $"Cross product (z) of ({Fmt(a.X)},{Fmt(a.Y)}) × ({Fmt(b.X)},{Fmt(b.Y)}) = {Fmt(a.X * b.Y - a.Y * b.X)}.";
                return true;
            }

            if (Has(t, "angle between"))
            {
                double dot = a.X * b.X + a.Y * b.Y;
                double la = Math.Sqrt(a.X * a.X + a.Y * a.Y);
                double lb = Math.Sqrt(b.X * b.X + b.Y * b.Y);
                if (la == 0 || lb == 0)
                {
                    return false;
                }

                double deg = Math.Acos(Math.Clamp(dot / (la * lb), -1, 1)) * 180 / Math.PI;
                answer = $"Angle between ({Fmt(a.X)},{Fmt(a.Y)}) and ({Fmt(b.X)},{Fmt(b.Y)}) is {Fmt(deg)}° ({Fmt(deg * Math.PI / 180)} rad).";
                return true;
            }

            if (Has(t, "distance"))
            {
                answer = $"Distance between ({Fmt(a.X)},{Fmt(a.Y)}) and ({Fmt(b.X)},{Fmt(b.Y)}) is {Fmt(Math.Sqrt(dx * dx + dy * dy))}.";
                return true;
            }
        }

        var nums = Numbers(t);

        if (Has(t, "hypotenuse") && nums.Count >= 2)
        {
            answer = $"Hypotenuse of legs {Fmt(nums[0])} and {Fmt(nums[1])} is {Fmt(Math.Sqrt(nums[0] * nums[0] + nums[1] * nums[1]))}.";
            return true;
        }

        if (Has(t, "rotate") && pairs.Count >= 1 && nums.Count >= 3)
        {
            // Last number is usually the angle if pattern "rotate (x,y) by 90"
            TryPair(pairs[0], out var p);
            double ang = nums[^1] * Math.PI / 180;
            double c = Math.Cos(ang);
            double s = Math.Sin(ang);
            answer = $"Rotating ({Fmt(p.X)},{Fmt(p.Y)}) by {Fmt(nums[^1])}° gives ({Fmt(p.X * c - p.Y * s)},{Fmt(p.X * s + p.Y * c)}).";
            return true;
        }

        if (Has(t, "area of") || Has(t, "perimeter of"))
        {
            bool area = Has(t, "area of");
            if (Has(t, "circle") && nums.Count >= 1)
            {
                double r = nums[0];
                answer = area
                    ? $"Area of a circle with radius {Fmt(r)} is πr² = {Fmt(Math.PI * r * r)}."
                    : $"Circumference of a circle with radius {Fmt(r)} is 2πr = {Fmt(2 * Math.PI * r)}.";
                return true;
            }

            if (Has(t, "rectangle") && nums.Count >= 2)
            {
                answer = area
                    ? $"Area of a {Fmt(nums[0])} × {Fmt(nums[1])} rectangle is {Fmt(nums[0] * nums[1])}."
                    : $"Perimeter of a {Fmt(nums[0])} × {Fmt(nums[1])} rectangle is {Fmt(2 * (nums[0] + nums[1]))}.";
                return true;
            }

            if (Has(t, "triangle") && nums.Count >= 2)
            {
                if (area)
                {
                    answer = $"Area of a triangle with base {Fmt(nums[0])} and height {Fmt(nums[1])} is ½bh = {Fmt(0.5 * nums[0] * nums[1])}.";
                    return true;
                }

                if (nums.Count >= 3)
                {
                    answer = $"Perimeter of a triangle with sides {Fmt(nums[0])}, {Fmt(nums[1])}, {Fmt(nums[2])} is {Fmt(nums[0] + nums[1] + nums[2])}.";
                    return true;
                }
            }

            if (Has(t, "square") && nums.Count >= 1)
            {
                answer = area
                    ? $"Area of a square with side {Fmt(nums[0])} is {Fmt(nums[0] * nums[0])}."
                    : $"Perimeter of a square with side {Fmt(nums[0])} is {Fmt(4 * nums[0])}.";
                return true;
            }
        }

        if (Has(t, "degrees to radians") && nums.Count >= 1)
        {
            answer = $"{Fmt(nums[0])}° = {Fmt(nums[0] * Math.PI / 180)} rad.";
            return true;
        }

        if (Has(t, "radians to degrees") && nums.Count >= 1)
        {
            answer = $"{Fmt(nums[0])} rad = {Fmt(nums[0] * 180 / Math.PI)}°.";
            return true;
        }

        return false;
    }

    private static bool TryPair(Match m, out Pt pt)
    {
        pt = default;
        return double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double x)
               && double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double y)
               && ((pt = new Pt(x, y)) != default || true);
    }

    private static List<double> Numbers(string t) =>
        NumberPattern().Matches(t)
            .Select(m => double.TryParse(m.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : double.NaN)
            .Where(v => !double.IsNaN(v)).ToList();

    private static bool Has(string t, string phrase) =>
        t.Contains(phrase, StringComparison.OrdinalIgnoreCase);

    private static string Fmt(double v) => MathEngine.Fmt(v);

    [GeneratedRegex(@"\((-?\d+(?:\.\d+)?)\s*,\s*(-?\d+(?:\.\d+)?)\)")]
    private static partial Regex PairPattern();

    [GeneratedRegex(@"-?\d+(?:\.\d+)?")]
    private static partial Regex NumberPattern();
}
