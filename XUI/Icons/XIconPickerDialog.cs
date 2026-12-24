using System.ComponentModel;
using XUI.Editors;
using XUI.Forms;
using XUI.Navigation;

namespace XUI.Icons;

/// <summary>
/// Browse and search the ~1,000 named icons (or every glyph in the icon font), by category, with a live preview at
/// several sizes. Used by the Glyph property editor in the designer; also handy at run time.
/// </summary>
public partial class XIconPickerDialog : XForm
{
    private const string AllCategory = "All icons";
    private const string RecentCategory = "Recently used";
    private const string EveryGlyph = "Every font glyph";

    private static readonly List<int> s_recent = [];
    private bool _syncing;

    public XIconPickerDialog()
        : this("")
    {
    }

    public XIconPickerDialog(string? glyph)
    {
        InitializeComponent();
        _set.Items.AddRange(["Icons and symbols", "Fluent icons", "Unicode symbols"]);
        _set.SelectedIndex = 0;
        _set.ItemHeight = Math.Max(Font.Height, _search.Height - LogicalToDeviceUnits(6));
        FillCategories();
        Refill();
        Glyph = glyph ?? "";
    }

    private void Search_TextChanged(object? sender, EventArgs e)
    {
        Refill();
    }

    private void Set_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_categories == null)
        {
            return;
        }

        FillCategories();
        Refill();
    }

    private void Categories_SelectedIndexChanged(object? sender, EventArgs e)
    {
        Refill();
    }

    private void Grid_SelectionChanged(object? sender, EventArgs e)
    {
        OnGridSelection();
    }

    private void Grid_CellActivated(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.OK;
        Close();
    }

    private void Value_TextChanged(object? sender, EventArgs e)
    {
        OnValueTyped();
    }

    private void NoneButton_Click(object? sender, EventArgs e)
    {
        Glyph = "";
        DialogResult = DialogResult.OK;
        Close();
    }

    private void OkButton_Click(object? sender, EventArgs e)
    {
        Remember();
    }

    /// <summary>
    /// How <see cref="Glyph"/> is written when the user picks a cell.
    /// </summary>
    [DefaultValue(GlyphValueFormat.Hex)]
    public GlyphValueFormat ValueFormat { get; set; } = GlyphValueFormat.Hex;

    /// <summary>
    /// The chosen glyph value ("" = no icon). Set it before showing to preselect.
    /// </summary>
    [DefaultValue(""), TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    public string Glyph
    {
        get => _value.Text.Trim();
        set
        {
            _syncing = true;
            _value.Text = value ?? "";
            SelectResolved(value); // keeps the caller's spelling (name / hex / character)
            _syncing = false;
            _preview.Glyph = value ?? "";
        }
    }

    /// <summary>
    /// The catalog entry for the current value, if it has one.
    /// </summary>
    public IconInfo? SelectedIcon => XIcons.FromGlyph(Glyph);

    /// <summary>
    /// Shows the picker; returns the chosen value, or null when cancelled.
    /// </summary>
    public static string? Pick(IWin32Window? owner, string? current, GlyphValueFormat format = GlyphValueFormat.Hex)
    {
        using var dlg = new XIconPickerDialog(current) { ValueFormat = format };
        return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Glyph : null;
    }

    /// <summary>
    /// Formats a code point the way <paramref name="format"/> asks.
    /// </summary>
    public static string Format(int code, GlyphValueFormat format) => format switch
    {
        GlyphValueFormat.Name when XIcons.FromCode(code) is { } i => i.Name,
        GlyphValueFormat.Character => char.ConvertFromUtf32(code),
        _ => code.ToString(code > 0xFFFF ? "X5" : "X4"),
    };

    // ---- data ----

    private IconSet? SetFilter => _set.SelectedIndex switch
    {
        1 => IconSet.Fluent,
        2 => IconSet.Symbol,
        _ => null
    };

    private void FillCategories()
    {
        var keep = _categories.SelectedItem?.Text;
        var items = new List<XItemList.Item> { new(AllCategory), new(RecentCategory) };
        if (SetFilter != IconSet.Symbol)
        {
            items.Add(new(EveryGlyph));
        }

        items.Add(new("Categories", IsHeader: true));
        foreach (var c in XIcons.All.Where(i => SetFilter == null || i.Set == SetFilter).Select(i => i.Category).Distinct().Order())
        {
            items.Add(new(c));
        }

        _categories.Items = items;
        int idx = keep == null ? 0 : items.FindIndex(i => i.Text == keep && !i.IsHeader);
        _categories.SelectedIndex = Math.Max(0, idx);
    }

    private void Refill()
    {
        var cat = _categories.SelectedItem?.Text ?? AllCategory;
        var q = _search.Text.Trim();
        IEnumerable<GlyphCell> cells;
        if (cat == EveryGlyph)
        {
            // every code point the icon font really has, named where the catalog knows it
            var font = GlyphPainter.FontName;
            cells = FontCoverage.GetCodePoints(font).Where(XIcons.IsIconFontCode)
                .Select(c => (Code: c, Info: XIcons.FromCode(c)))
                .Where(x => q.Length == 0
                    || (x.Info?.Matches(q) ?? x.Code
                        .ToString("X4")
                        .StartsWith(q.TrimStart('U', 'u', '+'), StringComparison.OrdinalIgnoreCase)))
                .Select(x => new GlyphCell(x.Code, font, x.Info?.Name));
        }
        else if (cat == RecentCategory)
        {
            cells = s_recent.Select(c => XIcons.FromCode(c)).Where(i => i != null
                && i.Matches(q)
                && (SetFilter == null || i.Set == SetFilter))
                .Select(i => new GlyphCell(i!.Code, i.FontName, i.Name));
        }
        else
        {
            cells = XIcons
                .SearchCatalog(q, cat == AllCategory ? null : cat, SetFilter)
                .Select(i => new GlyphCell(i.Code, i.FontName, i.Name));
        }

        var list = cells.ToList();
        _grid.SetCells(list);
        _count.Text = list.Count == 1 ? "1 icon" : $"{list.Count:N0} icons";
        if (_grid.SelectedIndex < 0)
        {
            SelectResolved(Glyph);
        }
    }

    private void SelectResolved(string? glyph)
    {
        var s = GlyphPainter.Resolve(glyph);
        if (s.Length > 0)
        {
            _grid.SelectCode(char.ConvertToUtf32(s, 0));
        }
    }

    private void OnGridSelection()
    {
        if (_syncing || _grid.SelectedCell is not { } cell)
        {
            return;
        }

        _syncing = true;
        _value.Text = Format(cell.Code, ValueFormat);
        _syncing = false;
        _preview.Glyph = cell.Text;
    }

    private void OnValueTyped()
    {
        if (_syncing)
        {
            return;
        }

        _preview.Glyph = _value.Text;
        _syncing = true;
        SelectResolved(_value.Text);
        _syncing = false;
    }

    private void Remember()
    {
        var s = GlyphPainter.Resolve(Glyph);
        if (s.Length == 0)
        {
            return;
        }

        int code = char.ConvertToUtf32(s, 0);
        s_recent.Remove(code);
        s_recent.Insert(0, code);
        if (s_recent.Count > 40)
        {
            s_recent.RemoveAt(s_recent.Count - 1);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        // typing anywhere goes to the search box; arrows from the search box move through the grid
        if (_search.ContainsFocus && e.KeyCode is Keys.Down or Keys.Up or Keys.PageDown or Keys.PageUp)
        {
            _grid.Focus();
            if (_grid.SelectedIndex < 0 && _grid.Cells.Count > 0)
            {
                _grid.SelectedIndex = 0;
            }

            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.F)
        {
            _search.Focus();
            e.Handled = true;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _search.Focus();
    }
}
