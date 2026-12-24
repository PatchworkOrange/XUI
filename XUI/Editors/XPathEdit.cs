using System.ComponentModel;
using System.Diagnostics;
using XUI.Drawing;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Editors;

/// <summary>
/// File or folder path box: a browse button opens the matching dialog, typing autocompletes from the file system,
/// files and folders can be dropped on it, and a missing path is flagged.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(PathChanged)), DefaultProperty(nameof(Path))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Mode), nameof(Filter), nameof(DialogTitle), nameof(CheckPathExists), nameof(ShowOpenButton), nameof(PlaceholderText))]
[Description("File / folder path editor with browse dialog, autocomplete, drag-drop and existence check.")]
public class XPathEdit : XEditBase
{
    private PathEditMode _mode = PathEditMode.OpenFile;
    private string _filter = "All files (*.*)|*.*";
    private string _title = "";
    private string _initialDir = "";
    private string _defaultExt = "";
    private string _placeholder = "";
    private bool _checkExists = true;
    private bool _showOpen;
    private bool _showIcon = true;
    private bool _overwritePrompt = true;

    public XPathEdit()
    {
        AllowDrop = true;
        Box.AllowDrop = true;
        Box.DragEnter += (_, e) => OnDragEnter(e);
        Box.DragDrop += (_, e) => OnDragDrop(e);
        ApplyAutoComplete();
    }

    protected override Size DefaultSize => new(320, 34);
    protected override int ButtonCount => _showOpen ? 2 : 1;
    protected override int LeadingWidth => _showIcon ? S(22) : 0;

    public event EventHandler? PathChanged;

    /// <summary>
    /// Raised before the dialog opens; set Cancel to show your own UI instead.
    /// </summary>
    public event CancelEventHandler? BrowseClick;

    #region Properties

    [Category("Data"), DefaultValue(""), Description("The path.")]
    public string Path
    {
        get => Box.Text;
        set => Box.Text = value ?? "";
    }

