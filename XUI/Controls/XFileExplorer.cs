using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using XUI.Forms;
using XUI.Navigation;

namespace XUI.Controls;

/// <summary>
/// Advanced file explorer: drive/folder tree, sortable details list, address bar with
/// history (back/forward/up), recursive name search, image/text preview pane, and
/// new/rename/delete (recycle bin)/properties file operations with context menu.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[XUI.Design.SmartTag(nameof(CurrentPath), nameof(ShowHiddenFiles))]
[Description("Advanced file explorer with tree, address bar, search and preview pane.")]
public partial class XFileExplorer : XPanel
{
    private static readonly HashSet<string> ImageExts = new(StringComparer.OrdinalIgnoreCase)
        { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".ico", ".webp", ".tif", ".tiff" };

    private static readonly HashSet<string> TextExts = new(StringComparer.OrdinalIgnoreCase)
        {
            ".txt",
            ".md",
            ".log",
            ".ini",
            ".cfg",
            ".config",
            ".json",
            ".xml",
            ".cs",
            ".vb",
            ".py",
            ".js",
            ".ts",
            ".html",
            ".htm",
            ".css",
            ".csv",
            ".reg",
            ".bat",
            ".ps1" };

    private readonly XNativeTreeView _tree = new() { Dock = DockStyle.Fill };
    private readonly XSystemListView _list = new() { Dock = DockStyle.Fill };

    private readonly XTextBox _addressBox = new()
    {
        Dock = DockStyle.Fill,
        PlaceholderText = "Path…"
    };

    private readonly XTextBox _searchBox = new()
    {
        Dock = DockStyle.Fill,
        PlaceholderText = "Search names here…"
    };

    private readonly XPanel _previewPanel = new()
    {
        Dock = DockStyle.Right,
        Width = 240,
        Padding = new Padding(8)
    };

    private readonly XPictureBox _previewImage = new()
    {
        Dock = DockStyle.Top,
        Height = 170,
        SizeMode = PictureBoxSizeMode.Zoom
    };

