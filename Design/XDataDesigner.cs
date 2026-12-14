using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using System.Xml;

namespace XUI.Design;

public abstract partial class XDataDesigner : XSmartTagDesigner
{
    protected abstract string DataProperty
 { get; }

    protected abstract string EditVerb
 { get; }

    protected abstract string FileFilter
 { get; }

    private string Current => (TypeDescriptor.GetProperties(Component)[DataProperty]?.GetValue(Component) as string) ?? "";

    public override DesignerVerbCollection Verbs => new DesignerVerbCollection(new DesignerVerb[2]
    {
        new DesignerVerb(EditVerb, (object? _, EventArgs _) =>
        {
            Edit();
        }),
        new DesignerVerb("Load from file…", (object? _, EventArgs _) =>
        {
            Load();
        })
    });

    public override DesignerActionListCollection ActionLists => DesignerHelpers.Merge(base.ActionLists, new DataList(Component, this));

    protected abstract (Control Editor, Func<string> Read, string Hint) CreateEditor(string currentData);

    protected abstract string ImportFile(string path);

    private void SetData(string value)
    {
        TypeDescriptor.GetProperties(Component)[DataProperty].SetValue(Component, value);
    }

    internal void Edit()
    {
        var (editor, func, hint) = CreateEditor(Current);
        using DesignDataForm form = new DesignDataForm(EditVerb.TrimEnd(new char[2] { '…', '.' }), editor, hint);
        if (DesignDataForm.Run(Component.Site, form))
        {
            Change(func());
        }
    }

    internal void Load()
    {
        using OpenFileDialog openFileDialog = new OpenFileDialog
        {
            Filter = FileFilter
        };
        if (openFileDialog.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        try
        {
            Change(ImportFile(openFileDialog.FileName));
        }
        catch (Exception ex) when (ex is FormatException || ex is IOException || ex is XmlException)
        {
            if (GetService(typeof(IUIService)) is IUIService iUIService)
            {
                iUIService.ShowError(ex, "That file couldn't be loaded.");
            }
        }
    }

    internal void Clear()
    {
        Change("");
    }

    private void Change(string data)
    {
        using DesignerTransaction designerTransaction = ((GetService(typeof(IDesignerHost)) is IDesignerHost designerHost)
            ? designerHost.CreateTransaction(EditVerb.TrimEnd('…'))
            : null);
        SetData(data);
        designerTransaction?.Commit();
        Control?.Invalidate();
    }
}
