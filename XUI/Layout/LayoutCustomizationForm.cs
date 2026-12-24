using XUI.Forms;

namespace XUI.Layout;

/// <summary>
/// The floating customization panel: hidden elements and new ones to drag in, a drop zone to hide, undo, save / load, done.
/// </summary>
internal sealed partial class LayoutCustomizationForm : XForm
{
    private readonly XLayoutControl _owner = null!;

    public LayoutCustomizationForm()
    {
        InitializeComponent();
    }

    public LayoutCustomizationForm(XLayoutControl owner)
        : this()
    {
        _owner = owner;
        Font = owner.Font;
        _list.LayoutOwner = owner;
        RefreshLists();
    }

    private void UndoButton_Click(object? sender, EventArgs e)
    {
        _owner.UndoCustomization();
    }

    private void RedoButton_Click(object? sender, EventArgs e)
    {
        _owner.RedoCustomization();
    }

    private void ResetButton_Click(object? sender, EventArgs e)
    {
        _owner.PushUndo();
        _owner.ResetLayout();
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        using var d = new SaveFileDialog
        {
            Filter = "Layout|*.xml",
            FileName = "layout.xml"
        };
        if (d.ShowDialog(this) == DialogResult.OK)
        {
            File.WriteAllText(d.FileName, _owner.SaveLayout());
        }
    }

    private void LoadButton_Click(object? sender, EventArgs e)
    {
        using var d = new OpenFileDialog { Filter = "Layout|*.xml" };
        if (d.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _owner.PushUndo();
            _owner.RestoreLayout(File.ReadAllText(d.FileName));
        }
        catch (FormatException ex)
        {
            XMessageBox.Show(ex.Message, "Load layout");
        }
    }

    private void DoneButton_Click(object? sender, EventArgs e)
    {
        _owner.EndCustomization();
    }

    public void RefreshLists()
    {
        if (IsDisposed)
        {
            return;
        }

        _undo.Enabled = _owner.CanUndoCustomization;
        _redo.Enabled = _owner.CanRedoCustomization;
        _list.Invalidate();
    }
}
