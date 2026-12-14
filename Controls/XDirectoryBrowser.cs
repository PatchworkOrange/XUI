using System.ComponentModel;
using System.DirectoryServices;
using System.Runtime.InteropServices;
using System.Text;
using XUI.Navigation;

namespace XUI.Controls;

/// <summary>
/// Read-only Active Directory / LDAP browser: RootDSE naming-context tree with lazy
/// OU/container expansion, object-class and LDAP-filter search (one-level browse or
/// subtree search), attribute viewer, and CSV export. Safe by design: no writes.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(SearchBasePath))]
[Description("Read-only LDAP/AD browser with tree, search, attributes and CSV export.")]
public partial class XDirectoryBrowser : XPanel
{
    private static readonly string[] BrowseFilter =
        ["(|(objectClass=organizationalUnit)(objectClass=container)(objectClass=domainDNS))"];

    private readonly XNativeTreeView _tree = new() { Dock = DockStyle.Fill };
    private readonly XSystemListView _entries = new() { Dock = DockStyle.Fill };
    private readonly XSystemListView _attrs = new() { Dock = DockStyle.Fill };

    private readonly XComboBox _classBox = new()
    {
        Width = 150,
        DropDownStyle = ComboBoxStyle.DropDownList
    };

    private readonly XTextBox _filterBox = new()
    {
        Dock = DockStyle.Fill,
        PlaceholderText = "LDAP filter, e.g. (&(objectClass=user)(userAccountControl:1.2.840.113556.1.4.803:=2)) — optional…"
    };

    private readonly XLabel _statusLine = new()
    {
        Dock = DockStyle.Bottom,
        Height = 22,
        TextAlign = ContentAlignment.MiddleLeft
    };

    private string _basePath = string.Empty;
    private bool _loaded;

    public event EventHandler? EntriesChanged;

    [Category("Behavior"), Description("LDAP path used as the search base (empty = domain root).")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SearchBasePath
    {
        get => _basePath;
        set => _basePath = value ?? string.Empty;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string StatusText { get; private set; } = string.Empty;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? SelectedEntryPath =>
        _entries.SelectedItems.Count > 0 ? _entries.SelectedItems[0].Tag as string : null;

    public XDirectoryBrowser()
    {
        Padding = Padding.Empty;
        BorderWidth = 0;
        CornerRadius = 0;

        var topBar = new XPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(6),
            BorderWidth = 0,
            CornerRadius = 0
        };
        foreach (string cls in new[] { "All objects", "Users", "Computers", "Groups", "Contacts", "Printers" })
        {
            _classBox.Items.Add(cls);
        }

        _classBox.SelectedIndex = 0;
        _classBox.SelectedIndexChanged += ClassBox_SelectedIndexChanged;
        var search = new XButton
        {
            Text = "Search",
            Size = new Size(76, 28),
            Dock = DockStyle.Left
        };
        search.Click += Search_Click;
        var browse = new XButton
        {
            Text = "Browse level",
            Size = new Size(104, 28),
            Dock = DockStyle.Left
        };
        browse.Click += Browse_Click;
        var export = new XButton
        {
            Text = "Export CSV…",
            Size = new Size(108, 28),
            Dock = DockStyle.Left
        };
        export.Click += Export_Click;
        var classLabel = new XLabel
        {
            Text = "Class:",
            Dock = DockStyle.Left,
            Width = 44,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _filterBox.KeyDown += FilterBox_KeyDown;
        topBar.Controls.Add(_filterBox);
        topBar.Controls.Add(export);
        topBar.Controls.Add(browse);
        topBar.Controls.Add(search);
        topBar.Controls.Add(_classBox);
        topBar.Controls.Add(classLabel);

        _entries.Columns.Add("Name", 300);
        _entries.Columns.Add("Class", 170);
        _entries.Columns.Add("Description", 360);
        _entries.SelectedIndexChanged += Entries_SelectedIndexChanged;
        _entries.ItemActivate += Entries_ItemActivate;
        _entries.ContextMenuStrip = BuildEntryMenu();

        _attrs.Columns.Add("Attribute", 220);
        _attrs.Columns.Add("Value", 420);

        var attrPanel = new XPanel
        {
            Dock = DockStyle.Bottom,
            Height = 170,
            Padding = new Padding(0),
            BorderWidth = 0,
            CornerRadius = 0
        };
        var attrTitle = new XLabel
        {
            Dock = DockStyle.Top,
            Height = 22,
            Text = "Attributes",
            TextAlign = ContentAlignment.MiddleLeft
        };
        attrPanel.Controls.Add(_attrs);
        attrPanel.Controls.Add(attrTitle);

        var rightPanel = new XPanel
        {
            Dock = DockStyle.Fill,
            Padding = Padding.Empty,
            BorderWidth = 0,
            CornerRadius = 0
        };
        rightPanel.Controls.Add(_entries);
        rightPanel.Controls.Add(attrPanel);
        rightPanel.Controls.Add(_statusLine);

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
            SplitterDistance = 300
        };
        split.Panel1.Controls.Add(_tree);
        split.Panel2.Controls.Add(rightPanel);
        body.Controls.Add(split);

        Controls.Add(body);
        Controls.Add(topBar);

        _tree.BeforeExpand += Tree_BeforeExpand;
        _tree.AfterSelect += Tree_AfterSelect;
        if (!IsInDesignModeSafe())
        {
            _ = BeginLoadAsync();
        }
    }

    private static bool IsInDesignModeSafe() => LicenseManager.UsageMode == LicenseUsageMode.Designtime;

    // ---------------------------------------------------------------- loading

    private async Task BeginLoadAsync()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        SetStatus("Connecting to directory…");
        await Task.Run(BuildRoots);
    }

