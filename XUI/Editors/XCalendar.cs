using System.ComponentModel;
using System.Globalization;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Editors;

/// <summary>
/// Month calendar: month / year / decade views (click the title to zoom out), single or range selection,
/// min/max, week numbers, highlighted dates, culture-aware first day of week, keyboard navigation and
/// per-day formatting.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(SelectedDateChanged)), DefaultProperty(nameof(SelectedDate))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(SelectionMode), nameof(ShowWeekNumbers), nameof(ShowTodayButton), nameof(HighlightWeekends), nameof(FirstDayOfWeek), nameof(MinDate), nameof(MaxDate))]
[Description("Themed month calendar with range selection, week numbers and month/year/decade views.")]
public class XCalendar : XControl
{
    private DateTime _display = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime _focusDay = DateTime.Today;
    private DateTime? _selStart;
    private DateTime? _selEnd;
    private DateTime _min = new(1753, 1, 1);
    private DateTime _max = new(9998, 12, 31);
    private CalendarView _view = CalendarView.Month;
    private CalendarSelectionMode _mode = CalendarSelectionMode.Single;
    private Day _firstDay = Day.Default;
    private bool _weekNumbers;
    private bool _todayButton = true;
    private bool _weekends = true;
    private readonly HashSet<DateTime> _highlighted = [];
    private Color _selBack;
    private Color _selFore;
    private Color _rangeBack;
    private Color _todayBorder;
    private Color _weekendFore;
    private Color _otherFore;
    private Color _headerFore;

    private Rectangle _prevRect;
    private Rectangle _nextRect;
    private Rectangle _titleRect;
    private Rectangle _todayRect;
    private Rectangle _gridRect;
    private int _hotCell = -1;
    private bool _hotPrev;
    private bool _hotNext;
    private bool _hotTitle;
    private bool _hotToday;

