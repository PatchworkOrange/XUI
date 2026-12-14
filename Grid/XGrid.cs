using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;
using XUI.Charts;
using XUI.Theming;

namespace XUI.Grid;

public partial class XGrid
{
    private GridFormatRuleCollection? _rules;
    private readonly Dictionary<GridFormatRule, RuleStats> _ruleStats = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Excel-style conditional formatting rules, evaluated in order.
    /// </summary>
    [Category("Appearance"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Editor("System.ComponentModel.Design.CollectionEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
    public GridFormatRuleCollection FormatRules => _rules ??= new GridFormatRuleCollection(this);

    internal void OnRulesChanged()
    {
        _ruleStats.Clear();
        Invalidate();
    }

    private void InvalidateRuleStats() => _ruleStats.Clear();

    private int _viewStamp;

    private void OnViewRebuilt()
    {
        _ruleStats.Clear();
        _viewStamp++;
    }

    private static double ToDouble(object? v) => v switch
    {
        null or DBNull => double.NaN,
        DateTime d => d.ToOADate(),
        bool => double.NaN,
        IConvertible c when v is not string => SafeDouble(c),
        string s => double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out var d) ? d : double.NaN,
        _ => double.NaN,
    };

    private static double SafeDouble(IConvertible c)
    {
        try
        {
            return c.ToDouble(CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
        {
            return double.NaN;
        }
    }

    private RuleStats Stats(GridFormatRule rule, XGridColumn col)
    {
        if (_ruleStats.TryGetValue(rule, out var s))
        {
            return s;
        }

        s = new RuleStats();
        var rows = _visibleData;
        if (rule.Kind is GridFormatRuleKind.Duplicate or GridFormatRuleKind.Unique)
        {
            s.Counts = new Dictionary<string, int>(StringComparer.CurrentCultureIgnoreCase);
            foreach (int i in rows)
            {
                var t = col.FormatValue(GetCellValue(i, col));
                s.Counts[t] = s.Counts.GetValueOrDefault(t) + 1;
            }
        }
        else
        {
            var vals = new List<double>(rows.Length);
            foreach (int i in rows)
            {
                double d = ToDouble(GetCellValue(i, col));
                if (!double.IsNaN(d))
                {
                    vals.Add(d);
                }
            }

            if (vals.Count > 0)
            {
                vals.Sort();
                s.Min = vals[0];
                s.Max = vals[^1];
                s.Avg = vals.Average();
                s.Median = vals.Count % 2 == 1 ? vals[vals.Count / 2] : (vals[vals.Count / 2 - 1] + vals[vals.Count / 2]) / 2;
                if (rule.Kind is GridFormatRuleKind.TopN or GridFormatRuleKind.BottomN)
                {
                    int n = rule.Percent
                        ? (int)Math.Ceiling(vals.Count * Math.Min(100, rule.Count) / 100.0)
                        : Math.Min(rule.Count, vals.Count);
                    n = Math.Clamp(n, 1, vals.Count);
                    s.Threshold = rule.Kind == GridFormatRuleKind.TopN ? vals[^n] : vals[n - 1];
                }
            }
        }

        _ruleStats[rule] = s;
        return s;
    }

    /// <summary>
    /// Evaluates every rule for a cell (row rules from other columns included).
    /// </summary>
    internal GridCellStyle EvaluateRules(int dataIndex, XGridColumn col, bool light = false)
    {
        bool darkTheme = !light && Theme.IsDark;
        var style = GridCellStyle.None;
        if (_rules == null || _rules.Count == 0)
        {
            return style;
        }

        bool stopped = false;
        foreach (var rule in _rules)
        {
            if (!rule.Enabled || stopped)
            {
                continue;
            }

            bool own = string.Equals(rule.FieldName, col.FieldName, StringComparison.OrdinalIgnoreCase);
            if (!own && !rule.ApplyToRow)
            {
                continue;
            }

            var testCol = own ? col : _columns[rule.FieldName];
            if (testCol == null)
            {
                continue;
            }

            object? value = GetCellValue(dataIndex, testCol);
            switch (rule.Kind)
            {
                case GridFormatRuleKind.DataBar when own:
                    {
                        var s = Stats(rule, testCol);
                        double v = ToDouble(value);
                        if (double.IsNaN(v) || double.IsNaN(s.Min))
                        {
                            break;
                        }

                        double lo = Math.Min(0, s.Min);
                        double hi = Math.Max(0, s.Max);
                        double span = hi - lo;
                        if (span <= 0)
                        {
                            break;
                        }

                        style.BarAxis = -lo / span;
                        style.Bar = v / span;
                        var dark = darkTheme;
                        style.BarColor = v < 0
                            ? ChartPalette.Series(1, dark)
                            : rule.BarColor.IsEmpty ? ChartPalette.Series(0, dark) : rule.BarColor;
                        if (!rule.ShowValue)
                        {
                            style.HideText = true;
                        }

                        break;
                    }

                case GridFormatRuleKind.ColorScale when own:
                    {
                        var s = Stats(rule, testCol);
                        double v = ToDouble(value);
                        if (double.IsNaN(v) || double.IsNaN(s.Min) || s.Max <= s.Min)
                        {
                            break;
                        }

                        style.Back = ScaleColor(rule, s, v, darkTheme);
                        style.Fore = ChartPalette.TextOn(style.Back);
                        break;
                    }

                case GridFormatRuleKind.IconSet when own:
                    {
                        var s = Stats(rule, testCol);
                        double v = ToDouble(value);
                        if (double.IsNaN(v) || double.IsNaN(s.Min))
                        {
                            break;
                        }

                        double t = s.Max > s.Min ? (v - s.Min) / (s.Max - s.Min) : 0.5;
                        if (rule.ReverseIcons)
                        {
                            t = 1 - t;
                        }

                        style.IconSet = rule.IconSet;
                        style.IconLevel = t;
                        style.Icon = rule.IconSet == GridIconSet.Signal
                            ? (t >= 0.75 ? 0 : t >= 0.5 ? 1 : t >= 0.25 ? 2 : 3)
                            : (t >= 2 / 3.0 ? 0 : t >= 1 / 3.0 ? 1 : 2);
                        if (!rule.ShowValue)
                        {
                            style.HideText = true;
                        }

                        break;
                    }

                case GridFormatRuleKind.DataBar or GridFormatRuleKind.ColorScale or GridFormatRuleKind.IconSet:
                    break; // these draw only in their own column
                default:
                    if (!Matches(rule, testCol, value))
                    {
                        break;
                    }

                    if (!rule.BackColor.IsEmpty)
                    {
                        style.Back = rule.BackColor;
                    }

                    if (!rule.ForeColor.IsEmpty)
                    {
                        style.Fore = rule.ForeColor;
                    }

                    style.Font |= rule.FontStyle;
                    if (rule.StopIfTrue)
                    {
                        stopped = true;
                    }

                    break;
            }
        }

        return style;
    }

    private bool Matches(GridFormatRule rule, XGridColumn col, object? value)
    {
        switch (rule.Kind)
        {
            case GridFormatRuleKind.Custom:
                return rule.Condition?.Invoke(value) == true;
            case GridFormatRuleKind.ContainsText:
                return rule.Text.Length > 0 && col.FormatValue(value).Contains(rule.Text, StringComparison.CurrentCultureIgnoreCase);
            case GridFormatRuleKind.Duplicate or GridFormatRuleKind.Unique:
                {
                    var counts = Stats(rule, col).Counts!;
                    int n = counts.GetValueOrDefault(col.FormatValue(value));
                    return rule.Kind == GridFormatRuleKind.Duplicate ? n > 1 : n == 1;
                }

            case GridFormatRuleKind.TopN
                or GridFormatRuleKind.BottomN
                or GridFormatRuleKind.AboveAverage
                or GridFormatRuleKind.BelowAverage:
                {
                    var s = Stats(rule, col);
                    double v = ToDouble(value);
                    if (double.IsNaN(v))
                    {
                        return false;
                    }

                    return rule.Kind switch
                    {
                        GridFormatRuleKind.TopN => v >= s.Threshold,
                        GridFormatRuleKind.BottomN => v <= s.Threshold,
                        GridFormatRuleKind.AboveAverage => v > s.Avg,
                        _ => v < s.Avg,
                    };
                }

            case GridFormatRuleKind.CellValue:
                {
                    int c1 = CompareTo(value, rule.Value1);
                    int c2 = rule.Value2.Length > 0 ? CompareTo(value, rule.Value2) : 0;
                    if (c1 == int.MinValue)
                    {
                        return false;
                    }

                    return rule.Operator switch
                    {
                        GridFormatOperator.Equal => c1 == 0,
                        GridFormatOperator.NotEqual => c1 != 0,
                        GridFormatOperator.Greater => c1 > 0,
                        GridFormatOperator.GreaterOrEqual => c1 >= 0,
                        GridFormatOperator.Less => c1 < 0,
                        GridFormatOperator.LessOrEqual => c1 <= 0,
                        GridFormatOperator.Between => c1 >= 0 && c2 != int.MinValue && c2 <= 0,
                        GridFormatOperator.NotBetween => c1 < 0 || c2 != int.MinValue && c2 > 0,
                        _ => false,
                    };
                }
        }

        return false;
    }

    /// <summary>
    /// Compares a cell value with rule text (numbers, dates or text); int.MinValue when they can't compare.
    /// </summary>
    private static int CompareTo(object? value, string text)
    {
        if (value is null or DBNull)
        {
            return int.MinValue;
        }

        if (value is DateTime dt)
        {
            return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                || DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out d)
                ? dt.CompareTo(d)
                : int.MinValue;
        }

        if (value is bool b)
        {
            return bool.TryParse(text, out var tb) ? b.CompareTo(tb) : int.MinValue;
        }

        if (value is not string && value is IConvertible)
        {
            double v = ToDouble(value);
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && !double.IsNaN(v)
                ? v.CompareTo(n)
                : int.MinValue;
        }

        return string.Compare(Convert.ToString(value, CultureInfo.CurrentCulture), text, StringComparison.CurrentCultureIgnoreCase);
    }

    private static Color ScaleColor(GridFormatRule rule, RuleStats s, double v, bool dark)
    {
        double mid = double.IsNaN(rule.Midpoint) ? s.Median : rule.Midpoint;
        switch (rule.ScaleStyle)
        {
            case GridColorScaleStyle.Diverging:
                {
                    double d = Math.Max(Math.Abs(s.Max - mid), Math.Abs(mid - s.Min));
                    double t = d <= 0 ? 0.5 : 0.5 + (v - mid) / d / 2;
                    // softer than the heatmap's ends so text stays readable in a table
                    return ChartPalette.Lerp(ChartPalette.Diverging(0.5, dark), ChartPalette.Diverging(t, dark), 0.85);
                }

            case GridColorScaleStyle.Custom:
                {
                    Color lo = rule.MinColor.IsEmpty ? Color.White : rule.MinColor;
                    Color hi = rule.MaxColor.IsEmpty ? ChartPalette.Series(0, dark) : rule.MaxColor;
                    if (!rule.MidColor.IsEmpty)
                    {
                        return v <= mid
                            ? ChartPalette.Lerp(lo, rule.MidColor, mid > s.Min ? (v - s.Min) / (mid - s.Min) : 1)
                            : ChartPalette.Lerp(rule.MidColor, hi, s.Max > mid ? (v - mid) / (s.Max - mid) : 0);
                    }

                    return ChartPalette.Lerp(lo, hi, (v - s.Min) / (s.Max - s.Min));
                }

            default:
                // the lighter two-thirds of the ramp: dark enough to rank, light enough to read
                return ChartPalette.Sequential((v - s.Min) / (s.Max - s.Min) * 0.7, dark);
        }
    }

    #region Drawing bars and icons (shared by the grid, cards and printing)

    internal static void DrawDataBar(Graphics g, Rectangle inner, Rectangle cell, GridCellStyle st, float pad)
    {
        if (double.IsNaN(st.Bar))
        {
            return;
        }

        var area = RectangleF.FromLTRB(inner.Left, cell.Top + pad, inner.Right, cell.Bottom - pad);
        float axis = area.Left + (float)st.BarAxis * area.Width;
        float w = (float)(st.Bar * area.Width);
        var r = w >= 0 ? new RectangleF(axis, area.Top, w, area.Height) : new RectangleF(axis + w, area.Top, -w, area.Height);
        if (r.Width < 0.5f)
        {
            return;
        }

        using var b = new SolidBrush(ColorUtil.WithAlpha(st.BarColor, 95));
        g.FillRectangle(b, r);
        using var p = new Pen(ColorUtil.WithAlpha(st.BarColor, 200), 1f);
        float edge = w >= 0 ? r.Right - 1 : r.Left;
        g.DrawLine(p, edge, r.Top, edge, r.Bottom - 1);
        if (st.BarAxis > 0.001)
        {
            using (var ap = new Pen(Color.FromArgb(120, 128, 128, 128)))
            {
                ap.DashStyle = DashStyle.Dot;
                g.DrawLine(ap, axis, cell.Top + 2, axis, cell.Bottom - 2);
            }
        }
    }

    /// <summary>
    /// Draws a status icon. Every set changes shape as well as color, so it reads without color.
    /// </summary>
    internal static void DrawIcon(Graphics g, RectangleF r, GridCellStyle st, XTheme t)
    {
        if (st.Icon < 0)
        {
            return;
        }

        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color good = ChartPalette.Good;
        Color warn = ChartPalette.Warning;
        Color bad = ChartPalette.Critical;
        Color c = st.Icon == 0 ? good : st.Icon == 1 ? warn : bad;
        float cx = r.Left + r.Width / 2;
        float cy = r.Top + r.Height / 2;
        float s = Math.Min(r.Width, r.Height);
        switch (st.IconSet)
        {
            case GridIconSet.Arrows:
                {
                    using var p = new Pen(c, Math.Max(1.6f, s / 7))
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round,
                        LineJoin = LineJoin.Round
                    };
                    float a = s * 0.36f;
                    if (st.Icon == 0)
                    {
                        g.DrawLine(p, cx, cy + a, cx, cy - a);
                        g.DrawLines(
                            p,
                            [new PointF(cx - a * 0.7f, cy - a * 0.3f), new PointF(cx, cy - a), new PointF(cx + a * 0.7f, cy - a * 0.3f)]);
                    }
                    else if (st.Icon == 1)
                    {
                        g.DrawLine(p, cx - a, cy, cx + a, cy);
                        g.DrawLines(
                            p,
                            [new PointF(cx + a * 0.3f, cy - a * 0.7f), new PointF(cx + a, cy), new PointF(cx + a * 0.3f, cy + a * 0.7f)]);
                    }
                    else
                    {
                        g.DrawLine(p, cx, cy - a, cx, cy + a);
                        g.DrawLines(
                            p,
                            [new PointF(cx - a * 0.7f, cy + a * 0.3f), new PointF(cx, cy + a), new PointF(cx + a * 0.7f, cy + a * 0.3f)]);
                    }

                    break;
                }

            case GridIconSet.Triangles:
                {
                    using var b = new SolidBrush(c);
                    float a = s * 0.38f;
                    if (st.Icon == 0)
                    {
                        g.FillPolygon(b, [new PointF(cx, cy - a), new PointF(cx + a, cy + a * 0.7f), new PointF(cx - a, cy + a * 0.7f)]);
                    }
                    else if (st.Icon == 1)
                    {
                        g.FillRectangle(b, cx - a, cy - s * 0.08f, a * 2, s * 0.16f);
                    }
                    else
                    {
                        g.FillPolygon(b, [new PointF(cx, cy + a), new PointF(cx + a, cy - a * 0.7f), new PointF(cx - a, cy - a * 0.7f)]);
                    }

                    break;
                }

            case GridIconSet.TrafficLights:
                {
                    using var b = new SolidBrush(c);
                    float a = s * 0.45f;
                    g.FillEllipse(b, cx - a, cy - a, a * 2, a * 2);
                    using var p = new Pen(st.Icon == 1 ? Color.FromArgb(40, 30, 0) : Color.White, Math.Max(1.4f, s / 9))
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round
                    };
                    float k = a * 0.5f;
                    if (st.Icon == 0)
                    {
                        g.DrawLines(
                            p,
                            [new PointF(cx - k, cy), new PointF(cx - k * 0.2f, cy + k * 0.7f), new PointF(cx + k, cy - k * 0.6f)]);
                    }
                    else if (st.Icon == 1)
                    {
                        g.DrawLine(p, cx, cy - k, cx, cy + k * 0.2f);
                        g.DrawLine(p, cx, cy + k * 0.75f, cx, cy + k * 0.8f);
                    }
                    else
                    {
                        g.DrawLine(p, cx - k * 0.7f, cy - k * 0.7f, cx + k * 0.7f, cy + k * 0.7f);
                        g.DrawLine(p, cx + k * 0.7f, cy - k * 0.7f, cx - k * 0.7f, cy + k * 0.7f);
                    }

                    break;
                }

            case GridIconSet.Signal:
                {
                    int filled = 4 - st.Icon;
                    float bw = s / 6;
                    float gap = s / 12;
                    float x0 = cx - (4 * bw + 3 * gap) / 2;
                    using var on = new SolidBrush(t.Accent);
                    using var off = new SolidBrush(ColorUtil.WithAlpha(t.Text, 45));
                    for (int i = 0; i < 4; i++)
                    {
                        float h = s * (0.3f + 0.2f * i);
                        g.FillRectangle(i < filled ? on : off, x0 + i * (bw + gap), cy + s / 2 - h, bw, h); // bars stand on one baseline
                    }

                    break;
                }

            case GridIconSet.Stars:
                {
                    using var path = new GraphicsPath();
                    float ro = s * 0.48f;
                    float ri = ro * 0.45f;
                    var pts = Enumerable.Range(0, 10).Select(i =>
                    {
                        double ang = -Math.PI / 2 + i * Math.PI / 5;
                        float rr = i % 2 == 0 ? ro : ri;
                        return new PointF(cx + (float)Math.Cos(ang) * rr, cy + (float)Math.Sin(ang) * rr);
                    }).ToArray();
                    path.AddPolygon(pts);
                    var gold = ChartPalette.Warning;
                    if (st.Icon == 0)
                    {
                        using (var b = new SolidBrush(gold))
                        {
                            g.FillPath(b, path);
                        }
                    }
                    else if (st.Icon == 1)
                    {
                        var state = g.Save();
                        g.SetClip(new RectangleF(cx - ro, cy - ro, ro, ro * 2));
                        using (var b = new SolidBrush(gold))
                        {
                            g.FillPath(b, path);
                        }

                        g.Restore(state);
                    }

                    using (var p = new Pen(st.Icon == 2 ? ColorUtil.WithAlpha(t.Text, 110) : ColorUtil.Darken(gold, 0.15f), 1f))
                    {
                        g.DrawPath(p, path);
                    }

                    break;
                }
        }

        g.SmoothingMode = old;
    }

    #endregion

    #region Quick formatting from the header menu

    private ToolStripMenuItem ConditionalFormattingMenu(XGridColumn col)
    {
        var menu = new ToolStripMenuItem("Conditional Formatting");
        bool numeric = col.EffectiveKind is GridColumnKind.Number or GridColumnKind.Progress || col.EffectiveKind == GridColumnKind.Date;
        void Add(
            ToolStripMenuItem parent,
            string text,
            Action a,
            bool enabled = true) => parent.DropDownItems.Add(new ToolStripMenuItem(text, null, (_, _) => a()) { Enabled = enabled });
        Add(menu, "Data Bars", () => FormatRules.AddDataBar(col.FieldName), numeric);
        var scales = new ToolStripMenuItem("Color Scale") { Enabled = numeric };
        Add(scales, "Sequential (light → dark)", () => FormatRules.AddColorScale(col.FieldName));
        Add(scales, "Diverging (around the median)", () => FormatRules.AddColorScale(col.FieldName, GridColorScaleStyle.Diverging));
        menu.DropDownItems.Add(scales);
        var icons = new ToolStripMenuItem("Icon Set") { Enabled = numeric };
        foreach (var set in Enum.GetValues<GridIconSet>())
        {
            var s = set;
            Add(icons, s.ToString(), () => FormatRules.AddIconSet(col.FieldName, s));
        }

        menu.DropDownItems.Add(icons);
        menu.DropDownItems.Add(new ToolStripSeparator());
        var hi = Theme.IsDark ? Color.FromArgb(90, 70, 20) : Color.FromArgb(255, 235, 156);
        var hiFore = Theme.IsDark ? Color.FromArgb(255, 230, 160) : Color.FromArgb(120, 80, 0);
        Add(menu, "Highlight Top 10", () => FormatRules.Add(new GridFormatRule(col.FieldName, GridFormatRuleKind.TopN)
        {
            BackColor = hi,
            ForeColor = hiFore
        }), numeric);
        Add(menu, "Highlight Bottom 10", () => FormatRules.Add(new GridFormatRule(col.FieldName, GridFormatRuleKind.BottomN)
        {
            BackColor = hi,
            ForeColor = hiFore
        }), numeric);
        Add(menu, "Highlight Above Average", () => FormatRules.Add(new GridFormatRule(col.FieldName, GridFormatRuleKind.AboveAverage)
        {
            BackColor = hi,
            ForeColor = hiFore
        }), numeric);
        Add(menu, "Highlight Duplicates", () => FormatRules.Add(new GridFormatRule(col.FieldName, GridFormatRuleKind.Duplicate)
        {
            BackColor = hi,
            ForeColor = hiFore
        }));
        menu.DropDownItems.Add(new ToolStripSeparator());
        bool has = _rules != null && _rules.Any(r => string.Equals(r.FieldName, col.FieldName, StringComparison.OrdinalIgnoreCase));
        Add(menu, "Clear Rules (this column)", () =>
        {
            foreach (var r in FormatRules
                .Where(r => string.Equals(r.FieldName, col.FieldName, StringComparison.OrdinalIgnoreCase))
                .ToList())
            {
                FormatRules.Remove(r);
            }
        }, has);
        Add(menu, "Clear All Rules", () => FormatRules.Clear(), _rules is { Count: > 0 });
        return menu;
    }

    #endregion
}