    private void BuildRoots()
    {
        try
        {
            using var rootDse = new DirectoryEntry("LDAP://RootDSE");
            string? dnsHost = GetString(rootDse, "dnsHostName");
            string? domainNc = GetString(rootDse, "defaultNamingContext");
            var contexts = new List<string>();
            if (rootDse.Properties["namingContexts"] != null)
            {
                foreach (object? v in rootDse.Properties["namingContexts"])
                {
                    if (v is string s)
                    {
                        contexts.Add(s);
                    }
                }
            }

            string rootLabel = dnsHost ?? domainNc ?? "Directory";
            string? domainBase = contexts.FirstOrDefault(c =>
                c.Contains("DC=", StringComparison.OrdinalIgnoreCase) &&
                !c.StartsWith("CN=Configuration", StringComparison.OrdinalIgnoreCase) &&
                !c.StartsWith("CN=Schema", StringComparison.OrdinalIgnoreCase));

            BeginInvoke(() =>
            {
                _tree.BeginUpdate();
                try
                {
                    _tree.Nodes.Clear();
                    var rootNode = new TreeNode(rootLabel) { Tag = "LDAP://RootDSE" };
                    if (domainNc != null)
                    {
                        var domainNode = MakeContainerNode(DomainLabel(domainNc), $"LDAP://{domainNc}");
                        domainNode.ToolTipText = domainNc;
                        rootNode.Nodes.Add(domainNode);
                        _basePath = $"LDAP://{domainNc}";
                    }

                    foreach (string ctx in contexts)
                    {
                        if (string.Equals(ctx, domainNc, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        if (ctx.StartsWith("CN=Schema", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        rootNode.Nodes.Add(MakeContainerNode(ctx, $"LDAP://{ctx}"));
                    }

                    _tree.Nodes.Add(rootNode);
                    _tree.SelectedNode = domainBase != null ? rootNode.Nodes[0] : rootNode;
                    if (domainBase != null)
                    {
                        BrowseLevel(domainBase);
                    }

                    SetStatus(domainNc != null
                        ? $"Connected to {rootLabel} ({domainNc})"
                        : $"Connected to {rootLabel} — no domain naming context (not domain joined?)");
                }
                finally
                {
                    _tree.EndUpdate();
                }
            });
        }
        catch (Exception ex) when (ex is DirectoryServicesCOMException or COMException or InvalidOperationException)
        {
            BeginInvoke(() => SetStatus($"Directory unavailable: {ex.Message}"));
        }
    }

    private static string DomainLabel(string distinguishedName)
    {
        var parts = distinguishedName.Split(',')
            .Where(p => p.StartsWith("DC=", StringComparison.OrdinalIgnoreCase))
            .Select(p => p[3..]);
        string label = string.Join(".", parts);
        return label.Length > 0 ? label : distinguishedName;
    }

    private static TreeNode MakeContainerNode(string label, string ldapPath)
    {
        var node = new TreeNode(label) { Tag = ldapPath };
        node.Nodes.Add(new TreeNode("…"));
        return node;
    }

    private void Tree_BeforeExpand(object? sender, TreeViewCancelEventArgs e)
    {
        if (e.Node != null)
        {
            LoadChildren(e.Node);
        }
    }

    private void LoadChildren(TreeNode node)
    {
        if (node.Nodes.Count != 1 || node.Nodes[0].Text != "…" || node.Tag is not string path)
        {
            return;
        }

        node.Nodes.Clear();
        if (path == "LDAP://RootDSE")
        {
            return; // children pre-built
        }

        var children = QueryContainers(path);
        _tree.BeginUpdate();
        try
        {
            foreach (var (childPath, name) in children)
            {
                node.Nodes.Add(MakeContainerNode(name, childPath));
            }
        }
        finally
        {
            _tree.EndUpdate();
        }
    }

    private void Tree_AfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (e.Node?.Tag is not string path || path == "LDAP://RootDSE")
        {
            return;
        }

        _basePath = path;
        BrowseLevel(path);
    }

    // ---------------------------------------------------------------- queries

    private string ClassFilter() => _classBox.SelectedItem?.ToString() switch
    {
        "Users" => "(&(objectCategory=person)(objectClass=user))",
        "Computers" => "(objectCategory=computer)",
        "Groups" => "(objectCategory=group)",
        "Contacts" => "(objectClass=contact)",
        "Printers" => "(objectClass=printQueue)",
        _ => "",
    };

    private string ComposeFilter()
    {
        string user = _filterBox.Text.Trim();
        string cls = ClassFilter();
        if (user.Length == 0)
        {
            return cls.Length > 0 ? cls : "(objectClass=*)";
        }

        if (!user.StartsWith('('))
        {
            user = $"({user})";
        }

        return cls.Length > 0 ? $"(&{cls}{user})" : user;
    }

    private void BrowseLevel(string ldapPath) => RunQuery(ldapPath, ComposeFilter(), SearchScope.OneLevel);

    /// <summary>
    /// Runs a subtree search under <paramref name="basePath"/> (empty = current base) with the given class/filter.
    /// </summary>
    public void RunSearch(string? objectClass = null, string? ldapFilter = null)
    {
        if (objectClass != null)
        {
            int idx = _classBox.Items.IndexOf(objectClass);
            if (idx >= 0)
            {
                _classBox.SelectedIndex = idx;
            }
        }

        if (ldapFilter != null)
        {
            _filterBox.Text = ldapFilter;
        }

        string basePath = _basePath.Length > 0 ? _basePath : $"LDAP://{DefaultNc()}";
        RunQuery(basePath, ComposeFilter(), SearchScope.Subtree);
    }

    private string DefaultNc()
    {
        try
        {
            using var rootDse = new DirectoryEntry("LDAP://RootDSE");
            return GetString(rootDse, "defaultNamingContext") ?? "";
        }
        catch (Exception ex) when (ex is DirectoryServicesCOMException or COMException)
        {
            return "";
        }
    }

    private void RunQuery(string ldapPath, string filter, SearchScope scope)
    {
        SetStatus("Searching…");
        _ = Task.Run(() =>
        {
            try
            {
                var rows = new List<EntryRow>();
                using var baseEntry = new DirectoryEntry(ldapPath);
                using var searcher = new DirectorySearcher(baseEntry, filter, new[] { "name", "objectClass", "description" })
                {
                    SearchScope = scope,
                    SizeLimit = 2000,
                };
                using var results = searcher.FindAll();
                foreach (SearchResult result in results)
                {
                    string name = Prop(result, "name");
                    string cls = LastClass(result);
                    string desc = Prop(result, "description");
                    rows.Add(new EntryRow(result.Path, name, cls, desc));
                }

                rows.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
                BeginInvoke(() =>
                {
                    FillEntries(rows);
                    SetStatus($"{rows.Count} entr{(rows.Count == 1 ? "y" : "ies")} ({scope}) — {filter}");
                    EntriesChanged?.Invoke(this, EventArgs.Empty);
                });
            }
            catch (Exception ex) when (ex is DirectoryServicesCOMException
                or COMException
                or InvalidOperationException
                or ArgumentException)
            {
                BeginInvoke(() => SetStatus($"Search failed: {ex.Message}"));
            }
        });
    }

    private List<(string Path, string Name)> QueryContainers(string ldapPath)
    {
        var list = new List<(string, string)>();
        try
        {
            using var baseEntry = new DirectoryEntry(ldapPath);
            using var searcher = new DirectorySearcher(baseEntry, BrowseFilter[0], new[] { "name" })
            {
                SearchScope = SearchScope.OneLevel,
                SizeLimit = 1000,
            };
            using var results = searcher.FindAll();
            foreach (SearchResult result in results)
            {
                list.Add((result.Path, Prop(result, "name")));
            }

            list.Sort((a, b) => string.Compare(a.Item2, b.Item2, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception ex) when (ex is DirectoryServicesCOMException or COMException or InvalidOperationException)
        {
        }

        return list;
    }

    private void FillEntries(List<EntryRow> rows)
    {
        _entries.BeginUpdate();
        try
        {
            _entries.Items.Clear();
            foreach (var r in rows)
            {
                _entries.Items.Add(new ListViewItem(new[] { r.Name, r.Class, r.Description }) { Tag = r.Path });
            }
        }
        finally
        {
            _entries.EndUpdate();
        }
    }

    private static string Prop(SearchResult result, string name) =>
        result.Properties[name] is { Count: > 0 } values && values[0] is not null
            ? values[0].ToString() ?? ""
            : "";

    private static string LastClass(SearchResult result)
    {
        if (result.Properties["objectClass"] is { Count: > 0 } values)
        {
            return values[^1]?.ToString() ?? "";
        }

        return "";
    }

    private static string? GetString(DirectoryEntry entry, string name) =>
        entry.Properties[name] is { Count: > 0 } values ? values[0]?.ToString() : null;

    // ---------------------------------------------------------------- attributes

    private void Entries_SelectedIndexChanged(object? sender, EventArgs e) => LoadAttributes(SelectedEntryPath);

    private void Entries_ItemActivate(object? sender, EventArgs e)
    {
        // Double-click: if entry is a container-ish node, point the tree base at it.
        if (SelectedEntryPath is { } path)
        {
            _basePath = path;
            BrowseLevel(path);
        }
    }

    private void LoadAttributes(string? path)
    {
        _attrs.Items.Clear();
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            using var entry = new DirectoryEntry(path);
            entry.RefreshCache();
            var names = entry.Properties.PropertyNames.Cast<string>()
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
            _attrs.BeginUpdate();
            try
            {
                foreach (string name in names)
                {
                    var values = entry.Properties[name];
                    string text = string.Join("; ", values.Cast<object>().Select(v => v?.ToString() ?? ""));
                    if (text.Length > 300)
                    {
                        text = text[..300] + "…";
                    }

                    _attrs.Items.Add(new ListViewItem(new[] { name, text }));
                }
            }
            finally
            {
                _attrs.EndUpdate();
            }
        }
        catch (Exception ex) when (ex is DirectoryServicesCOMException or COMException or InvalidOperationException)
        {
            SetStatus($"Cannot read attributes: {ex.Message}");
        }
    }

    private ContextMenuStrip BuildEntryMenu()
    {
        var menu = new ContextMenuStrip();
        var copy = new ToolStripMenuItem("Copy distinguished name");
        copy.Click += (_, _) =>
        {
            if (SelectedEntryPath is { } p)
            {
                Clipboard.SetText(p);
            }
        };
        var open = new ToolStripMenuItem("Browse this entry");
        open.Click += (_, _) =>
        {
            if (SelectedEntryPath is { } p)
            {
                _basePath = p;
                BrowseLevel(p);
            }
        };
        menu.Items.Add(open);
        menu.Items.Add(copy);
        return menu;
    }

    // ---------------------------------------------------------------- toolbar actions

    private void ClassBox_SelectedIndexChanged(object? sender, EventArgs e) => Browse_Click(sender, e);

    private void Search_Click(object? sender, EventArgs e) => RunSearch();

    private void Browse_Click(object? sender, EventArgs e)
    {
        if (_basePath.Length > 0)
        {
            BrowseLevel(_basePath);
        }
    }

    private void FilterBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            RunSearch();
            e.Handled = true;
        }
    }

    private void Export_Click(object? sender, EventArgs e)
    {
        if (_entries.Items.Count == 0)
        {
            SetStatus("Nothing to export — run a search first");
            return;
        }

        using var dlg = new SaveFileDialog
        {
            Filter = "CSV file|*.csv",
            DefaultExt = "csv",
            FileName = "directory-entries.csv",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine("Name,Class,Description,Path");
        foreach (ListViewItem item in _entries.Items)
        {
            sb.AppendLine(string.Join(",", new[]
            {
                Csv(item.SubItems[0].Text), Csv(item.SubItems[1].Text),
                Csv(item.SubItems[2].Text), Csv(item.Tag as string ?? ""),
            }));
        }

        try
        {
            File.WriteAllText(dlg.FileName, sb.ToString());
            SetStatus($"Exported {_entries.Items.Count} entr(ies) to {dlg.FileName}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetStatus($"Export failed: {ex.Message}");
        }
    }

    private static string Csv(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";

    private void SetStatus(string text)
    {
        StatusText = text;
        _statusLine.Text = text;
    }
}
