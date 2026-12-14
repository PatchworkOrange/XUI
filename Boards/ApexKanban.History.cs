using System.ComponentModel;
using System.Globalization;
using System.Xml.Linq;

namespace XUI.Boards;

public partial class XKanban
{
    #region Move history

    private readonly List<KanbanMove> _history = [];

    private bool _recordHistory = true;
    private int _historyLimit = 5000;
    private string _user = "";

    /// <summary>
    /// Raised when a move is recorded (or the history is cleared, loaded or changed by undo).
    /// </summary>
    public event EventHandler? HistoryChanged;

    /// <summary>
    /// Every recorded move, oldest first.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<KanbanMove> History => _history;

    [Category("Behavior"), DefaultValue(true), Description("Record every card move (who, when, from where to where).")]
    public bool RecordHistory
    {
        get => _recordHistory;
        set => _recordHistory = value;
    }

    [Category("Behavior"), DefaultValue(5000), Description("Oldest moves are dropped beyond this many.")]
    public int HistoryLimit
    {
        get => _historyLimit;
        set
        {
            _historyLimit = Math.Max(0, value);
            TrimHistory();
        }
    }

    /// <summary>
    /// Who is making the moves (written into the history); empty = Environment.UserName.
    /// </summary>
    [Category("Behavior"), DefaultValue(""), Description("Who is making the moves (written into the history); empty uses the Windows user name.")]
    public string CurrentUser
    {
        get => _user;
        set => _user = value ?? "";
    }

    /// <summary>
    /// The clock moves and card ages use (tests and demos can supply their own).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<DateTime> Clock { get; set; } = () => DateTime.Now;

    private void Record(KanbanCard card, string fromCol, string fromLane)
    {
        if (!_recordHistory || card.ColumnKey == fromCol && card.SwimlaneKey == fromLane)
        {
            return;
        }

        _history.Add(new KanbanMove(
            card,
            fromCol,
            card.ColumnKey,
            fromLane,
            card.SwimlaneKey,
            Clock(),
            _user.Length > 0 ? _user : Environment.UserName));
        TrimHistory();
    }

    private void TrimHistory()
    {
        if (_history.Count > _historyLimit)
        {
            _history.RemoveRange(0, _history.Count - _historyLimit);
        }
    }

    /// <summary>
    /// Adds a move to the history yourself (importing from another system).
    /// </summary>
    public void AddHistory(KanbanMove move)
    {
        _history.Add(move);
        _history.Sort((a, b) => a.Time.CompareTo(b.Time));
        TrimHistory();
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ClearHistory()
    {
        _history.Clear();
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// The moves of one card, oldest first.
    /// </summary>
    public IReadOnlyList<KanbanMove> GetHistory(KanbanCard card) => [.. _history.Where(m => m.Card == card)];

    /// <summary>
    /// When the card entered its current column (its last move into it, else its creation).
    /// </summary>
    public DateTime GetEnteredColumn(KanbanCard card) =>
        _history.LastOrDefault(m => m.Card == card && m.ChangedColumn && m.ToColumn == card.ColumnKey)?.Time ?? card.Created;

    public TimeSpan GetTimeInCurrentColumn(KanbanCard card, DateTime? now = null) => (now ?? Clock()) - GetEnteredColumn(card);

    /// <summary>
    /// Total time the card has spent in each column it visited, in the order first visited (its current column runs
    /// until now).
    /// </summary>
    public IReadOnlyList<(string Column, TimeSpan Time)> GetTimeInColumns(KanbanCard card, DateTime? now = null)
    {
        var at = now ?? Clock();
        var moves = _history.Where(m => m.Card == card && m.ChangedColumn).OrderBy(m => m.Time).ToList();
        var order = new List<string>();
        var totals = new Dictionary<string, TimeSpan>();
        void Add(string col, TimeSpan t)
        {
            if (!totals.ContainsKey(col))
            {
                order.Add(col);
                totals[col] = TimeSpan.Zero;
            }

            totals[col] += t < TimeSpan.Zero ? TimeSpan.Zero : t;
        }

        string current = moves.Count > 0 ? moves[0].FromColumn : card.ColumnKey;
        var since = card.Created;
        foreach (var m in moves)
        {
            Add(current, m.Time - since);
            current = m.ToColumn;
            since = m.Time;
        }

        Add(current, at - since);
        return [.. order.Select(c => (c, totals[c]))];
    }

    /// <summary>
    /// Lead time: from creation until the card first reached a column with <see cref="KanbanColumn.MarksComplete"/>
    /// (null when it never has).
    /// </summary>
    public TimeSpan? GetLeadTime(KanbanCard card)
    {
        var done = _history.FirstOrDefault(m => m.Card == card && m.ChangedColumn && FindColumn(m.ToColumn)?.MarksComplete == true);
        return done == null ? null : done.Time - card.Created;
    }

    /// <summary>
    /// The history as XML (cards referenced by their position in <see cref="Cards"/> and title).
    /// </summary>
    public string ExportHistoryXml()
    {
        var inv = CultureInfo.InvariantCulture;
        return new XElement("History", _history.Where(m => Cards.Contains(m.Card)).Select(m => new XElement("Move",
            new XAttribute("card", Cards.IndexOf(m.Card)), new XAttribute("title", m.Card.Title),
            new XAttribute("from", m.FromColumn), new XAttribute("to", m.ToColumn),
            m.FromSwimlane != m.ToSwimlane ? new XAttribute("fromLane", m.FromSwimlane) : null,
            m.FromSwimlane != m.ToSwimlane ? new XAttribute("toLane", m.ToSwimlane) : null,
            new XAttribute("time", m.Time.ToString("o", inv)), new XAttribute("user", m.User)))).ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>
    /// Loads history saved by <see cref="ExportHistoryXml"/> (moves of cards that no longer exist are skipped).
    /// </summary>
    public void ImportHistoryXml(string xml)
    {
        _history.Clear();
        foreach (var e in XElement.Parse(xml).Elements("Move"))
        {
            int i = int.TryParse((string?)e.Attribute("card"), out int v) ? v : -1;
            string title = (string?)e.Attribute("title") ?? "";
            var card = i >= 0 && i < Cards.Count && Cards[i].Title == title ? Cards[i] : Cards.FirstOrDefault(c => c.Title == title);
            if (card == null
                || !DateTime.TryParse(
                    (string?)e.Attribute("time"),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out var time))
            {
                continue;
            }

            string lane = card.SwimlaneKey;
            _history.Add(new KanbanMove(
                card,
                (string?)e.Attribute("from") ?? "",
                (string?)e.Attribute("to") ?? "",
                (string?)e.Attribute("fromLane") ?? lane,
                (string?)e.Attribute("toLane") ?? lane,
                time,
                (string?)e.Attribute("user") ?? ""));
        }

        _history.Sort((a, b) => a.Time.CompareTo(b.Time));
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    #endregion
}