    private readonly XTextBox _previewText = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        Font = new Font("Consolas", 9.75f)
    };

    private readonly ContextMenuStrip _itemMenu = new();
    private readonly Stack<string> _backStack = [];
    private readonly Stack<string> _forwardStack = [];
    private List<EntryRow> _rows = [];
    private string _currentPath = string.Empty;
    private bool _showHidden;
    private bool _searchMode;
    private int _sortColumn = -1;
    private bool _sortAscending = true;

    public event EventHandler? CurrentPathChanged;
    public event EventHandler<string?>? SelectionChanged;

    [Category("Behavior"), DefaultValue(false), Description("Show hidden files and folders in listings.")]
    public bool ShowHiddenFiles
    {
        get => _showHidden;
        set
        {
            if (_showHidden == value)
            {
                return;
            }

            _showHidden = value;
            if (_currentPath.Length > 0 && !DesignEnvironment.IsDesignMode(this))
            {
                LoadFolder(_currentPath);
            }
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string CurrentPath
    {
        get => _currentPath;
        set => NavigateTo(value, pushHistory: true);
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string StatusText { get; private set; } = string.Empty;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<string> SelectedPaths =>
        _list.SelectedItems.Cast<ListViewItem>().Select(i => i.Tag as string ?? "").Where(p => p.Length > 0).ToList();

    public XFileExplorer()
    {
        Padding = Padding.Empty;
        BorderWidth = 0;
        CornerRadius = 0;

        // ---- toolbar: navigation + address + search
        var toolbar = new XPanel
        {
            Dock = DockStyle.Top,
            Height = 84,
            Padding = new Padding(6),
            BorderWidth = 0,
            CornerRadius = 0
        };
        var navRow = new XFlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 32,
            WrapContents = false,
            BackColor = Color.Transparent
        };
        var back = new XButton
        {
            Text = "◀ Back",
            Size = new Size(84, 28)
        };
        back.Click += Back_Click;
        var forward = new XButton
        {
            Text = "Forward ▶",
            Size = new Size(96, 28)
        };
        forward.Click += Forward_Click;
        var up = new XButton
        {
            Text = "▲ Up",
            Size = new Size(70, 28)
        };
        up.Click += Up_Click;
        var go = new XButton
        {
            Text = "Go",
            Size = new Size(56, 28)
        };
        go.Click += Go_Click;
        var refresh = new XButton
        {
            Text = "Refresh",
            Size = new Size(80, 28)
        };
        refresh.Click += Refresh_Click;
        var hiddenBtn = new XButton
        {
            Text = "Hidden: Off",
            Size = new Size(100, 28)
        };
        hiddenBtn.Click += (_, _) =>
        {
            ShowHiddenFiles = !ShowHiddenFiles;
            hiddenBtn.Text = ShowHiddenFiles ? "Hidden: On" : "Hidden: Off";
        };
        var previewBtn = new XButton
        {
            Text = "Preview",
            Size = new Size(80, 28)
        };
        previewBtn.Click += (_, _) => _previewPanel.Visible = !_previewPanel.Visible;
        navRow.Controls.AddRange([back, forward, up, go, refresh, hiddenBtn, previewBtn]);
        _addressBox.KeyDown += AddressBox_KeyDown;

        var searchRow = new XPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 4, 0, 0),
            BorderWidth = 0,
            CornerRadius = 0
        };
        var searchBtn = new XButton
        {
            Text = "Search",
            Size = new Size(80, 28),
            Dock = DockStyle.Left
        };
        searchBtn.Click += Search_Click;
        _searchBox.KeyDown += SearchBox_KeyDown;
        searchRow.Controls.AddRange([_searchBox, searchBtn]);
        toolbar.Controls.AddRange([navRow, _addressBox, searchRow]);

        // ---- body: tree | list | preview
        var body = new XPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(6),
            BorderWidth = 0,
            CornerRadius = 0
        };
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 260
        };
        split.Panel1.Controls.Add(_tree);
        split.Panel2.Controls.Add(_list);
        _previewPanel.Controls.AddRange([_previewText, _previewImage]);
        body.Controls.Add(split);
        body.Controls.Add(_previewPanel);

        Controls.Add(body);
        Controls.Add(toolbar);

        _list.Columns.Add("Name", 330);
        _list.Columns.Add("Size", 110);
        _list.Columns.Add("Type", 150);
        _list.Columns.Add("Modified", 150);
        _list.ItemActivate += List_ItemActivate;
        _list.SelectedIndexChanged += List_SelectedIndexChanged;
        _list.ColumnClick += List_ColumnClick;
        _list.ContextMenuStrip = BuildItemMenu();

        _tree.BeforeExpand += Tree_BeforeExpand;
        _tree.AfterSelect += Tree_AfterSelect;
    }

    protected override void OnCreateControl()
    {
        base.OnCreateControl();
        if (DesignEnvironment.IsDesignMode(this) || _tree.Nodes.Count != 0)
        {
            return;
        }

        BuildDriveRoots();
        if (_currentPath.Length > 0)
        {
            return;
        }

        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        NavigateTo(Directory.Exists(home) ? home : "C:\\", pushHistory: false);
    }

    // ---------------------------------------------------------------- navigation

    public void NavigateTo(string path, bool pushHistory = true)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        if (DesignEnvironment.IsDesignMode(this))
        {
            _currentPath = path;
            _addressBox.Text = path;
            return;
        }

        path = Path.GetFullPath(Environment.ExpandEnvironmentVariables(path.Trim().Trim('"')));
        if (Directory.Exists(path))
        {
            if (pushHistory && _currentPath.Length > 0 && !string.Equals(_currentPath, path, StringComparison.OrdinalIgnoreCase))
            {
                _backStack.Push(_currentPath);
                _forwardStack.Clear();
            }

            _currentPath = path;
            _searchMode = false;
            LoadFolder(path);
            SyncTreeTo(path);
            _addressBox.Text = path;
            CurrentPathChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (File.Exists(path))
        {
            OpenWithShell(path);
        }
    }

    private void LoadFolder(string path)
    {
        _rows = [];
        if (!Directory.Exists(path))
        {
            RefillList();
            return;
        }

        try
        {
            foreach (var dir in Directory.EnumerateDirectories(path).OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase))
            {
                AddEntry(dir, isFolder: true);
            }

            foreach (var file in Directory.EnumerateFiles(path).OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase))
            {
                AddEntry(file, isFolder: false);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }

        ApplySort();
        RefillList();
        UpdateStatus();
    }

    private void AddEntry(string path, bool isFolder)
    {
        var name = Path.GetFileName(path);
        if (name.Length == 0)
        {
            name = path;
        }

        FileAttributes attrs = FileAttributes.Normal;
        try
        {
            attrs = File.GetAttributes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        if (!_showHidden && attrs.HasFlag(FileAttributes.Hidden))
        {
            return;
        }

        long size = 0;
        if (!isFolder)
        {
            try
            {
                size = new FileInfo(path).Length;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        string type = isFolder ? "File folder" : TypeLabel(path);
        DateTime modified = DateTime.MinValue;
        try
        {
            modified = File.GetLastWriteTime(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        _rows.Add(new EntryRow(path, name, isFolder, size, type, modified));
    }

    private static string TypeLabel(string path)
    {
        string ext = Path.GetExtension(path);
        return ext.Length > 0 ? $"{ext.TrimStart('.').ToUpperInvariant()} file" : "File";
    }

    private void RefillList()
    {
        _list.BeginUpdate();
        try
        {
            _list.Items.Clear();
            foreach (var r in _rows)
            {
                string size = r.IsFolder ? "" : FormatSize(r.Size);
                string modified = r.Modified == DateTime.MinValue ? "" : r.Modified.ToString("yyyy-MM-dd HH:mm");
                _list.Items.Add(new ListViewItem(new[] { r.Name, size, r.Type, modified }) { Tag = r.Path });
            }
        }
        finally
        {
            _list.EndUpdate();
        }
    }

    private void ApplySort()
    {
        if (_sortColumn < 0)
        {
            return;
        }

        _rows.Sort((a, b) =>
        {
            int c = _sortColumn switch
            {
                0 => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase),
                1 => a.Size.CompareTo(b.Size),
                2 => string.Compare(a.Type, b.Type, StringComparison.OrdinalIgnoreCase),
                3 => a.Modified.CompareTo(b.Modified),
                _ => 0,
            };
            if (c == 0)
            {
                c = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            }

            return _sortAscending ? c : -c;
        });
    }

    private void UpdateStatus()
    {
        int folders = _rows.Count(r => r.IsFolder);
        int files = _rows.Count - folders;
        StatusText = _searchMode
            ? $"{_rows.Count} match(es) under {_currentPath}"
            : $"{_rows.Count} item(s): {folders} folder(s), {files} file(s)";
    }

    private void Back_Click(object? sender, EventArgs e)
    {
        if (_backStack.Count == 0)
        {
            return;
        }

        _forwardStack.Push(_currentPath);
        NavigateTo(_backStack.Pop(), pushHistory: false);
    }

    private void Forward_Click(object? sender, EventArgs e)
    {
        if (_forwardStack.Count == 0)
        {
            return;
        }

        _backStack.Push(_currentPath);
        NavigateTo(_forwardStack.Pop(), pushHistory: false);
    }

    private void Up_Click(object? sender, EventArgs e)
    {
        var parent = Directory.GetParent(_currentPath);
        if (parent != null)
        {
            NavigateTo(parent.FullName);
        }
    }

    private void Go_Click(object? sender, EventArgs e) => NavigateTo(_addressBox.Text);

    private void Refresh_Click(object? sender, EventArgs e)
    {
        if (_searchMode && _searchBox.Text.Trim().Length > 0)
        {
            RunSearch(_searchBox.Text.Trim());
        }
        else
        {
            LoadFolder(_currentPath);
        }

        SyncTreeTo(_currentPath);
    }

    private void AddressBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            NavigateTo(_addressBox.Text);
            e.Handled = true;
        }
    }

    // ---------------------------------------------------------------- tree

    private void BuildDriveRoots()
    {
        _tree.BeginUpdate();
        try
        {
            _tree.Nodes.Clear();
            foreach (var drive in DriveInfo.GetDrives())
            {
                string label = drive.IsReady && drive.VolumeLabel.Length > 0
                    ? $"{drive.VolumeLabel} ({drive.Name.TrimEnd('\\')})"
                    : drive.Name.TrimEnd('\\');
                var node = new TreeNode(label) { Tag = drive.Name };
                if (drive.IsReady)
                {
                    node.Nodes.Add(new TreeNode("…"));
                }

                _tree.Nodes.Add(node);
            }
        }
        finally
        {
            _tree.EndUpdate();
        }
    }

    private void EnsureLoaded(TreeNode node)
    {
        if (node.Nodes.Count != 1 || node.Nodes[0].Text != "…" || node.Tag is not string path)
        {
            return;
        }

        node.Nodes.Clear();
        if (!Directory.Exists(path))
        {
            return;
        }

        _tree.BeginUpdate();
        try
        {
            foreach (var dir in Directory.EnumerateDirectories(path)
                         .OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase))
            {
                if (!_showHidden)
                {
                    try
                    {
                        if (File.GetAttributes(dir).HasFlag(FileAttributes.Hidden))
                        {
                            continue;
                        }
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        continue;
                    }
                }

                var child = new TreeNode(Path.GetFileName(dir)) { Tag = dir };
                child.Nodes.Add(new TreeNode("…"));
                node.Nodes.Add(child);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }
        finally
        {
            _tree.EndUpdate();
        }
    }

    private void Tree_BeforeExpand(object? sender, TreeViewCancelEventArgs e)
    {
        if (e.Node != null)
        {
            EnsureLoaded(e.Node);
        }
    }

    private void Tree_AfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (e.Node?.Tag is string path && Directory.Exists(path) &&
            !string.Equals(path, _currentPath, StringComparison.OrdinalIgnoreCase))
        {
            NavigateTo(path);
        }
    }

    private void SyncTreeTo(string path)
    {
        string root = Path.GetPathRoot(path) ?? "C:\\";
        var node = _tree.Nodes.Cast<TreeNode>().FirstOrDefault(n =>
            n.Tag is string t && string.Equals(t, root, StringComparison.OrdinalIgnoreCase));
        if (node is null)
        {
            return;
        }

        _tree.SelectedNode = node;
        var rest = path[root.Length..].Trim('\\');
        if (rest.Length == 0)
        {
            return;
        }

        foreach (var seg in rest.Split('\\', StringSplitOptions.RemoveEmptyEntries))
        {
            EnsureLoaded(node);
            var child = node.Nodes.Cast<TreeNode>().FirstOrDefault(c =>
                string.Equals(c.Text, seg, StringComparison.OrdinalIgnoreCase));
            if (child is null)
            {
                break;
            }

            _tree.SelectedNode = child;
            node = child;
        }

        node.Expand();
    }

    // ---------------------------------------------------------------- list

    private void List_ColumnClick(object? sender, ColumnClickEventArgs e)
    {
        if (_sortColumn == e.Column)
        {
            _sortAscending = !_sortAscending;
        }
        else
        {
            _sortColumn = e.Column;
            _sortAscending = true;
        }

        ApplySort();
        RefillList();
    }

    private void List_ItemActivate(object? sender, EventArgs e)
    {
        if (_list.SelectedItems.Count == 0 || _list.SelectedItems[0].Tag is not string path)
        {
            return;
        }

        if (Directory.Exists(path))
        {
            NavigateTo(path);
        }
        else if (File.Exists(path))
        {
            OpenWithShell(path);
        }
    }

    private void List_SelectedIndexChanged(object? sender, EventArgs e)
    {
        string? path = _list.SelectedItems.Count > 0 ? _list.SelectedItems[0].Tag as string : null;
        UpdatePreview(path);
        SelectionChanged?.Invoke(this, path);
    }

    private void OpenWithShell(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            XMessageBox.Show(this, ex.Message, "File Explorer", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ---------------------------------------------------------------- preview

    private void UpdatePreview(string? path)
    {
        _previewImage.Image = null;
        _previewText.Text = "";
        if (path is null)
        {
            return;
        }

        if (Directory.Exists(path))
        {
            int files = 0;
            int dirs = 0;
            try
            {
                files = Directory.EnumerateFiles(path).Count();
                dirs = Directory.EnumerateDirectories(path).Count();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }

            _previewText.Text = $"{Path.GetFileName(path)}\\r\\n\\r\\n{dirs} folder(s), {files} file(s)\\r\\n{path}";
            return;
        }

        if (!File.Exists(path))
        {
            return;
        }

        var info = new FileInfo(path);
        string header = $"{info.Name}\\r\\n\\r\\n{FormatSize(info.Length)}\\r\\nModified {info.LastWriteTime:yyyy-MM-dd HH:mm}\\r\\n{path}";
        string ext = info.Extension;
        if (ImageExts.Contains(ext))
        {
            try
            {
                using var fs = File.OpenRead(path);
                _previewImage.Image = Image.FromStream(fs);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
            }

            _previewText.Text = header;
        }
        else if (TextExts.Contains(ext))
        {
            _previewText.Text = header + "\r\n\r\n" + ReadTextPreview(path);
        }
        else
        {
            _previewText.Text = header;
        }
    }

    private static string ReadTextPreview(string path)
    {
        try
        {
            var bytes = new byte[8192];
            using var fs = File.OpenRead(path);
            int read = fs.Read(bytes, 0, bytes.Length);
            string text = System.Text.Encoding.UTF8.GetString(bytes, 0, read);
            return read < 8192 ? text : text + "\r\n… (preview truncated)";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        >= 1L << 30 => $"{bytes / (1024.0 * 1024 * 1024):0.00} GB",
        >= 1L << 20 => $"{bytes / (1024.0 * 1024):0.0} MB",
        >= 1L << 10 => $"{bytes / 1024.0:0.0} KB",
        _ => $"{bytes} B",
    };

    // ---------------------------------------------------------------- search

    private void SearchBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            Search_Click(sender, e);
            e.Handled = true;
        }
    }

    private void Search_Click(object? sender, EventArgs e)
    {
        string q = _searchBox.Text.Trim();
        if (q.Length == 0)
        {
            return;
        }

        RunSearch(q);
    }

    private void RunSearch(string query)
    {
        Cursor = Cursors.WaitCursor;
        var results = new List<EntryRow>();
        try
        {
            var stack = new Stack<string>();
            stack.Push(_currentPath);
            int visited = 0;
            while (stack.Count > 0 && results.Count < 2000 && visited++ < 20000)
            {
                string dir = stack.Pop();
                IEnumerable<string> entries;
                try
                {
                    entries = Directory.EnumerateFileSystemEntries(dir);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    continue;
                }

                foreach (var entry in entries)
                {
                    string name = Path.GetFileName(entry);
                    bool isDir = Directory.Exists(entry);
                    if (isDir)
                    {
                        stack.Push(entry);
                    }

                    if (!name.Contains(query, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    long size = 0;
                    DateTime modified = DateTime.MinValue;
                    try
                    {
                        if (!isDir)
                        {
                            size = new FileInfo(entry).Length;
                        }

                        modified = File.GetLastWriteTime(entry);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                    }

                    results.Add(new EntryRow(entry, name, isDir, size, isDir ? "File folder" : TypeLabel(entry), modified));
                }
            }
        }
        finally
        {
            Cursor = Cursors.Default;
        }

        _searchMode = true;
        _rows = results;
        ApplySort();
        RefillList();
        UpdateStatus();
    }

    // ---------------------------------------------------------------- context menu / file ops

    private ContextMenuStrip BuildItemMenu()
    {
        void Add(string text, Action handler)
        {
            var item = new ToolStripMenuItem(text);
            item.Click += (_, _) => handler();
            _itemMenu.Items.Add(item);
        }

        Add("Open", ItemOpen);
        Add("Open terminal here", ItemTerminal);
        _itemMenu.Items.Add(new ToolStripSeparator());
        Add("Copy full path", ItemCopyPath);
        _itemMenu.Items.Add(new ToolStripSeparator());
        Add("New folder", ItemNewFolder);
        Add("New file", ItemNewFile);
        Add("Rename", ItemRename);
        Add("Delete (recycle bin)", ItemDelete);
        _itemMenu.Items.Add(new ToolStripSeparator());
        Add("Properties", ItemProperties);
        return _itemMenu;
    }

    private string? SelectedPath => _list.SelectedItems.Count > 0 ? _list.SelectedItems[0].Tag as string : null;

    private void ItemOpen()
    {
        if (SelectedPath is not { } path)
        {
            return;
        }

        if (Directory.Exists(path))
        {
            NavigateTo(path);
        }
        else
        {
            OpenWithShell(path);
        }
    }

    private void ItemTerminal()
    {
        if (SelectedPath is not { } path)
        {
            return;
        }

        string dir = Directory.Exists(path) ? path : Path.GetDirectoryName(path) ?? _currentPath;
        try
        {
            Process.Start(new ProcessStartInfo("cmd.exe")
            {
                WorkingDirectory = dir,
                UseShellExecute = true
            });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            XMessageBox.Show(this, ex.Message, "File Explorer", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ItemCopyPath()
    {
        if (SelectedPath is { } path)
        {
            Clipboard.SetText(path);
        }
    }

    private void ItemNewFolder()
    {
        string? name = Prompt("New folder", "Folder name:", "New Folder");
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.Combine(_currentPath, name.Trim()));
            RefreshCurrent();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError(ex.Message);
        }
    }

    private void ItemNewFile()
    {
        string? name = Prompt("New file", "File name:", "NewFile.txt");
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        string full = Path.Combine(_currentPath, name.Trim());
        try
        {
            if (File.Exists(full))
            {
                ShowError("A file with that name already exists.");
                return;
            }

            File.WriteAllText(full, "");
            RefreshCurrent();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError(ex.Message);
        }
    }

    private void ItemRename()
    {
        if (SelectedPath is not { } path)
        {
            return;
        }

        string current = Path.GetFileName(path);
        string? name = Prompt("Rename", "New name:", current);
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        name = name.Trim();
        if (string.Equals(name, current, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string dest = Path.Combine(Path.GetDirectoryName(path) ?? _currentPath, name);
        try
        {
            if (File.Exists(dest) || Directory.Exists(dest))
            {
                ShowError("An item with that name already exists.");
                return;
            }

            if (Directory.Exists(path))
            {
                Directory.Move(path, dest);
            }
            else
            {
                File.Move(path, dest);
            }

            RefreshCurrent();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError(ex.Message);
        }
    }

    private void ItemDelete()
    {
        if (SelectedPath is not { } path)
        {
            return;
        }

        var ans = XMessageBox.Show(this, $"Move '{Path.GetFileName(path)}' to the Recycle Bin?", "File Explorer",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (ans != DialogResult.Yes)
        {
            return;
        }

        if (!SendToRecycleBin(path))
        {
            ShowError("Could not move the item to the Recycle Bin.");
            return;
        }

        RefreshCurrent();
    }

    private void ItemProperties()
    {
        if (SelectedPath is not { } path)
        {
            return;
        }

        string lines;
        if (Directory.Exists(path))
        {
            long total = 0;
            int count = 0;
            try
            {
                foreach (var f in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                {
                    try
                    {
                        total += new FileInfo(f).Length;
                        if (++count > 200000)
                        {
                            break;
                        }
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }

            lines = $"Type: File folder\r\nContains: {count} file(s)\r\nSize: {FormatSize(total)}\r\nCreated: {Directory.GetCreationTime(path):yyyy-MM-dd HH:mm}\r\nModified: {Directory.GetLastWriteTime(path):yyyy-MM-dd HH:mm}";
        }
        else
        {
            var info = new FileInfo(path);
            lines = $"Type: {TypeLabel(path)}\r\nSize: {FormatSize(info.Length)} ({info.Length:N0} bytes)\r\nCreated: {info.CreationTime:yyyy-MM-dd HH:mm}\r\nModified: {info.LastWriteTime:yyyy-MM-dd HH:mm}\r\nAttributes: {info.Attributes}";
        }

        using var dlg = new TextInfoForm(Path.GetFileName(path), $"{path}\r\n\r\n{lines}");
        dlg.ShowDialog(this);
    }

    private void RefreshCurrent()
    {
        LoadFolder(_currentPath);
        SyncTreeTo(_currentPath);
    }

    /// <summary>
    /// Moves a file/folder to the Recycle Bin via the shell (undoable from the bin).
    /// </summary>
    private static unsafe bool SendToRecycleBin(string path)
    {
        const int FO_DELETE = 3;
        const ushort FOF_ALLOWUNDO = 0x40;

        // The shell expects a double-NUL terminated path list for the full native call.
        fixed (char* from = path + "\0\0")
        {
            if (IntPtr.Size == 4)
            {
                var op = new SHFILEOPSTRUCT32
                {
                    wFunc = FO_DELETE,
                    pFrom = (nint)from,
                    fFlags = FOF_ALLOWUNDO
                };

                return SHFileOperation(ref op) == 0 && op.fAnyOperationsAborted == 0;
            }

            var operation = new SHFILEOPSTRUCT
            {
                wFunc = FO_DELETE,
                pFrom = (nint)from,
                fFlags = FOF_ALLOWUNDO
            };

            return SHFileOperation(ref operation) == 0 && operation.fAnyOperationsAborted == 0;
        }
    }

    [LibraryImport("shell32.dll", EntryPoint = "SHFileOperationW")]
    private static partial int SHFileOperation(ref SHFILEOPSTRUCT lpFileOp);

    [LibraryImport("shell32.dll", EntryPoint = "SHFileOperationW")]
    private static partial int SHFileOperation(ref SHFILEOPSTRUCT32 lpFileOp);

    // ---------------------------------------------------------------- helpers

    private string? Prompt(string title, string prompt, string initial)
    {
        using var dlg = new TextPromptForm(title, prompt, initial);
        return dlg.ShowDialog(this) == DialogResult.OK ? dlg.Answer : null;
    }

    private void ShowError(string message) =>
        XMessageBox.Show(this, message, "File Explorer", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
