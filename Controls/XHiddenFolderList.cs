using System.ComponentModel;
using System.Diagnostics;
using XUI.Forms;
using XUI.Navigation;

namespace XUI.Controls;

/// <summary>
/// Tracked hidden-folder manager: hides folders by setting Hidden+System attributes
/// (privacy obscurity, not encryption), persists the tracked list as editable text
/// (<c>path|yyyy-MM-ddTHH:mm:ss</c> per line), verifies on-disk state/sizes, and
/// accepts folder drag-and-drop. Critical system locations are refused.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(FilePath))]
[Description("Tracked hidden-folder list with hide/unhide, verify and text persistence.")]
public partial class XHiddenFolderList : XPanel
{
    private readonly XSystemListView _list = new() { Dock = DockStyle.Fill };

    private readonly XLabel _status = new()
    {
        Dock = DockStyle.Bottom,
        Height = 22,
        TextAlign = ContentAlignment.MiddleLeft
    };

    private readonly List<Entry> _entries = [];

    public event EventHandler? EntriesChanged;

    [Category("Behavior"), Description("Tracking file path (one folder per line). Null = in-memory only.")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? FilePath
 { get; set; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string StatusText { get; private set; } = "";

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<string> TrackedPaths => _entries.Select(e => e.Path).ToList();

    public XHiddenFolderList()
    {
        Padding = Padding.Empty;
        BorderWidth = 0;
        CornerRadius = 0;
        AllowDrop = true;

        _list.Columns.Add("Folder", 430);
        _list.Columns.Add("State", 110);
        _list.Columns.Add("Items", 70);
        _list.Columns.Add("Size", 110);
        _list.Columns.Add("Hidden since", 140);
        _list.ItemActivate += List_ItemActivate;
        _list.ContextMenuStrip = BuildItemMenu();

        var bar = new XPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(6),
            BorderWidth = 0,
            CornerRadius = 0
        };
        var hide = new XButton
        {
            Text = "Hide folder…",
            Size = new Size(104, 28),
            Dock = DockStyle.Left
        };
        hide.Click += Hide_Click;
        var unhide = new XButton
        {
            Text = "Unhide",
            Size = new Size(84, 28),
            Dock = DockStyle.Left
        };
        unhide.Click += Unhide_Click;
        var verify = new XButton
        {
            Text = "Verify",
            Size = new Size(76, 28),
            Dock = DockStyle.Left
        };
        verify.Click += Verify_Click;
        var remove = new XButton
        {
            Text = "Forget",
            Size = new Size(76, 28),
            Dock = DockStyle.Left
        };
        remove.Click += Remove_Click;
        bar.Controls.Add(remove);
        bar.Controls.Add(verify);
        bar.Controls.Add(unhide);
        bar.Controls.Add(hide);

        Controls.Add(_list);
        Controls.Add(_status);
        Controls.Add(bar);

        DragEnter += DragEnter_Handler;
        DragDrop += DragDrop_Handler;
        UpdateStatus();
    }

    // ---------------------------------------------------------------- persistence

    public void LoadFromFile(string path)
    {
        FilePath = path;
        _entries.Clear();
        if (File.Exists(path))
        {
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                {
                    continue;
                }

                int bar = line.LastIndexOf('|');
                string p = bar > 0 ? line[..bar].Trim() : line;
                DateTime since = bar > 0 && DateTime.TryParse(line[(bar + 1)..], out var dt) ? dt : DateTime.MinValue;
                if (p.Length > 0)
                {
                    _entries.Add(new Entry
                    {
                        Path = p,
                        HiddenSince = since
                    });
                }
            }
        }

        RefreshStates();
        RefreshList();
        UpdateStatus();
        EntriesChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Save()
    {
        if (FilePath == null)
        {
            return;
        }

        try
        {
            string? dir = Path.GetDirectoryName(FilePath);
            if (dir != null)
            {
                Directory.CreateDirectory(dir);
            }

            var lines = _entries.Select(e => $"{e.Path}|{e.HiddenSince.ToString("yyyy-MM-ddTHH:mm:ss")}");
            File.WriteAllLines(FilePath, lines);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetStatus($"Cannot save tracking file: {ex.Message}");
        }
    }

    // ---------------------------------------------------------------- operations

    /// <summary>
    /// Hides a folder (Hidden+System attributes) and tracks it.
    /// </summary>
    /// <exception cref="ArgumentException">Invalid path, not a folder, already tracked, or a protected system location.</exception>
    public void AddFolder(string path)
    {
        string full = Path.GetFullPath(path.Trim().Trim('"'));
        if (!Directory.Exists(full))
        {
            throw new ArgumentException($"Folder not found: {full}", nameof(path));
        }

        if (IsBlockedPath(full))
        {
            throw new ArgumentException($"Refusing to hide a protected system location: {full}", nameof(path));
        }

        if (_entries.Any(e => string.Equals(e.Path, full, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException($"Folder is already tracked: {full}", nameof(path));
        }

        var attrs = File.GetAttributes(full);
        File.SetAttributes(full, attrs | FileAttributes.Hidden | FileAttributes.System);
        _entries.Add(new Entry
        {
            Path = full,
            HiddenSince = DateTime.Now,
            State = "Hidden"
        });
        Save();
        RefreshList();
        UpdateStatus();
        EntriesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Shows a folder picker and hides the chosen folder.
    /// </summary>
    public void HideFolderDialog()
    {
        using var dlg = new FolderBrowserDialog { Description = "Select the folder to hide" };
        if (dlg.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            AddFolder(dlg.SelectedPath);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            XMessageBox.Show(this, ex.Message, "Hidden folders", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// Clears Hidden+System and stops tracking the folder (missing folders are just forgotten).
    /// </summary>
    public void Unhide(string path)
    {
        var entry = _entries.FirstOrDefault(e => string.Equals(e.Path, path, StringComparison.OrdinalIgnoreCase));
        if (entry == null)
        {
            return;
        }

        if (Directory.Exists(entry.Path))
        {
            var attrs = File.GetAttributes(entry.Path);
            File.SetAttributes(entry.Path, attrs & ~(FileAttributes.Hidden | FileAttributes.System));
        }

        _entries.Remove(entry);
        Save();
        RefreshList();
        UpdateStatus();
        EntriesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Stops tracking without touching attributes (folder stays hidden).
    /// </summary>
    public void Forget(string path)
    {
        var entry = _entries.FirstOrDefault(e => string.Equals(e.Path, path, StringComparison.OrdinalIgnoreCase));
        if (entry == null)
        {
            return;
        }

        _entries.Remove(entry);
        Save();
        RefreshList();
        UpdateStatus();
        EntriesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Recomputes state, item counts and sizes for every tracked folder (background).
    /// </summary>
    public async Task VerifyAsync()
    {
        SetStatus("Verifying folders…");
        await Task.Run(() =>
        {
            foreach (var e in _entries)
            {
                if (IsDisposed)
                {
                    return;
                }

                ComputeStats(e);
                BeginInvoke(() =>
                {
                    RefreshList();
                    UpdateStatus();
                });
            }
        }).ConfigureAwait(false);
        SetStatus(_entries.Count == 0 ? "No tracked folders" : "Verification complete");
    }

    private static void ComputeStats(Entry e)
    {
        if (!Directory.Exists(e.Path))
        {
            e.State = "Missing";
            e.Items = -1;
            e.Size = -1;
            return;
        }

        var attrs = File.GetAttributes(e.Path);
        bool hidden = attrs.HasFlag(FileAttributes.Hidden);
        e.State = hidden ? "Hidden" : "Visible";
        long items = 0;
        long size = 0;
        try
        {
            var options = new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.ReparsePoint,
            };
            foreach (string entry in Directory.EnumerateFileSystemEntries(e.Path, "*", options))
            {
                items++;
                if (!Directory.Exists(entry))
                {
                    try
                    {
                        size += new FileInfo(entry).Length;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        e.Items = items;
        e.Size = size;
    }

    private void RefreshStates()
    {
        foreach (var e in _entries)
        {
            if (!Directory.Exists(e.Path))
            {
                e.State = "Missing";
            }
            else
            {
                e.State = File.GetAttributes(e.Path).HasFlag(FileAttributes.Hidden) ? "Hidden" : "Visible";
            }
        }
    }

    private static bool IsBlockedPath(string fullPath)
    {
        string normalized = fullPath.TrimEnd('\\');
        string? root = Path.GetPathRoot(normalized);
        if (root != null && string.Equals(normalized, root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        {
            return true; // drive root
        }

        string[] protectedDirs =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.SystemDirectory,
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ];
        return protectedDirs.Any(p => p.Length > 0 &&
            string.Equals(normalized, p.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
    }

    // ---------------------------------------------------------------- UI

    private void RefreshList()
    {
        _list.BeginUpdate();
        try
        {
            _list.Items.Clear();
            foreach (var e in _entries)
            {
                _list.Items.Add(new ListViewItem(new[]
                {
                    e.Path,
                    e.State,
                    e.Items < 0 ? "—" : e.Items.ToString(),
                    e.Size < 0 ? "—" : FmtSize(e.Size),
                    e.HiddenSince == DateTime.MinValue ? "" : e.HiddenSince.ToString("yyyy-MM-dd HH:mm"),
                })
                {
                    Tag = e.Path
                });
            }
        }
        finally
        {
            _list.EndUpdate();
        }
    }

    private void UpdateStatus()
    {
        int hidden = _entries.Count(e => e.State == "Hidden");
        int missing = _entries.Count(e => e.State == "Missing");
        SetStatus(_entries.Count == 0
            ? "No tracked folders — use Hide folder… or drop folders here"
            : $"{_entries.Count} tracked: {hidden} hidden" + (missing > 0 ? $", {missing} missing" : ""));
    }

    private void SetStatus(string text)
    {
        StatusText = text;
        if (InvokeRequired)
        {
            BeginInvoke(() => _status.Text = text);
        }
        else
        {
            _status.Text = text;
        }
    }

    private static string FmtSize(long bytes) => bytes switch
    {
        >= 1L << 30 => $"{bytes / (1024.0 * 1024 * 1024):0.00} GB",
        >= 1L << 20 => $"{bytes / (1024.0 * 1024):0.0} MB",
        >= 1L << 10 => $"{bytes / 1024.0:0.0} KB",
        _ => $"{bytes} B",
    };

    private List<string> SelectedPaths() =>
        _list.SelectedItems.Cast<ListViewItem>().Select(i => i.Tag as string ?? "").Where(p => p.Length > 0).ToList();

    private ContextMenuStrip BuildItemMenu()
    {
        var menu = new ContextMenuStrip();
        var open = new ToolStripMenuItem("Open parent in Explorer");
        open.Click += (_, _) => OpenSelectedParent();
        var unhide = new ToolStripMenuItem("Unhide");
        unhide.Click += (_, _) => UnhideSelected();
        var forget = new ToolStripMenuItem("Forget (keep hidden)");
        forget.Click += (_, _) => ForgetSelected();
        menu.Items.Add(open);
        menu.Items.Add(unhide);
        menu.Items.Add(forget);
        return menu;
    }

    private void OpenSelectedParent()
    {
        var paths = SelectedPaths();
        if (paths.Count == 0)
        {
            return;
        }

        string? parent = Path.GetDirectoryName(paths[0]);
        if (parent == null || !Directory.Exists(parent))
        {
            SetStatus("Parent folder no longer exists");
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{parent}\"") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            SetStatus($"Cannot open Explorer: {ex.Message}");
        }
    }

    private void List_ItemActivate(object? sender, EventArgs e) => OpenSelectedParent();

    private void Hide_Click(object? sender, EventArgs e) => HideFolderDialog();

    private void Unhide_Click(object? sender, EventArgs e) => UnhideSelected();

    private void Remove_Click(object? sender, EventArgs e) => ForgetSelected();

    private void Verify_Click(object? sender, EventArgs e) => _ = VerifyAsync();

    private void UnhideSelected()
    {
        foreach (string p in SelectedPaths())
        {
            Unhide(p);
        }
    }

    private void ForgetSelected()
    {
        var paths = SelectedPaths();
        if (paths.Count == 0)
        {
            return;
        }

        var ans = XMessageBox.Show(this,
            "Forget the selected folder(s)? They will STAY hidden but HiddenDIR64 will no longer track them.",
            "Hidden folders", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (ans != DialogResult.Yes)
        {
            return;
        }

        foreach (string p in paths)
        {
            Forget(p);
        }
    }

    private void DragEnter_Handler(object? sender, DragEventArgs e)
    {
        e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    private void DragDrop_Handler(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is not string[] paths)
        {
            return;
        }

        foreach (string p in paths)
        {
            if (!Directory.Exists(p))
            {
                continue;
            }

            try
            {
                AddFolder(p);
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            {
                SetStatus($"Skipped {p}: {ex.Message}");
            }
        }
    }
}
