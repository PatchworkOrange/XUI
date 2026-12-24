using System.ComponentModel;
using System.Globalization;
using System.Xml.Linq;

namespace XUI.Boards;

public partial class XKanban
{
    private string _cardData = "";

    /// <summary>
    /// Cards designed in Visual Studio (smart tag: Edit cards…), as XML. Setting it replaces the cards.
    /// </summary>
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Advanced), Localizable(true), DefaultValue("")]
    public string CardData
    {
        get => _cardData;
        set
        {
            _cardData = value ?? "";
            Cards.Clear();
            if (_cardData.Length > 0)
            {
                Cards.AddRange(ImportCardsXml(_cardData));
            }
        }
    }

    /// <summary>
    /// The cards as XML (what <see cref="CardData"/> takes).
    /// </summary>
    public string ExportCardsXml() => new XElement("Cards", Cards.Select(c => new XElement("Card",
        new XAttribute("title", c.Title), new XAttribute("column", c.ColumnKey),
        c.Id != null ? new XAttribute("id", Convert.ToString(c.Id, CultureInfo.InvariantCulture) ?? "") : null,
        new XAttribute("created", c.Created.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture)),
        c.Fields.Count > 0
            ? new XAttribute(
                "fields",
                string.Join(";", c.Fields.Select(f => f.Key + "=" + Convert.ToString(f.Value, CultureInfo.InvariantCulture))))
            : null,
        c.SwimlaneKey.Length > 0 ? new XAttribute("lane", c.SwimlaneKey) : null,
        c.Assignee.Length > 0 ? new XAttribute("assignee", c.Assignee) : null,
        c.DueDate is DateTime d ? new XAttribute("due", d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) : null,
        c.Priority != KanbanPriority.None ? new XAttribute("priority", c.Priority) : null,
        c.Tags.Length > 0 ? new XAttribute("tags", string.Join(",", c.Tags)) : null,
        c.ColorSlot >= 0 ? new XAttribute("color", c.ColorSlot) : null,
        c.ChecklistTotal > 0 ? new XAttribute("done", c.ChecklistDone) : null,
        c.ChecklistTotal > 0 ? new XAttribute("total", c.ChecklistTotal) : null,
        c.Comments > 0 ? new XAttribute("comments", c.Comments) : null,
        c.Description.Length > 0 ? c.Description : null))).ToString(SaveOptions.DisableFormatting);

    public static List<KanbanCard> ImportCardsXml(string xml)
    {
        var list = new List<KanbanCard>();
        foreach (var e in XElement.Parse(xml).Elements("Card"))
        {
            int I(string n) => int.TryParse((string?)e.Attribute(n), out int v) ? v : 0;
            list.Add(new KanbanCard(
                (string?)e.Attribute("title") ?? "",
                (string?)e.Attribute("column") ?? "",
                (string?)e.Attribute("lane") ?? "")
            {
                Assignee = (string?)e.Attribute("assignee") ?? "",
                DueDate = DateTime.TryParse((string?)e.Attribute("due"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                    ? d
                    : null,
                Priority = Enum.TryParse<KanbanPriority>((string?)e.Attribute("priority"), out var p) ? p : KanbanPriority.None,
                Tags = ((string?)e.Attribute("tags") ?? "").Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                ColorSlot = e.Attribute("color") != null ? I("color") : -1,
                ChecklistTotal = I("total"),
                ChecklistDone = I("done"),
                Comments = I("comments"),
                Description = e.Value,
                Id = (string?)e.Attribute("id"),
                Created = DateTime.TryParse((string?)e.Attribute("created"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var cr)
                    ? cr
                    : DateTime.Now,
            });
            foreach (var kv in ((string?)e.Attribute("fields") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                if (kv.Split('=', 2) is [var k, var v])
                {
                    list[^1].SetFieldSilently(k, v);
                }
            }
        }

        return list;
    }
}
