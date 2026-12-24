using System.ComponentModel;

namespace XUI.Boards;

/// <summary>
/// The parts a card shows (the card template).
/// </summary>
[Flags]
public enum KanbanCardParts
{
    None = 0,
    Title = 1,
    Description = 2,
    Tags = 4,
    Priority = 8,
    DueDate = 16,
    Checklist = 32,
    Comments = 64,
    Assignee = 128,
    /// <summary>
    /// The card's Id on a small line above the title ("TOUR-12" with <see cref="XKanban.IdFormat"/>).
    /// </summary>
    Id = 256,
    /// <summary>
    /// The extra lines listed in <see cref="XKanban.CardFields"/>.
    /// </summary>
    Fields = 512,
    /// <summary>
    /// How long the card has been in its column, in the footer ("3d").
    /// </summary>
    Age = 1024,
    Default = Title | Description | Tags | Priority | DueDate | Checklist | Comments | Assignee | Fields,
    All = Default | Id | Age,
}
