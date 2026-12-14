using XUI.Boards;

namespace XUI.Design;

public sealed class XKanbanDesigner : XDataDesigner
{
    protected override string DataProperty => "CardData";

    protected override string EditVerb => "Edit cards…";

    protected override string FileFilter => "Kanban cards|*.xml";

    protected override (Control, Func<string>, string) CreateEditor(string data)
    {
        XKanban xKanban = (XKanban)Control;
        XKanban ed = new XKanban
        {
            AllowAdd = true,
            AllowEdit = true,
            AllowDrag = true,
            ShowSwimlanes = xKanban.ShowSwimlanes
        };
        foreach (KanbanColumn column in xKanban.Columns)
        {
            ed.Columns.Add(new KanbanColumn(column.Key, column.Title, column.WipLimit)
            {
                ColorSlot = column.ColorSlot,
                MarksComplete = column.MarksComplete
            });
        }

        foreach (KanbanSwimlane swimlane in xKanban.Swimlanes)
        {
            ed.Swimlanes.Add(new KanbanSwimlane(swimlane.Key, swimlane.Title));
        }

        if (data.Length > 0)
        {
            ed.CardData = data;
        }

        return (ed, () => (ed.Cards.Count == 0)
            ? ""
            : ed.ExportCardsXml(), "Columns and swimlanes come from the Columns / Swimlanes properties. Use + to add cards, drag to move, double-click to edit.");
    }

    protected override string ImportFile(string path)
    {
        return File.ReadAllText(path);
    }
}
