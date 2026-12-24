using System.ComponentModel;
using System.Drawing.Design;

namespace XUI.Boards;

public partial class XKanban
{
    #region Card template

    private KanbanCardParts _parts = KanbanCardParts.Default;

    private string[] _cardFields = [];
    private int _titleLines = 3;
    private int _descriptionLines = 2;
    private string _idFormat = "{0}";
    private List<(string Field, string Caption, string Glyph, string Format)>? _parsedFields;

    /// <summary>
    /// Draw cards yourself (set Handled). Pair with <see cref="MeasureCard"/> for your own heights.
    /// </summary>
    public event EventHandler<KanbanCardPaintEventArgs>? CustomDrawCard;

    /// <summary>
    /// Height of a card you draw yourself.
    /// </summary>
    public event EventHandler<KanbanCardMeasureEventArgs>? MeasureCard;

    [Category("Appearance"), DefaultValue(KanbanCardParts.Default), Description("Which parts every card shows (the card template).")]
    [Editor("System.Windows.Forms.Design.FlagsEnumEditor, System.Design", typeof(UITypeEditor))]
    public KanbanCardParts CardParts
    {
        get => _parts;
        set
        {
            _parts = value;
            OnLayoutChanged();
        }
    }

    /// <summary>
    /// Extra lines under the description, one per entry: "Field", "Field|Caption", "Field|Caption|Glyph" or
    /// "Field|Caption|Glyph|Format" (Glyph = icon hex code or name, Format = a .NET format such as "N0" or "d MMM").
    /// Values come from <see cref="KanbanCard.Fields"/> (bound boards fill them from the row's fields of that name).
    /// </summary>
    [Category("Appearance"), Description("Extra lines on each card: \"Field|Caption|Glyph|Format\" (only Field is required).")]
    [Editor("System.Windows.Forms.Design.StringArrayEditor, System.Design", typeof(UITypeEditor))]
    public string[] CardFields
    {
        get => _cardFields;
        set
        {
            _cardFields = value ?? [];
            _parsedFields = null;
            Rebind();
            OnLayoutChanged();
        }
    }

    private bool ShouldSerializeCardFields() => _cardFields.Length > 0;
    private void ResetCardFields() => CardFields = [];

    [Category("Appearance"), DefaultValue(3), Description("Most lines the title wraps to (compact cards use at most 2).")]
    public int TitleLines
    {
        get => _titleLines;
        set
        {
            _titleLines = Math.Clamp(value, 1, 6);
            OnLayoutChanged();
        }
    }

    [Category("Appearance"), DefaultValue(2), Description("Most lines of the description shown.")]
    public int DescriptionLines
    {
        get => _descriptionLines;
        set
        {
            _descriptionLines = Math.Clamp(value, 1, 8);
            OnLayoutChanged();
        }
    }

    [Category("Appearance"), DefaultValue("{0}"), Description("How the Id part is written; {0} is the card's Id (\"TOUR-{0}\").")]
    public string IdFormat
    {
        get => _idFormat;
        set
        {
            _idFormat = string.IsNullOrEmpty(value) ? "{0}" : value;
            Invalidate();
        }
    }

    internal List<(string Field, string Caption, string Glyph, string Format)> ParsedFields => _parsedFields ??= [.. _cardFields
        .Where(s => !string.IsNullOrWhiteSpace(s))
        .Select(s => s.Split('|') is var p
            ? (p[0].Trim(), p.Length > 1
                ? p[1].Trim()
                : Grid.XGridColumn.SplitWords(p[0].Trim()), p.Length > 2 ? p[2].Trim() : "", p.Length > 3 ? p[3].Trim() : "")
            : default)];

    private bool Shows(KanbanCardParts part) => (_parts & part) != 0;

    /// <summary>
    /// The template's extra lines for a card that have a value.
    /// </summary>
    private IEnumerable<(string Caption, string Glyph, string Text)> FieldLines(KanbanCard c)
    {
        if (!Shows(KanbanCardParts.Fields))
        {
            yield break;
        }

#pragma warning disable IDE0042 // Deconstruct variable declaration
        foreach (var f in ParsedFields)
        {
            var text = c.FieldText(f.Field, f.Format);
            if (text.Length > 0)
            {
                yield return (f.Caption, f.Glyph, text);
            }
        }
#pragma warning restore IDE0042 // Deconstruct variable declaration
    }

    private string IdText(KanbanCard c) => !Shows(KanbanCardParts.Id) || c.Id == null
        ? ""
        : string.Format(System.Globalization.CultureInfo.CurrentCulture, _idFormat, c.Id);

    /// <summary>
    /// "3d", "5h", "12m": the card's time in its current column (the Age part).
    /// </summary>
    internal string AgeText(KanbanCard c)
    {
        var t = GetTimeInCurrentColumn(c);
        return t.TotalDays >= 1
            ? $"{(int)t.TotalDays}d"
            : t.TotalHours >= 1 ? $"{(int)t.TotalHours}h" : $"{Math.Max(0, (int)t.TotalMinutes)}m";
    }

    #endregion
}
