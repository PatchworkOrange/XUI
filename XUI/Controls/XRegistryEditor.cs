using System.ComponentModel;
using System.Security;
using System.Text;
using Microsoft.Win32;
using XUI.Forms;
using XUI.Navigation;

namespace XUI.Controls;

/// <summary>
/// Advanced registry editor: lazy hive tree, value list with type-aware editing
/// (string/multi-string/DWORD/QWORD/binary), create/rename/delete keys and values,
/// key/value search, and undo for edits and deletions.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[XUI.Design.SmartTag(nameof(CurrentPath))]
[Description("Advanced registry editor with tree, value editing, search and undo.")]
public class XRegistryEditor : XPanel
{
    private static readonly (string Label, RegistryHive Hive)[] Roots =
    [
        ("HKEY_CLASSES_ROOT", RegistryHive.ClassesRoot),
        ("HKEY_CURRENT_USER", RegistryHive.CurrentUser),
        ("HKEY_LOCAL_MACHINE", RegistryHive.LocalMachine),
        ("HKEY_USERS", RegistryHive.Users),
        ("HKEY_CURRENT_CONFIG", RegistryHive.CurrentConfig),
    ];

    private readonly XNativeTreeView _tree = new() { Dock = DockStyle.Fill };
    private readonly XSystemListView _values = new() { Dock = DockStyle.Fill };

    private readonly XTextBox _searchBox = new()
    {
        Dock = DockStyle.Fill,
        PlaceholderText = "Search keys/values…"
    };

    private readonly Stack<Action> _undo = [];
    private string? _currentTag;
    private bool _searchMode;

    public event EventHandler? CurrentPathChanged;