    [Category("Behavior"), DefaultValue(PathEditMode.OpenFile)]
    public PathEditMode Mode
    {
        get => _mode;
        set
        {
            _mode = value;
            ApplyAutoComplete();
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue("All files (*.*)|*.*"), Localizable(true), Description("Dialog filter, e.g. \"Images|*.png;*.jpg|All files|*.*\".")]
    public string Filter
    {
        get => _filter;
        set => _filter = value ?? "";
    }

    [Category("Behavior"), DefaultValue(""), Localizable(true)]
    public string DialogTitle
    {
        get => _title;
        set => _title = value ?? "";
    }

    [Category("Behavior"), DefaultValue(""), Description("Folder the dialog starts in when the box is empty.")]
    public string InitialDirectory
    {
        get => _initialDir;
        set => _initialDir = value ?? "";
    }

    [Category("Behavior"), DefaultValue(""), Description("Extension added by the save dialog (without the dot).")]
    public string DefaultExtension
    {
        get => _defaultExt;
        set => _defaultExt = value ?? "";
    }

    [Category("Behavior"), DefaultValue(true), Description("Save mode: ask before overwriting.")]
    public bool OverwritePrompt
    {
        get => _overwritePrompt;
        set => _overwritePrompt = value;
    }

    [Category("Behavior"), DefaultValue(true), Description("Flag a path that doesn't exist (red icon and border). Save mode checks the folder.")]
    public bool CheckPathExists
    {
        get => _checkExists;
        set
        {
            _checkExists = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("Second button that opens the folder in Explorer.")]
    public bool ShowOpenButton
    {
        get => _showOpen;
        set
        {
            _showOpen = value;
            LayoutBox();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("File / folder icon at the left.")]
    public bool ShowIcon
    {
        get => _showIcon;
        set
        {
            _showIcon = value;
            LayoutBox();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    public string PlaceholderText
    {
        get => _placeholder;
        set
        {
            _placeholder = value ?? "";
            ((TextBox)Box).PlaceholderText = _placeholder;
        }
    }

    /// <summary>
    /// True when the path is empty or exists (for save mode: its folder exists).
    /// </summary>
    [Browsable(false)]
    public bool IsValid
    {
        get
        {
            var p = Path.Trim();
            if (p.Length == 0)
            {
                return true;
            }

            try
            {
                return _mode switch
                {
                    PathEditMode.Folder => Directory.Exists(p),
                    PathEditMode.SaveFile => System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(p)) is { } d && Directory.Exists(d),
                    _ => File.Exists(p),
                };
            }
            catch (Exception ex) when (ex is ArgumentException
                or NotSupportedException
                or PathTooLongException
                or System.Security.SecurityException)
            {
                return false;
            }
        }
    }

    #endregion

    private void ApplyAutoComplete()
    {
        if (Box is not TextBox tb)
        {
            return;
        }

        tb.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
        tb.AutoCompleteSource = _mode == PathEditMode.Folder ? AutoCompleteSource.FileSystemDirectories : AutoCompleteSource.FileSystem;
    }

    protected override void OnBoxTextChanged()
    {
        Invalidate();
        PathChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool ShowInvalid => _checkExists && !IsValid;

    protected override void PaintLeading(Graphics g, Rectangle r)
    {
        bool bad = ShowInvalid;
        string glyph = bad ? "E7BA" : _mode == PathEditMode.Folder ? "E8B7" : "E8A5";
        GlyphPainter.Draw(g, glyph, r, bad ? Theme.Danger : Enabled ? Theme.Accent : Theme.TextDisabled, S(15));
    }

    protected override void PaintOverlay(Graphics g)
    {
        if (!ShowInvalid)
        {
            return;
        }

        Painter.DrawShape(
            g,
            ColorUtil.WithAlpha(Theme.Danger, 200),
            S(1f),
            new RectangleF(0.5f, 0.5f, Width - 1, Height - 1),
            S((float)CornerRadius),
            CornerShape);
    }

    protected override void PaintButton(Graphics g, int index, Rectangle b, Color glyph, bool hot, bool pressed)
    {
        if (index == 0 && !_showOpen || index == 1)
        {
            GlyphPainter.Draw(g, _mode == PathEditMode.Folder ? "E838" : "E712", b, glyph, S(13)); // browse
        }
        else
        {
            GlyphPainter.Draw(g, "E8DA", b, glyph, S(13)); // open in Explorer
        }
    }

    protected override void OnButtonClick(int index)
    {
        if (_showOpen && index == 0)
        {
            OpenInExplorer();
        }
        else
        {
            Browse();
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData is Keys.F4 or (Keys.Alt | Keys.Down))
        {
            Browse();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>
    /// Opens the browse dialog for the current mode.
    /// </summary>
    public void Browse()
    {
        if (ReadOnly || !Enabled)
        {
            return;
        }

        var e = new CancelEventArgs();
        BrowseClick?.Invoke(this, e);
        if (e.Cancel)
        {
            return;
        }

        var current = Path.Trim();
        string? startDir = null;
        try
        {
            if (current.Length > 0)
            {
                startDir = Directory.Exists(current) ? current : System.IO.Path.GetDirectoryName(current);
            }
        }
        catch (ArgumentException)
        {
        }

        if (string.IsNullOrEmpty(startDir) || !Directory.Exists(startDir))
        {
            startDir = _initialDir.Length > 0 ? _initialDir : null;
        }

        string? chosen = null;
        switch (_mode)
        {
            case PathEditMode.Folder:
                using (var d = new FolderBrowserDialog
                {
                    Description = _title,
                    UseDescriptionForTitle = _title.Length > 0,
                    SelectedPath = startDir ?? "",
                    ShowNewFolderButton = true
                })
                {
                    if (d.ShowDialog(FindForm()) == DialogResult.OK)
                    {
                        chosen = d.SelectedPath;
                    }
                }

                break;
            case PathEditMode.SaveFile:
                using (var d = new SaveFileDialog
                {
                    Filter = _filter,
                    Title = _title,
                    InitialDirectory = startDir ?? "",
                    FileName = SafeFileName(current),
                    DefaultExt = _defaultExt,
                    AddExtension = _defaultExt.Length > 0,
                    OverwritePrompt = _overwritePrompt
                })
                {
                    if (d.ShowDialog(FindForm()) == DialogResult.OK)
                    {
                        chosen = d.FileName;
                    }
                }

                break;
            default:
                using (var d = new OpenFileDialog
                {
                    Filter = _filter,
                    Title = _title,
                    InitialDirectory = startDir ?? "",
                    FileName = SafeFileName(current),
                    CheckFileExists = true
                })
                {
                    if (d.ShowDialog(FindForm()) == DialogResult.OK)
                    {
                        chosen = d.FileName;
                    }
                }

                break;
        }

        if (chosen != null)
        {
            Path = chosen;
            Box.Focus();
            Box.SelectionStart = Box.TextLength;
        }
    }

    private static string SafeFileName(string path)
    {
        try
        {
            return path.Length == 0 || Directory.Exists(path) ? "" : System.IO.Path.GetFileName(path);
        }
        catch (ArgumentException)
        {
            return "";
        }
    }

    /// <summary>
    /// Shows the path in Explorer (selects the file, or opens the folder).
    /// </summary>
    public void OpenInExplorer()
    {
        var p = Path.Trim();
        if (p.Length == 0)
        {
            return;
        }

        try
        {
            if (File.Exists(p))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{p}\"") { UseShellExecute = true });
            }
            else if (Directory.Exists(p))
            {
                Process.Start(new ProcessStartInfo(p) { UseShellExecute = true });
            }
            else if (System.IO.Path.GetDirectoryName(p) is { } d && Directory.Exists(d))
            {
                Process.Start(new ProcessStartInfo(d) { UseShellExecute = true });
            }
        }
        catch (System.ComponentModel.Win32Exception)
        {
        }
    }

    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);
        if (!ReadOnly && e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files && Accepts(files[0]))
        {
            e.Effect = DragDropEffects.Link;
        }
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        if (!ReadOnly && e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files && Accepts(files[0]))
        {
            Path = files[0];
        }
    }

    private bool Accepts(string path) => _mode == PathEditMode.Folder
        ? Directory.Exists(path)
        : File.Exists(path) || _mode == PathEditMode.SaveFile;
}
