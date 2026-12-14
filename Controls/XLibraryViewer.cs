using System.ComponentModel;
using System.Text;
using XUI.Navigation;

namespace XUI.Controls;

/// <summary>
/// COFF archive (.lib) browser: lists members with sizes and machine types,
/// and extracts members to disk. Parses MS lib format (linker members and
/// long-name table included); thin archives are rejected.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(LibraryPath))]
[Description("COFF .lib archive browser with member extraction.")]
public partial class XLibraryViewer : XPanel
{
    private readonly List<ArchiveMember> _members = [];
    private readonly XSystemListView _list = new() { Dock = DockStyle.Fill };

    private readonly XLabel _pathLabel = new()
    {
        AutoSize = true,
        Text = "No library loaded",
        Margin = new Padding(8, 8, 0, 0)
    };

    private string _libraryPath = "";

    public event EventHandler? LibraryOpened;

    public XLibraryViewer()
    {
        Padding = Padding.Empty;
        BorderWidth = 0;
        CornerRadius = 0;
        _list.Columns.Add("Member", 280);
        _list.Columns.Add("Size", 90);
        _list.Columns.Add("Machine", 110);
        _list.Columns.Add("Offset", 90);

        var bar = new XPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(8),
            BorderWidth = 0,
            CornerRadius = 0
        };
        var flow = new XFlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            WrapContents = false
        };
        var open = new XButton
        {
            Text = "Open .lib…",
            Size = new Size(100, 28)
        };
        open.Click += Open_Click;
        var extract = new XButton
        {
            Text = "Extract…",
            Size = new Size(84, 28)
        };
        extract.Click += Extract_Click;
        var extractAll = new XButton
        {
            Text = "Extract all…",
            Size = new Size(104, 28)
        };
        extractAll.Click += ExtractAll_Click;
        flow.Controls.Add(open);
        flow.Controls.Add(extract);
        flow.Controls.Add(extractAll);
        flow.Controls.Add(_pathLabel);
        bar.Controls.Add(flow);

        Controls.Add(_list);
        Controls.Add(bar);
    }

    [Category("Behavior"), DefaultValue(""), Description("Path of the .lib to load (setting a path loads it).")]
    public string LibraryPath
    {
        get => _libraryPath;
        set
        {
            _libraryPath = value ?? "";
            if (_libraryPath.Length > 0 && File.Exists(_libraryPath))
            {
                OpenLibrary(_libraryPath);
            }
        }
    }

    private bool ShouldSerializeLibraryPath() => _libraryPath.Length > 0;

    public void OpenLibrary(string path)
    {
        var bytes = File.ReadAllBytes(path);
        _members.Clear();
        _list.Items.Clear();
        if (bytes.Length < 8 || Encoding.ASCII.GetString(bytes, 0, 8) != "!<arch>\n")
        {
            throw new InvalidDataException("Not a COFF archive (.lib). Thin archives are not supported.");
        }

        byte[]? longNames = null;
        int pos = 8;
        _list.BeginUpdate();
        try
        {
            while (pos + 60 <= bytes.Length)
            {
                string rawName = Encoding.ASCII.GetString(bytes, pos, 16).Trim();
                string sizeText = Encoding.ASCII.GetString(bytes, pos + 48, 10).Trim();
                if (!int.TryParse(sizeText, out int size) || size < 0)
                {
                    break;
                }

                int dataOffset = pos + 60;
                bool special = rawName.StartsWith('/');
                string name;
                if (rawName == "//")
                {
                    longNames = bytes.AsSpan(dataOffset, Math.Min(size, bytes.Length - dataOffset)).ToArray();
                    name = "// long names";
                }
                else if (rawName == "/")
                {
                    name = "<linker member>";
                }
                else if (rawName.StartsWith('/') && int.TryParse(rawName[1..], out int nameOffset) && longNames != null)
                {
                    name = ReadLongName(longNames, nameOffset);
                }
                else
                {
                    name = rawName.TrimEnd('/');
                }

                string machine = "—";
                if (!special && size >= 2 && dataOffset + 2 <= bytes.Length)
                {
                    ushort m = BitConverter.ToUInt16(bytes, dataOffset);
                    machine = m switch
                    {
                        0x8664 => "x64",
                        0x014C => "x86",
                        0xAA64 => "ARM64",
                        0x01C0 => "ARM",
                        0x01C4 => "ARMNT",
                        0x0200 => "IA64",
                        _ => $"0x{m:X4}",
                    };
                }

                var member = new ArchiveMember(name, dataOffset, size, machine, special || rawName == "//");
                _members.Add(member);
                var item = new ListViewItem(new[] { name, size.ToString("N0"), machine, dataOffset.ToString("N0") }) { Tag = member };
                _list.Items.Add(item);

                pos = dataOffset + size + (size & 1);
            }
        }
        finally
        {
            _list.EndUpdate();
        }

        _libraryPath = path;
        _pathLabel.Text = $"{Path.GetFileName(path)} — {_members.Count} member(s)";
        LibraryOpened?.Invoke(this, EventArgs.Empty);
    }

    private static string ReadLongName(byte[] table, int offset)
    {
        if (offset < 0 || offset >= table.Length)
        {
            return "?";
        }

        int end = offset;
        while (end < table.Length && table[end] != (byte)'\n' && table[end] != 0)
        {
            end++;
        }

        string s = Encoding.ASCII.GetString(table, offset, end - offset);
        return s.TrimEnd('/');
    }

    private void Open_Click(object? sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog { Filter = "Libraries|*.lib|All files|*.*" };
        if (dlg.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            OpenLibrary(dlg.FileName);
        }
        catch (Exception ex)
        {
            XUI.Forms.XMessageBox.Show(this, ex.Message, "Library viewer", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void Extract_Click(object? sender, EventArgs e)
    {
        if (_list.SelectedItems.Count == 0 || _list.SelectedItems[0].Tag is not ArchiveMember member)
        {
            return;
        }

        using var dlg = new SaveFileDialog { FileName = Path.GetFileName(member.Name) };
        if (dlg.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        WriteMember(_libraryPath, member, dlg.FileName);
    }

    private void ExtractAll_Click(object? sender, EventArgs e)
    {
        using var dlg = new FolderBrowserDialog { Description = "Extract members to folder" };
        if (dlg.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        foreach (var member in _members)
        {
            if (member.IsSpecial)
            {
                continue;
            }

            string safe = string.Join("_", Path.GetFileName(member.Name).Split(Path.GetInvalidFileNameChars()));
            if (safe.Length == 0)
            {
                continue;
            }

            WriteMember(_libraryPath, member, Path.Combine(dlg.SelectedPath, safe));
        }
    }

    private static void WriteMember(string libraryPath, ArchiveMember member, string destPath)
    {
        using var fs = File.OpenRead(libraryPath);
        fs.Seek(member.Offset, SeekOrigin.Begin);
        var buffer = new byte[member.Size];
        int read = 0;
        while (read < buffer.Length)
        {
            int n = fs.Read(buffer, read, buffer.Length - read);
            if (n <= 0)
            {
                break;
            }

            read += n;
        }

        File.WriteAllBytes(destPath, buffer);
    }
}