    public XRegistryEditor()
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
        var flow = new XFlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            WrapContents = false
        };
        var newKey = new XButton
        {
            Text = "New key",
            Size = new Size(84, 28)
        };
        newKey.Click += NewKey_Click;
        var newValueMenu = new ContextMenuStrip();
        foreach (var (label, kind) in new[]
        {
            ("String value", RegistryValueKind.String),
            ("DWORD value", RegistryValueKind.DWord),
            ("QWORD value", RegistryValueKind.QWord),
            ("Binary value", RegistryValueKind.Binary),
            ("Multi-string value", RegistryValueKind.MultiString),
        })
        {
            var item = new ToolStripMenuItem(label) { Tag = kind };
            item.Click += NewValueMenuItem_Click;
            newValueMenu.Items.Add(item);
        }

        var newValue = new XDropDownButton
        {
            Text = "New value",
            Size = new Size(96, 28),
            DropDownMenu = newValueMenu
        };
        var delete = new XButton
        {
            Text = "Delete",
            Size = new Size(70, 28)
        };
        delete.Click += Delete_Click;
        var rename = new XButton
        {
            Text = "Rename",
            Size = new Size(80, 28)
        };
        rename.Click += Rename_Click;
        var find = new XButton
        {
            Text = "Find",
            Size = new Size(60, 28)
        };
        find.Click += Find_Click;
        var clearSearch = new XButton
        {
            Text = "Clear",
            Size = new Size(60, 28)
        };
        clearSearch.Click += ClearSearch_Click;
        _searchBox.TextChanged += SearchBox_TextChanged;
        flow.Controls.Add(newKey);
        flow.Controls.Add(newValue);
        flow.Controls.Add(delete);
        flow.Controls.Add(rename);
        flow.Controls.Add(find);
        flow.Controls.Add(clearSearch);
        flow.Controls.Add(_searchBox);
        topBar.Controls.Add(flow);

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
        split.Panel2.Controls.Add(_values);
        body.Controls.Add(split);

        Controls.Add(body);
        Controls.Add(topBar);

        _values.Columns.Add("Name", 200);
        _values.Columns.Add("Type", 110);
        _values.Columns.Add("Data", 420);
        _tree.BeforeExpand += Tree_BeforeExpand;
        _tree.AfterSelect += Tree_AfterSelect;
        _values.ItemActivate += Values_ItemActivate;

        foreach (var (label, hive) in Roots)
        {
            var node = new TreeNode(label) { Tag = $"{hive}|" };
            node.Nodes.Add(new TreeNode("…"));
            _tree.Nodes.Add(node);
        }
    }

    // ---------------------------------------------------------------- public API

    /// <summary>
    /// Full path of the selected key (e.g. <c>HKEY_LOCAL_MACHINE\SOFTWARE\…</c>), or null.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? CurrentPath
    {
        get => _currentTag is { } t ? t.Replace('|', '\\') : null;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            var (hiveName, sub) = SplitPath(value);
            var root = _tree.Nodes.Cast<TreeNode>().FirstOrDefault(n => (n.Tag as string)?.StartsWith(hiveName + "|") == true);
            if (root is null)
            {
                return;
            }

            var node = root;
            _tree.SelectedNode = node;
            if (sub.Length == 0)
            {
                return;
            }

            foreach (var seg in sub.Split('\\', StringSplitOptions.RemoveEmptyEntries))
            {
                EnsureLoaded(node);
                var child = node.Nodes.Cast<TreeNode>().FirstOrDefault(c =>
                    string.Equals(c.Text, seg, StringComparison.OrdinalIgnoreCase));
                if (child is null)
                {
                    return;
                }

                _tree.SelectedNode = child;
                child.Expand();
                node = child;
            }
        }
    }

    public void RefreshValues()
    {
        if (_currentTag != null && SplitTag(_currentTag) is { } parsed)
        {
            LoadValues(parsed.Hive, parsed.Sub, searchMode: false);
        }
    }

    private static (string HiveName, string Sub) SplitPath(string path)
    {
        string p = path.Trim();
        int nl = p.IndexOf('\\');
        string head = nl < 0 ? p : p[..nl];
        string rest = nl < 0 ? "" : p[(nl + 1)..];
        string hiveName = head.ToUpperInvariant() switch
        {
            "HKCR" or "HKEY_CLASSES_ROOT" => "ClassesRoot",
            "HKCU" or "HKEY_CURRENT_USER" => "CurrentUser",
            "HKLM" or "HKEY_LOCAL_MACHINE" => "LocalMachine",
            "HKU" or "HKEY_USERS" => "Users",
            "HKCC" or "HKEY_CURRENT_CONFIG" => "CurrentConfig",
            _ => head,
        };
        return (hiveName, rest);
    }

    private static (RegistryHive Hive, string Sub)? SplitTag(string tag)
    {
        int bar = tag.IndexOf('|');
        if (bar < 0)
        {
            return null;
        }

        if (!Enum.TryParse<RegistryHive>(tag[..bar], out var hive))
        {
            return null;
        }

        return (hive, tag[(bar + 1)..]);
    }

    private static RegistryKey? OpenKey(RegistryHive hive, string sub, bool writable = false)
    {
        try
        {
            return RegistryKey.OpenBaseKey(hive, RegistryView.Registry64).OpenSubKey(sub, writable);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            return null;
        }
    }

    // ---------------------------------------------------------------- tree

    private void Tree_BeforeExpand(object? sender, TreeViewCancelEventArgs e)
    {
        if (e.Node != null)
        {
            EnsureLoaded(e.Node);
        }
    }

    private void EnsureLoaded(TreeNode node)
    {
        if (node.Nodes.Count != 1 || node.Nodes[0].Text != "…" || node.Tag is not string tag)
        {
            return;
        }

        if (SplitTag(tag) is not { } parsed)
        {
            return;
        }

        node.Nodes.Clear();
        using var key = OpenKey(parsed.Hive, parsed.Sub);
        if (key is null)
        {
            return;
        }

        _tree.BeginUpdate();
        try
        {
            foreach (var name in key.GetSubKeyNames().OrderBy(n => n, StringComparer.OrdinalIgnoreCase))
            {
                var child = new TreeNode(name) { Tag = $"{parsed.Hive}|{(parsed.Sub.Length > 0 ? parsed.Sub + "\\" : "")}{name}" };
                child.Nodes.Add(new TreeNode("…"));
                node.Nodes.Add(child);
            }
        }
        finally
        {
            _tree.EndUpdate();
        }
    }

    private void Tree_AfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (e.Node?.Tag is not string tag)
        {
            return;
        }

        _currentTag = tag;
        _searchMode = false;
        CurrentPathChanged?.Invoke(this, EventArgs.Empty);
        if (SplitTag(tag) is { } parsed)
        {
            LoadValues(parsed.Hive, parsed.Sub, searchMode: false);
        }
    }

    private void LoadValues(RegistryHive hive, string sub, bool searchMode)
    {
        _searchMode = searchMode;
        _values.BeginUpdate();
        try
        {
            _values.Items.Clear();
            using var key = OpenKey(hive, sub);
            if (key is null)
            {
                return;
            }

            foreach (var name in key.GetValueNames().OrderBy(n => n, StringComparer.OrdinalIgnoreCase))
            {
                var kind = key.GetValueKind(name);
                object? data = null;
                try
                {
                    data = key.GetValue(name);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                {
                }

                _values.Items.Add(new ListViewItem(new[] { name, kind.ToString(), FormatData(data, kind) }) { Tag = name });
            }

            // Default value (unnamed)
            try
            {
                var defKind = key.GetValueKind("");
                var defData = key.GetValue("");
                _values.Items.Insert(
                    0,
                    new ListViewItem(new[] { "(Default)", defKind.ToString(), FormatData(defData, defKind) }) { Tag = "" });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
            {
            }
        }
        finally
        {
            _values.EndUpdate();
        }
    }

    private static string FormatData(object? data, RegistryValueKind kind)
    {
        string s = data switch
        {
            null => "",
            string str => str,
            string[] arr => string.Join("; ", arr),
            int i => i.ToString(),
            long l => l.ToString(),
            byte[] b => FormatHex(b),
            _ => data.ToString() ?? "",
        };
        return s.Length > 200 ? s[..200] + "…" : s;
    }

    private static string FormatHex(byte[] bytes)
    {
        var sb = new StringBuilder();
        int n = Math.Min(bytes.Length, 32);
        for (int i = 0; i < n; i++)
        {
            if (i > 0)
            {
                sb.Append(' ');
            }

            sb.Append(bytes[i].ToString("X2"));
        }

        if (bytes.Length > n)
        {
            sb.Append(" …");
        }

        return sb.ToString();
    }

    // ---------------------------------------------------------------- actions

    private void Values_ItemActivate(object? sender, EventArgs e)
    {
        if (_searchMode)
        {
            if (_values.SelectedItems.Count > 0 && _values.SelectedItems[0].Tag is string path)
            {
                _searchMode = false;
                CurrentPath = path;
            }

            return;
        }

        if (_values.SelectedItems.Count == 0)
        {
            return;
        }

        if (_values.SelectedItems[0].Tag is string name)
        {
            EditValue(name);
        }
    }

    private void NewKey_Click(object? sender, EventArgs e)
    {
        if (SplitTag(_currentTag ?? "") is not { } parsed)
        {
            return;
        }

        string? name = Prompt("New key", "Key name:", "New Key");
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        try
        {
            using var parent = OpenKey(parsed.Hive, parsed.Sub, writable: true);
            if (parent is null)
            {
                ShowError("Cannot open the selected key for writing (admin rights may be required).");
                return;
            }

            using var created = parent.CreateSubKey(name);
            string path = parsed.Sub.Length > 0 ? parsed.Sub + "\\" + name : name;
            _undo.Push(() =>
            {
                using var p2 = OpenKey(parsed.Hive, parsed.Sub, writable: true);
                try
                {
                    p2?.DeleteSubKeyTree(name, throwOnMissingSubKey: false);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                {
                }
            });
            EnsureLoaded(_tree.SelectedNode!);
            CurrentPath = $"{parsed.Hive}\\{path}";
            RefreshValues();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
        {
            ShowError(ex.Message);
        }
    }

    private void NewValueMenuItem_Click(object? sender, EventArgs e)
    {
        if (SplitTag(_currentTag ?? "") is not { } parsed)
        {
            return;
        }

        if (sender is ToolStripMenuItem mi && mi.Tag is RegistryValueKind kind)
        {
            CreateValue(parsed.Hive, parsed.Sub, kind);
        }
    }

    private void CreateValue(RegistryHive hive, string sub, RegistryValueKind kind)
    {
        string? name = Prompt("New value", "Value name:", "New Value");
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        try
        {
            using var key = OpenKey(hive, sub, writable: true);
            if (key is null)
            {
                ShowError("Cannot open the selected key for writing (admin rights may be required).");
                return;
            }

            object def = kind switch
            {
                RegistryValueKind.DWord => 0,
                RegistryValueKind.QWord => 0L,
                RegistryValueKind.Binary => Array.Empty<byte>(),
                RegistryValueKind.MultiString => Array.Empty<string>(),
                _ => "",
            };
            if (key.GetValueNames().Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                var old = key.GetValue(name);
                var oldKind = key.GetValueKind(name);
                key.SetValue(name, def, kind);
                CaptureEdit(hive, sub, name, old, oldKind);
            }
            else
            {
                key.SetValue(name, def, kind);
                string capturedPath = sub;
                string capturedName = name;
                _undo.Push(() =>
                {
                    using var k2 = OpenKey(hive, capturedPath, writable: true);
                    try
                    {
                        k2?.DeleteValue(capturedName, throwOnMissingValue: false);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                    {
                    }
                });
            }

            RefreshValues();
            EditValue(name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
        {
            ShowError(ex.Message);
        }
    }

    private void Delete_Click(object? sender, EventArgs e)
    {
        if (_searchMode)
        {
            return;
        }

        if (SplitTag(_currentTag ?? "") is not { } parsed)
        {
            return;
        }

        if (_values.SelectedItems.Count > 0)
        {
            if (_values.SelectedItems[0].Tag is not string name)
            {
                return;
            }

            try
            {
                using var key = OpenKey(parsed.Hive, parsed.Sub, writable: true);
                if (key is null)
                {
                    ShowError("Cannot open the selected key for writing.");
                    return;
                }

                object? oldData = null;
                RegistryValueKind oldKind = default;
                try
                {
                    oldData = key.GetValue(name);
                    oldKind = key.GetValueKind(name);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                {
                }

                key.DeleteValue(name, throwOnMissingValue: false);
                CaptureEdit(parsed.Hive, parsed.Sub, name, oldData, oldKind, deleted: true);
                RefreshValues();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                ShowError(ex.Message);
            }

            return;
        }

        // No value selected: delete the selected key itself (not a hive root).
        if (_tree.SelectedNode?.Parent is null)
        {
            return;
        }

        string nodeName = _tree.SelectedNode.Text;
        var ans = XUI.Forms.XMessageBox.Show(
            this,
            $"Delete key '{nodeName}' and all its subkeys?",
            "Registry editor",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (ans != DialogResult.Yes)
        {
            return;
        }

        try
        {
            var snapshot = SnapshotKey(parsed.Hive, parsed.Sub);
            using var parent = OpenKey(parsed.Hive, ParentPath(parsed.Sub), writable: true);
            if (parent is null)
            {
                ShowError("Cannot open the parent key for writing.");
                return;
            }

            parent.DeleteSubKeyTree(nodeName, throwOnMissingSubKey: false);
            _undo.Push(() => RestoreSnapshot(parsed.Hive, ParentPath(parsed.Sub), nodeName, snapshot));
            var parentNode = _tree.SelectedNode.Parent!;
            _tree.SelectedNode = parentNode;
            parentNode.Nodes.Clear();
            parentNode.Nodes.Add(new TreeNode("…"));
            RefreshValues();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
        {
            ShowError(ex.Message);
        }
    }

    private static string ParentPath(string sub)
    {
        int i = sub.LastIndexOf('\\');
        return i < 0 ? "" : sub[..i];
    }

    private void Rename_Click(object? sender, EventArgs e)
    {
        if (SplitTag(_currentTag ?? "") is not { } parsed)
        {
            return;
        }

        if (_values.SelectedItems.Count > 0 && _values.SelectedItems[0].Tag is string name)
        {
            if (name.Length == 0)
            {
                return; // default value cannot be renamed
            }

            string? nn = Prompt("Rename value", "New name:", name);
            if (string.IsNullOrWhiteSpace(nn) || nn == name)
            {
                return;
            }

            try
            {
                using var key = OpenKey(parsed.Hive, parsed.Sub, writable: true);
                if (key is null)
                {
                    ShowError("Cannot open the selected key for writing.");
                    return;
                }

                var data = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (data == null)
                {
                    return;
                }

                var kind = key.GetValueKind(name);
                key.SetValue(nn, data, kind);
                key.DeleteValue(name, throwOnMissingValue: false);
                string oldName = name;
                string newName = nn;
                _undo.Push(() =>
                {
                    using var k2 = OpenKey(parsed.Hive, parsed.Sub, writable: true);
                    if (k2 is null)
                    {
                        return;
                    }

                    try
                    {
                        var d2 = k2.GetValue(newName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                        if (d2 == null)
                        {
                            return;
                        }

                        var knd2 = k2.GetValueKind(newName);
                        k2.SetValue(oldName, d2, knd2);
                        k2.DeleteValue(newName, throwOnMissingValue: false);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                    {
                    }
                });
                RefreshValues();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
            {
                ShowError(ex.Message);
            }
        }
    }

    private void CaptureEdit(RegistryHive hive, string sub, string name, object? oldData, RegistryValueKind oldKind, bool deleted = false)
    {
        string capPath = sub;
        string capName = name;
        object? capData = oldData;
        var capKind = oldKind;
        bool wasDeleted = deleted;
        _undo.Push(() =>
        {
            using var k = OpenKey(hive, capPath, writable: true);
            if (k is null)
            {
                return;
            }

            try
            {
                if (wasDeleted)
                {
                    if (capData != null)
                    {
                        k.SetValue(capName, capData, capKind);
                    }
                }
                else if (capData != null)
                {
                    k.SetValue(capName, capData, capKind);
                }
                else
                {
                    k.DeleteValue(capName, throwOnMissingValue: false);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
            }
        });
    }

    private List<(string Rel, string Name, object? Data, RegistryValueKind Kind)> SnapshotKey(RegistryHive hive, string sub)
    {
        var list = new List<(string, string, object?, RegistryValueKind)>();
        void Walk(string rel)
        {
            string full = rel.Length == 0 ? sub : sub + "\\" + rel;
            using var k = OpenKey(hive, full);
            if (k is null)
            {
                return;
            }

            foreach (var vn in k.GetValueNames())
            {
                try
                {
                    list.Add((rel, vn, k.GetValue(vn), k.GetValueKind(vn)));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                {
                }
            }

            try
            {
                list.Add((rel, "", k.GetValue(""), k.GetValueKind("")));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
            {
            }

            foreach (var sn in k.GetSubKeyNames())
            {
                Walk(rel.Length == 0 ? sn : rel + "\\" + sn);
            }
        }

        Walk("");
        return list;
    }

    private void RestoreSnapshot(
        RegistryHive hive,
        string parentSub,
        string keyName,
        List<(string Rel, string Name, object? Data, RegistryValueKind Kind)> snapshot)
    {
        try
        {
            using var parent = OpenKey(hive, parentSub, writable: true);
            if (parent is null)
            {
                return;
            }

            using var created = parent.CreateSubKey(keyName);
            foreach (var (rel, name, data, kind) in snapshot)
            {
                string full = rel.Length == 0 ? keyName : keyName + "\\" + rel;
                using var sub = OpenKey(hive, parentSub.Length > 0 ? parentSub + "\\" + full : full, writable: true)
                    ?? parent.CreateSubKey(full);
                try
                {
                    if (data != null)
                    {
                        sub.SetValue(name, data, kind);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                {
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
        {
        }
    }

    // ---------------------------------------------------------------- value editing

    private void EditValue(string name)
    {
        if (SplitTag(_currentTag ?? "") is not { } parsed)
        {
            return;
        }

        RegistryValueKind kind;
        object? data;
        using (var key = OpenKey(parsed.Hive, parsed.Sub))
        {
            if (key is null)
            {
                return;
            }

            if (!key.GetValueNames().Contains(name) && name.Length > 0)
            {
                return;
            }

            try
            {
                kind = key.GetValueKind(name);
                data = key.GetValue(name);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
            {
                return;
            }
        }

        using var dlg = new RegistryValueEditForm(name.Length == 0 ? "(Default)" : name, kind, FormatData(data, kind));
        if (dlg.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (!TryParseEdited(dlg.NewKind, dlg.DataText, out object? newData) || newData == null)
        {
            return;
        }

        try
        {
            using var key = OpenKey(parsed.Hive, parsed.Sub, writable: true);
            if (key is null)
            {
                ShowError("Cannot open the selected key for writing.");
                return;
            }

            var oldData = data;
            var oldKind = kind;
            key.SetValue(name, newData, dlg.NewKind);
            CaptureEdit(parsed.Hive, parsed.Sub, name, oldData, oldKind);
            RefreshValues();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
        {
            ShowError(ex.Message);
        }
    }

    private static bool TryParseEdited(RegistryValueKind kind, string text, out object? value)
    {
        value = null;
        switch (kind)
        {
            case RegistryValueKind.DWord:
                if (TryParseUnsigned(text.Trim(), out ulong u32) && u32 <= uint.MaxValue)
                {
                    value = (int)(uint)u32;
                    return true;
                }

                return false;
            case RegistryValueKind.QWord:
                if (TryParseUnsigned(text.Trim(), out ulong u64))
                {
                    value = (long)u64;
                    return true;
                }

                return false;
            case RegistryValueKind.Binary:
                {
                    var hex = new string(text.Where(c => char.IsAsciiHexDigit(c)).ToArray());
                    if (hex.Length % 2 != 0)
                    {
                        return false;
                    }

                    var bytes = new byte[hex.Length / 2];
                    for (int i = 0; i < bytes.Length; i++)
                    {
                        bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
                    }

                    value = bytes;
                    return true;
                }

            case RegistryValueKind.MultiString:
                value = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                return true;
            default:
                value = text;
                return true;
        }
    }

    private static bool TryParseUnsigned(string text, out ulong value)
    {
        text = text.Trim();
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            return ulong.TryParse(text[2..], System.Globalization.NumberStyles.HexNumber, null, out value);
        }

        return ulong.TryParse(text, out value);
    }

    // ---------------------------------------------------------------- search

    private void SearchBox_TextChanged(object? sender, EventArgs e)
    {
    }

    private void Find_Click(object? sender, EventArgs e)
    {
        string q = _searchBox.Text.Trim();
        if (q.Length == 0 || SplitTag(_currentTag ?? "") is not { } parsed)
        {
            return;
        }

        var results = new List<(string KeyPath, string Name, string Line)>();
        int visited = 0;
        void Walk(RegistryHive hive, string sub)
        {
            if (results.Count >= 500 || visited++ > 20000)
            {
                return;
            }

            using var key = OpenKey(hive, sub);
            if (key is null)
            {
                return;
            }

            string fullPath = $"{hive}\\{sub}";
            if (sub.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                results.Add((fullPath, "(key)", fullPath));
            }

            foreach (var vn in key.GetValueNames())
            {
                object? data = null;
                RegistryValueKind kind = default;
                try
                {
                    data = key.GetValue(vn);
                    kind = key.GetValueKind(vn);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                {
                    continue;
                }

                string disp = FormatData(data, kind);
                if (vn.Contains(q, StringComparison.OrdinalIgnoreCase) || disp.Contains(q, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add((fullPath, vn, $"{vn} = {disp}"));
                }
            }

            foreach (var sn in key.GetSubKeyNames())
            {
                Walk(hive, sub.Length > 0 ? sub + "\\" + sn : sn);
            }
        }

        Walk(parsed.Hive, parsed.Sub);

        _searchMode = true;
        _values.BeginUpdate();
        try
        {
            _values.Items.Clear();
            foreach (var (keyPath, name, line) in results)
            {
                _values.Items.Add(new ListViewItem(new[] { name, "Match", line }) { Tag = keyPath });
            }
        }
        finally
        {
            _values.EndUpdate();
        }
    }

    private void ClearSearch_Click(object? sender, EventArgs e)
    {
        _searchBox.Text = "";
        _searchMode = false;
        RefreshValues();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Z) && _undo.Count > 0)
        {
            try
            {
                _undo.Pop()();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
            }

            RefreshValues();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ---------------------------------------------------------------- helpers

    private string? Prompt(string title, string prompt, string initial)
    {
        using var dlg = new TextPromptForm(title, prompt, initial);
        return dlg.ShowDialog(this) == DialogResult.OK ? dlg.Answer : null;
    }

    private void ShowError(string message) =>
        XUI.Forms.XMessageBox.Show(this, message, "Registry editor", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
