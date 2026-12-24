using System.ComponentModel;
using System.Xml.Linq;

namespace XUI.Docking;

public partial class XDockPanel
{
    private readonly Dictionary<string, string> _presets = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _presetOrder = [];
    private string? _defaultLayout;

    /// <summary>
    /// Raised when presets are saved, deleted or loaded.
    /// </summary>
    public event EventHandler? LayoutPresetsChanged;

    /// <summary>
    /// Saved window layouts, in the order they were added (Ctrl+Alt+1..9 apply the first nine).
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<string> LayoutPresetNames => _presetOrder.ToList();

    /// <summary>
    /// Saves the tool-window arrangement under a name (replacing one with the same name).
    /// </summary>
    public void SaveLayoutPreset(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        if (!_presets.ContainsKey(name))
        {
            _presetOrder.Add(name);
        }
        else
        {
            _presetOrder[_presetOrder.FindIndex(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase))] = name;
        }

        _presets[name] = SaveLayout();
        LayoutPresetsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Applies a saved layout to the tool windows; open documents stay where they are.
    /// </summary>
    public bool ApplyLayoutPreset(string name)
    {
        if (!_presets.TryGetValue(name, out var xml))
        {
            return false;
        }

        LoadLayout(xml, includeDocuments: false);
        return true;
    }

    public bool DeleteLayoutPreset(string name)
    {
        if (!_presets.Remove(name))
        {
            return false;
        }

        _presetOrder.RemoveAll(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
        LayoutPresetsChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool RenameLayoutPreset(string name, string newName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newName);
        if (!_presets.Remove(name, out var xml) || _presets.ContainsKey(newName))
        {
            if (xml != null)
            {
                _presets[name] = xml;
            }

            return false;
        }

        _presets[newName.Trim()] = xml;
        int i = _presetOrder.FindIndex(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
        _presetOrder[i] = newName.Trim();
        LayoutPresetsChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Remembers the current arrangement as the one ResetLayout returns to (done automatically when the panel first shows).
    /// </summary>
    public void CaptureDefaultLayout() => _defaultLayout = SaveLayout();

    /// <summary>
    /// Puts the tool windows back the way they were designed (or as captured by CaptureDefaultLayout).
    /// </summary>
    public void ResetLayout()
    {
        if (_defaultLayout != null)
        {
            LoadLayout(_defaultLayout, includeDocuments: false);
        }
    }

    private void CaptureDefaultOnce()
    {
        if (_defaultLayout == null && !DesignMode)
        {
            BeginInvoke(() => _defaultLayout ??= SaveLayout());
        }
    }

    /// <summary>
    /// Every preset as one XML document (store it in your settings).
    /// </summary>
    public string SaveLayoutPresets() =>
        new XElement(
            "DockLayoutPresets",
            _presetOrder.Select(n => new XElement("Preset", new XAttribute("name", n), XElement.Parse(_presets[n])))).ToString();

    /// <summary>
    /// Restores presets saved by SaveLayoutPresets (replacing the current ones).
    /// </summary>
    public void LoadLayoutPresets(string xml)
    {
        var root = XElement.Parse(xml);
        _presets.Clear();
        _presetOrder.Clear();
        foreach (var p in root.Elements("Preset"))
        {
            var name = (string?)p.Attribute("name");
            var layout = p.Element("DockLayout");
            if (string.IsNullOrWhiteSpace(name) || layout == null || _presets.ContainsKey(name))
            {
                continue;
            }

            _presets[name] = layout.ToString();
            _presetOrder.Add(name);
        }

        LayoutPresetsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// A ready-made "Window Layouts" menu: apply a preset (Ctrl+Alt+1..9), save the current layout, delete presets,
    /// and reset to the designed layout. Put it in a menu strip or ribbon drop-down; it rebuilds itself when opened.
    /// </summary>
    public ToolStripMenuItem CreateLayoutMenu(string text = "Window Layouts")
    {
        var root = new ToolStripMenuItem(text);
        void Rebuild()
        {
            root.DropDownItems.Clear();
            for (int i = 0; i < _presetOrder.Count; i++)
            {
                var name = _presetOrder[i];
                root.DropDownItems.Add(new ToolStripMenuItem(
                    name,
                    null,
                    (_, _) => ApplyLayoutPreset(name))
                { ShortcutKeyDisplayString = i < 9 ? $"Ctrl+Alt+{i + 1}" : "" });
            }

            if (_presetOrder.Count > 0)
            {
                root.DropDownItems.Add(new ToolStripSeparator());
            }

            root.DropDownItems.Add(new ToolStripMenuItem("Save Window Layout…", null, (_, _) =>
            {
                if (PromptLayoutName(_presetOrder.Count == 0 ? "Layout 1" : $"Layout {_presetOrder.Count + 1}") is { } n)
                {
                    SaveLayoutPreset(n);
                }
            }));
            var delete = new ToolStripMenuItem("Delete Window Layout") { Enabled = _presetOrder.Count > 0 };
            foreach (var n in _presetOrder.ToList())
            {
                delete.DropDownItems.Add(new ToolStripMenuItem(n, null, (_, _) => DeleteLayoutPreset(n)));
            }

            root.DropDownItems.Add(delete);
            root.DropDownItems.Add(new ToolStripMenuItem(
                "Reset Window Layout",
                null,
                (_, _) => ResetLayout())
            { Enabled = _defaultLayout != null });
        }

        Rebuild();
        root.DropDownOpening += (_, _) => Rebuild();
        return root;
    }

    /// <summary>
    /// Ctrl+Alt+1..9: apply a preset.
    /// </summary>
    private bool PresetKey(Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        if ((keyData & Keys.Modifiers) != (Keys.Control | Keys.Alt) || key < Keys.D1 || key > Keys.D9)
        {
            return false;
        }

        int i = key - Keys.D1;
        if (i >= _presetOrder.Count)
        {
            return false;
        }

        ApplyLayoutPreset(_presetOrder[i]);
        return true;
    }

    private string? PromptLayoutName(string suggestion)
    {
        using var f = new LayoutPresetNameForm(suggestion);
        return f.ShowDialog(FindForm()) == DialogResult.OK && f.LayoutName.Length > 0 ? f.LayoutName : null;
    }
}