    public XCalendar()
    {
        SetStyle(ControlStyles.Selectable, true);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(290, 310);

    public event EventHandler? SelectedDateChanged;

    /// <summary>
    /// Raised when the user picks a day (click or Enter).
    /// </summary>
    public event EventHandler<DateTime>? DateClicked;

    public event EventHandler<CalendarDayFormattingEventArgs>? DayFormatting;
    public event EventHandler? DisplayMonthChanged;

    #region Properties

    [Category("Behavior"), DefaultValue(null), Bindable(true)]
    public DateTime? SelectedDate
    {
        get => _selStart;
        set => SetSelection(value?.Date, value?.Date);
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime? SelectionStart => _selStart;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime? SelectionEnd => _selEnd ?? _selStart;

    public void SetSelection(DateTime? start, DateTime? end)
    {
        if (start.HasValue && end.HasValue && end < start)
        {
            (start, end) = (end, start);
        }

        if (start == _selStart && end == _selEnd)
        {
            return;
        }

        _selStart = start?.Date;
        _selEnd = end?.Date;
        if (start.HasValue)
        {
            _focusDay = start.Value;
            EnsureDisplayed(start.Value);
        }

        Invalidate();
        SelectedDateChanged?.Invoke(this, EventArgs.Empty);
    }

    [Category("Behavior"), Description("First day of the displayed month.")]
    public DateTime DisplayMonth
    {
        get => _display;
        set
        {
            _display = new DateTime(value.Year, value.Month, 1);
            Invalidate();
            DisplayMonthChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private bool ShouldSerializeDisplayMonth() => false;

    [Category("Behavior"), DefaultValue(CalendarSelectionMode.Single)]
    public CalendarSelectionMode SelectionMode
    {
        get => _mode;
        set
        {
            _mode = value;
            Invalidate();
        }
    }

    [Category("Behavior")]
    public DateTime MinDate
    {
        get => _min;
        set
        {
            _min = value.Date;
            Invalidate();
        }
    }

    [Category("Behavior")]
    public DateTime MaxDate
    {
        get => _max;
        set
        {
            _max = value.Date;
            Invalidate();
        }
    }

    private bool ShouldSerializeMinDate() => _min != new DateTime(1753, 1, 1);
    private bool ShouldSerializeMaxDate() => _max != new DateTime(9998, 12, 31);
    private void ResetMinDate() => MinDate = new DateTime(1753, 1, 1);
    private void ResetMaxDate() => MaxDate = new DateTime(9998, 12, 31);

    [Category("Appearance"), DefaultValue(Day.Default), Description("Default = current culture.")]
    public Day FirstDayOfWeek
    {
        get => _firstDay;
        set
        {
            _firstDay = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false)]
    public bool ShowWeekNumbers
    {
        get => _weekNumbers;
        set
        {
            _weekNumbers = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowTodayButton
    {
        get => _todayButton;
        set
        {
            _todayButton = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool HighlightWeekends
    {
        get => _weekends;
        set
        {
            _weekends = value;
            Invalidate();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CalendarView View
    {
        get => _view;
        set
        {
            _view = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Dates drawn bold with a dot (events, holidays...).
    /// </summary>
    [Category("Behavior"), Description("Dates shown bold with a marker dot.")]
    public DateTime[] HighlightedDates
    {
        get => _highlighted.OrderBy(d => d).ToArray();
        set
        {
            _highlighted.Clear();
            foreach (var d in value ?? [])
            {
                _highlighted.Add(d.Date);
            }

            Invalidate();
        }
    }

    private bool ShouldSerializeHighlightedDates() => _highlighted.Count > 0;
    private void ResetHighlightedDates() => HighlightedDates = [];

    [Category("Colors")]
    public Color SelectedBackColor
    {
        get => _selBack;
        set
        {
            _selBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color SelectedForeColor
    {
        get => _selFore;
        set
        {
            _selFore = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color RangeBackColor
    {
        get => _rangeBack;
        set
        {
            _rangeBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color TodayBorderColor
    {
        get => _todayBorder;
        set
        {
            _todayBorder = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color WeekendForeColor
    {
        get => _weekendFore;
        set
        {
            _weekendFore = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color OtherMonthForeColor
    {
        get => _otherFore;
        set
        {
            _otherFore = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color HeaderForeColor
    {
        get => _headerFore;
        set
        {
            _headerFore = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeSelectedBackColor() => !_selBack.IsEmpty;
    private bool ShouldSerializeSelectedForeColor() => !_selFore.IsEmpty;
    private bool ShouldSerializeRangeBackColor() => !_rangeBack.IsEmpty;
    private bool ShouldSerializeTodayBorderColor() => !_todayBorder.IsEmpty;
    private bool ShouldSerializeWeekendForeColor() => !_weekendFore.IsEmpty;
    private bool ShouldSerializeOtherMonthForeColor() => !_otherFore.IsEmpty;
    private bool ShouldSerializeHeaderForeColor() => !_headerFore.IsEmpty;
    private void ResetSelectedBackColor() => SelectedBackColor = Color.Empty;
    private void ResetSelectedForeColor() => SelectedForeColor = Color.Empty;
    private void ResetRangeBackColor() => RangeBackColor = Color.Empty;
    private void ResetTodayBorderColor() => TodayBorderColor = Color.Empty;
    private void ResetWeekendForeColor() => WeekendForeColor = Color.Empty;
    private void ResetOtherMonthForeColor() => OtherMonthForeColor = Color.Empty;
    private void ResetHeaderForeColor() => HeaderForeColor = Color.Empty;

    #endregion

    #region Date math

    private DayOfWeek FirstDow => _firstDay == Day.Default
        ? CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek
        : (DayOfWeek)(((int)_firstDay + 1) % 7); // Day.Monday = 0

    private DateTime GridStart
    {
        get
        {
            int offset = ((int)_display.DayOfWeek - (int)FirstDow + 7) % 7;
            return _display.AddDays(-offset);
        }
    }

    private bool InRange(DateTime d) => d >= _min && d <= _max;

    private void EnsureDisplayed(DateTime d)
    {
        var m = new DateTime(d.Year, d.Month, 1);
        if (m != _display)
        {
            _display = m;
            DisplayMonthChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    #endregion

    #region Layout

    private int WeekColW => _weekNumbers && _view == CalendarView.Month ? S(28) : 0;

    private void LayoutParts()
    {
        int pad = S(8);
        int head = S(36);
        _prevRect = new Rectangle(Width - pad - S(64), pad, S(30), head - S(4));
        _nextRect = new Rectangle(Width - pad - S(32), pad, S(30), head - S(4));
        _titleRect = new Rectangle(pad, pad, _prevRect.Left - pad * 2, head - S(4));
        int footer = _todayButton ? S(34) : 0;
        _todayRect = _todayButton ? new Rectangle(pad, Height - footer, Width - pad * 2, footer - S(6)) : Rectangle.Empty;
        _gridRect = Rectangle.FromLTRB(pad + WeekColW, pad + head, Width - pad, Height - footer - S(4));
    }

    private (int cols, int rows) GridShape => _view == CalendarView.Month ? (7, 7) : (4, 3);

    private Rectangle CellRect(int index)
    {
        var (cols, rows) = GridShape;
        float cw = _gridRect.Width / (float)cols;
        float ch = _gridRect.Height / (float)rows;
        int col = index % cols;
        int row = index / cols;
        return Rectangle.Round(new RectangleF(_gridRect.Left + col * cw, _gridRect.Top + row * ch, cw, ch));
    }

    #endregion

    #region Paint

    protected override void PaintControl(PaintEventArgs e)
    {
        LayoutParts();
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(t.Surface))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        var headFore = _headerFore.Or(t.Text);
        string title = _view switch
        {
            CalendarView.Month => _display.ToString("MMMM yyyy", CultureInfo.CurrentCulture),
            CalendarView.Year => _display.Year.ToString(CultureInfo.CurrentCulture),
            _ => $"{_display.Year / 10 * 10} – {_display.Year / 10 * 10 + 9}",
        };
        if (_hotTitle && _view != CalendarView.Decade)
        {
            Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 20), _titleRect, S(4f), CornerShape);
        }

        using (var tf = new Font(Font.FontFamily, Font.Size * 1.15f, FontStyle.Bold))
        {
            TextRenderer.DrawText(
                g,
                title,
                tf,
                Rectangle.Inflate(_titleRect, -S(6), 0),
                headFore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }

        foreach (var (r, hot, dir) in new[] { (_prevRect, _hotPrev, ArrowDirection.Up), (_nextRect, _hotNext, ArrowDirection.Down) })
        {
            if (hot)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 20), r, S(4f), CornerShape);
            }

            Painter.Chevron(g, headFore, r, S(9f), dir, S(1.5f));
        }

        if (_view == CalendarView.Month)
        {
            PaintMonth(g);
        }
        else
        {
            PaintYearOrDecade(g);
        }

        if (_todayButton)
        {
            if (_hotToday)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 20), _todayRect, S(4f), CornerShape);
            }

            TextRenderer.DrawText(
                g,
                "Today: " + DateTime.Today.ToString("D", CultureInfo.CurrentCulture),
                Font,
                _todayRect,
                t.Accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private void PaintMonth(Graphics g)
    {
        var t = Theme;
        var dfi = CultureInfo.CurrentCulture.DateTimeFormat;
        var start = GridStart;
        var selBack = _selBack.Or(t.Accent);
        var selFore = _selFore.Or(t.AccentText);
        var rangeBack = _rangeBack.Or(ColorUtil.WithAlpha(t.Accent, 45));
        var weekend = _weekendFore.Or(ColorUtil.Blend(t.Text, t.Danger, 0.45f));
        var other = _otherFore.Or(t.TextDisabled);
        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
        using var bold = new Font(Font, FontStyle.Bold);

        for (int c = 0; c < 7; c++)
        {
            var dow = (DayOfWeek)(((int)FirstDow + c) % 7);
            var r = CellRect(c);
            TextRenderer.DrawText(g, dfi.GetShortestDayName(dow), Font, r, t.TextMuted, flags);
        }

        var cal = CultureInfo.CurrentCulture.Calendar;
        for (int i = 0; i < 42; i++)
        {
            var day = start.AddDays(i);
            var r = CellRect(i + 7);
            if (_weekNumbers && i % 7 == 0)
            {
                int wk = cal.GetWeekOfYear(day.AddDays(3), dfi.CalendarWeekRule, FirstDow);
                TextRenderer.DrawText(
                    g,
                    wk.ToString(CultureInfo.CurrentCulture),
                    Font,
                    new Rectangle(_gridRect.Left - WeekColW, r.Top, WeekColW, r.Height),
                    ColorUtil.WithAlpha(t.TextMuted, 150),
                    flags);
            }

            var fmt = new CalendarDayFormattingEventArgs(day)
            {
                Bold = _highlighted.Contains(day),
                Disabled = !InRange(day)
            };
            DayFormatting?.Invoke(this, fmt);

            var cell = Rectangle.Inflate(r, -S(2), -S(2));
            int s = Math.Min(cell.Width, cell.Height);
            var dot = new Rectangle(cell.Left + (cell.Width - s) / 2, cell.Top + (cell.Height - s) / 2, s, s);
            bool selected = _selStart.HasValue && day >= _selStart && day <= (_selEnd ?? _selStart);
            bool endpoint = selected && (day == _selStart || day == (_selEnd ?? _selStart));
            if (selected && !endpoint)
            {
                using (var rb = new SolidBrush(rangeBack))
                {
                    g.FillRectangle(rb, r.Left, dot.Top, r.Width, dot.Height);
                }
            }

            if (!fmt.BackColor.IsEmpty)
            {
                Painter.FillShape(g, fmt.BackColor, dot, s / 2f, CornerShape);
            }

            if (i + 7 == _hotCell && !endpoint && !fmt.Disabled)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 25), dot, s / 2f, CornerShape);
            }

            if (endpoint)
            {
                Painter.FillShape(g, selBack, dot, s / 2f, CornerShape);
            }

            if (day == DateTime.Today && !endpoint)
            {
                Painter.DrawShape(g, _todayBorder.Or(t.Accent), S(1.5f), dot, s / 2f, CornerShape);
            }

            if (Focused && day == _focusDay && !endpoint)
            {
                Painter.DrawShape(g, ColorUtil.WithAlpha(t.Accent, 140), S(1f), Rectangle.Inflate(dot, -S(2), -S(2)), s / 2f, CornerShape);
            }

            Color fore = endpoint ? selFore
                : fmt.Disabled ? ColorUtil.WithAlpha(t.TextDisabled, 120)
                : !fmt.ForeColor.IsEmpty ? fmt.ForeColor
                : day.Month != _display.Month ? other
                : _weekends && day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? weekend
                : t.Text;
            TextRenderer.DrawText(g, day.Day.ToString(CultureInfo.CurrentCulture), fmt.Bold ? bold : Font, dot, fore, flags);
            if (fmt.Bold)
            {
                Painter.FillShape(
                    g,
                    endpoint ? selFore : t.Accent,
                    new RectangleF(dot.Left + dot.Width / 2f - S(2f), dot.Bottom - S(6f), S(4f), S(4f)),
                    S(2f),
                    CornerShape);
            }
        }
    }

    private void PaintYearOrDecade(Graphics g)
    {
        var t = Theme;
        int decade = _display.Year / 10 * 10;
        for (int i = 0; i < 12; i++)
        {
            var r = Rectangle.Inflate(CellRect(i), -S(4), -S(6));
            string text;
            bool current;
            bool selected;
            bool outside = false;
            if (_view == CalendarView.Year)
            {
                text = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(i + 1);
                current = DateTime.Today.Year == _display.Year && DateTime.Today.Month == i + 1;
                selected = _selStart is { } d && d.Year == _display.Year && d.Month == i + 1;
            }
            else
            {
                int y = decade - 1 + i;
                text = y.ToString(CultureInfo.CurrentCulture);
                current = DateTime.Today.Year == y;
                selected = _selStart?.Year == y;
                outside = i == 0 || i == 11;
            }

            if (selected)
            {
                Painter.FillShape(g, _selBack.Or(t.Accent), r, S(6f), CornerShape);
            }
            else if (i == _hotCell)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 25), r, S(6f), CornerShape);
            }

            if (current && !selected)
            {
                Painter.DrawShape(g, _todayBorder.Or(t.Accent), S(1.5f), r, S(6f), CornerShape);
            }

            TextRenderer.DrawText(
                g,
                text,
                Font,
                r,
                selected ? _selFore.Or(t.AccentText) : outside ? t.TextDisabled : t.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    #endregion

    #region Input

    private int HitCell(Point p)
    {
        if (!_gridRect.Contains(p))
        {
            return -1;
        }

        var (cols, rows) = GridShape;
        int col = (int)((p.X - _gridRect.Left) / (_gridRect.Width / (float)cols));
        int row = (int)((p.Y - _gridRect.Top) / (_gridRect.Height / (float)rows));
        int idx = row * cols + col;
        return _view == CalendarView.Month && idx < 7 ? -1 : idx;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        LayoutParts();
        int hc = HitCell(e.Location);
        bool hp = _prevRect.Contains(e.Location);
        bool hn = _nextRect.Contains(e.Location);
        bool ht = _titleRect.Contains(e.Location);
        bool htd = _todayRect.Contains(e.Location);
        if (hc != _hotCell || hp != _hotPrev || hn != _hotNext || ht != _hotTitle || htd != _hotToday)
        {
            _hotCell = hc;
            _hotPrev = hp;
            _hotNext = hn;
            _hotTitle = ht;
            _hotToday = htd;
            Cursor = hp || hn || (ht && _view != CalendarView.Decade) || htd || hc >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hotCell = -1;
        _hotPrev = _hotNext = _hotTitle = _hotToday = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        Focus();
        LayoutParts();
        if (_prevRect.Contains(e.Location))
        {
            Step(-1);
            return;
        }

        if (_nextRect.Contains(e.Location))
        {
            Step(1);
            return;
        }

        if (_titleRect.Contains(e.Location))
        {
            if (_view != CalendarView.Decade)
            {
                _view++;
                Invalidate();
            }

            return;
        }

        if (_todayRect.Contains(e.Location))
        {
            Pick(DateTime.Today);
            return;
        }

        int cell = HitCell(e.Location);
        if (cell < 0)
        {
            return;
        }

        switch (_view)
        {
            case CalendarView.Month:
                var day = GridStart.AddDays(cell - 7);
                if (InRange(day))
                {
                    Pick(day, ModifierKeys.HasFlag(Keys.Shift));
                }

                break;
            case CalendarView.Year:
                DisplayMonth = new DateTime(_display.Year, cell + 1, 1);
                _view = CalendarView.Month;
                break;
            default:
                int year = _display.Year / 10 * 10 - 1 + cell;
                if (year is >= 1 and <= 9999)
                {
                    DisplayMonth = new DateTime(year, _display.Month, 1);
                }

                _view = CalendarView.Year;
                break;
        }

        Invalidate();
    }

    private void Step(int dir)
    {
        try
        {
            DisplayMonth = _view switch
            {
                CalendarView.Month => _display.AddMonths(dir),
                CalendarView.Year => _display.AddYears(dir),
                _ => _display.AddYears(10 * dir),
            };
        }
        catch (ArgumentOutOfRangeException)
        {
        }
    }

    private bool _rangeAnchorSet;

    /// <summary>
    /// Selects a day as if the user clicked it.
    /// </summary>
    public void Pick(DateTime day, bool extend = false)
    {
        day = day.Date;
        if (!InRange(day) || _mode == CalendarSelectionMode.None)
        {
            _focusDay = day;
            EnsureDisplayed(day);
            Invalidate();
            return;
        }

        if (_mode == CalendarSelectionMode.Range)
        {
            if (extend && _selStart.HasValue)
            {
                SetSelection(_selStart, day);
            }
            else if (_rangeAnchorSet && _selStart.HasValue && _selEnd == _selStart)
            {
                SetSelection(_selStart, day);
                _rangeAnchorSet = false;
            }
            else
            {
                SetSelection(day, day);
                _rangeAnchorSet = true;
            }
        }
        else
        {
            SetSelection(day, day);
        }

        _focusDay = day;
        EnsureDisplayed(day);
        Invalidate();
        DateClicked?.Invoke(this, day);
    }

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Left
            or Keys.Right
            or Keys.Up
            or Keys.Down
            or Keys.Home
            or Keys.End
            or Keys.PageUp
            or Keys.PageDown
            or Keys.Enter
            || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_view != CalendarView.Month)
        {
            if (e.KeyCode == Keys.Escape)
            {
                return;
            }

            int delta = e.KeyCode switch
            {
                Keys.Left => -1,
                Keys.Right => 1,
                Keys.Up => -4,
                Keys.Down => 4,
                _ => 0
            };
            if (delta != 0)
            {
                _display = _view == CalendarView.Year ? _display.AddMonths(delta) : _display.AddYears(delta);
                Invalidate();
                e.Handled = true;
            }

            if (e.KeyCode == Keys.Enter)
            {
                _view--;
                Invalidate();
                e.Handled = true;
            }

            return;
        }

        var d = _focusDay;
        DateTime? next = e.KeyCode switch
        {
            Keys.Left => d.AddDays(-1),
            Keys.Right => d.AddDays(1),
            Keys.Up => d.AddDays(-7),
            Keys.Down => d.AddDays(7),
            Keys.PageUp => e.Control ? d.AddYears(-1) : d.AddMonths(-1),
            Keys.PageDown => e.Control ? d.AddYears(1) : d.AddMonths(1),
            Keys.Home => new DateTime(d.Year, d.Month, 1),
            Keys.End => new DateTime(d.Year, d.Month, DateTime.DaysInMonth(d.Year, d.Month)),
            _ => null,
        };
        if (next is { } n)
        {
            _focusDay = n;
            EnsureDisplayed(n);
            if (e.Shift && _mode == CalendarSelectionMode.Range)
            {
                Pick(n, extend: true);
            }

            Invalidate();
            e.Handled = true;
        }
        else if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            Pick(_focusDay, e.Shift);
            e.Handled = true;
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Step(e.Delta > 0 ? -1 : 1);
    }

    #endregion
}
