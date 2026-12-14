using System.ComponentModel;
using System.Runtime.InteropServices;

namespace XUI.Editors;

/// <summary>
/// Check-as-you-type spelling for text boxes, like DevExpress's SpellChecker component: drop it on a form, then set
/// "SpellCheck on XSpellChecker1" on each text box (TextBox, RichTextBox, XTextBox, XRichTextEditor).
/// Misspelled words get a wavy underline; right-click offers suggestions, Ignore All and Add to Dictionary.
/// </summary>
[ToolboxItem(true)]
[ProvideProperty("SpellCheck", typeof(Control))]
[Description("Check-as-you-type spelling with squiggles and suggestions (Windows spell checker or your own ISpellChecker).")]
[Designer(typeof(XUI.Design.XComponentSmartTagDesigner))]
[XUI.Design.SmartTag("Language", "CheckAsYouType", "IgnoreUppercase", "IgnoreWordsWithNumbers", "IgnoreUrls", "CustomWords", "SquiggleColor")]
public partial class XSpellChecker : Component, IExtenderProvider, ISupportInitialize
{
    private readonly Dictionary<Control, bool> _settings = [];
    private readonly Dictionary<TextBoxBase, SquiggleWindow> _windows = [];
    private ISpellChecker? _checker;
    private string _language = "";
    private bool _asYouType = true;
    private bool _ignoreUpper = true;
    private bool _ignoreNumbers = true;
    private bool _ignoreUrls = true;
    private bool _persistAdd;
    private Color _squiggle = Color.Empty;
    private readonly HashSet<string> _custom = new(StringComparer.OrdinalIgnoreCase);
    private bool _initializing;

    public XSpellChecker()
    {
    }

    public XSpellChecker(IContainer container) : this() => container.Add(this);

    /// <summary>
    /// Raised when the user picks Add to Dictionary (store the word to restore it via CustomWords next run).
    /// </summary>
    public event EventHandler<SpellingWordEventArgs>? WordAdded;

    #region Properties

    /// <summary>
    /// The engine. Defaults to <see cref="WindowsSpellChecker"/> for <see cref="Language"/>; assign your own to replace it.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ISpellChecker Checker
    {
        get => _checker ??= new WindowsSpellChecker(_language);
        set
        {
            _checker = value;
            RefreshAll();
        }
    }

    [Category("Behavior"), DefaultValue(""), Description("BCP-47 tag such as en-US or de-DE. Empty = the current UI language.")]
    public string Language
    {
        get => _language;
        set
        {
            _language = value ?? "";
            if (_checker is WindowsSpellChecker w)
            {
                w.Dispose();
                _checker = null;
            }

            RefreshAll();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool CheckAsYouType
    {
        get => _asYouType;
        set
        {
            _asYouType = value;
            RefreshAll();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Skip words in ALL CAPS (acronyms).")]
    public bool IgnoreUppercase
    {
        get => _ignoreUpper;
        set
        {
            _ignoreUpper = value;
            RefreshAll();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Skip words containing digits.")]
    public bool IgnoreWordsWithNumbers
    {
        get => _ignoreNumbers;
        set
        {
            _ignoreNumbers = value;
            RefreshAll();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Skip URLs, e-mail addresses and file paths.")]
    public bool IgnoreUrls
    {
        get => _ignoreUrls;
        set
        {
            _ignoreUrls = value;
            RefreshAll();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Add to Dictionary also writes to the Windows user dictionary (otherwise it lasts for this app only).")]
    public bool PersistToUserDictionary
    {
        get => _persistAdd;
        set => _persistAdd = value;
    }

    [Category("Behavior"), Description("Extra correct words (product names, jargon).")]
    public string[] CustomWords
    {
        get => _custom.ToArray();
        set
        {
            _custom.Clear();
            foreach (var w in value ?? [])
            {
                if (!string.IsNullOrWhiteSpace(w))
                {
                    _custom.Add(w.Trim());
                }
            }

            RefreshAll();
        }
    }

    private bool ShouldSerializeCustomWords() => _custom.Count > 0;
    private void ResetCustomWords() => CustomWords = [];

    [Category("Appearance"), Description("Wavy underline color. Empty = red.")]
    public Color SquiggleColor
    {
        get => _squiggle;
        set
        {
            _squiggle = value;
            RefreshAll();
        }
    }

    private bool ShouldSerializeSquiggleColor() => !_squiggle.IsEmpty;
    private void ResetSquiggleColor() => SquiggleColor = Color.Empty;

    #endregion

    #region Extender

    public bool CanExtend(object extendee) => extendee is TextBoxBase or ISpellCheckTarget;

    [Category("Behavior"), DefaultValue(false), DisplayName("SpellCheck"), Description("Check this control's spelling as you type.")]
    public bool GetSpellCheck(Control control) => _settings.TryGetValue(control, out var on) && on;

    public void SetSpellCheck(Control control, bool value)
    {
        _settings[control] = value;
        if (_initializing || DesignMode)
        {
            return;
        }

        Apply(control, value);
    }

    private static TextBoxBase? BoxOf(Control c) => c as TextBoxBase ?? (c as ISpellCheckTarget)?.SpellCheckBox;

    private void Apply(Control control, bool on)
    {
        var box = BoxOf(control);
        if (box == null)
        {
            return;
        }

        if (on && !_windows.ContainsKey(box))
        {
            _windows[box] = new SquiggleWindow(this, box);
        }
        else if (!on && _windows.Remove(box, out var w))
        {
            w.Detach();
        }
    }

    public void BeginInit() => _initializing = true;

    public void EndInit()
    {
        _initializing = false;
        if (DesignMode)
        {
            return;
        }

        foreach (var (c, on) in _settings.ToList())
        {
            Apply(c, on);
        }
    }

    private void RefreshAll()
    {
        foreach (var w in _windows.Values)
        {
            w.Invalidate();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    #endregion

    #region Checking

    /// <summary>
    /// Checks a text and applies the ignore rules and custom words.
    /// </summary>
    public IReadOnlyList<SpellingError> Check(string text)
    {
        if (string.IsNullOrEmpty(text) || !Checker.IsAvailable)
        {
            return [];
        }

        var list = new List<SpellingError>();
        foreach (var e in Checker.Check(text))
        {
            if (e.Start < 0 || e.Start + e.Length > text.Length)
            {
                continue;
            }

            if (e.Action == SpellingAction.Delete)
            {
                list.Add(e);
                continue;
            }

            var word = text.Substring(e.Start, e.Length);
            if (IsIgnored(word, text, e.Start))
            {
                continue;
            }

            list.Add(e);
        }

        return list;
    }

    private bool IsIgnored(string word, string text, int start)
    {
        if (_custom.Contains(word) || _custom.Contains(word.Trim('\'', '’')))
        {
            return true;
        }

        if (_ignoreUpper && word.Length > 1 && word.All(c => !char.IsLetter(c) || char.IsUpper(c)))
        {
            return true;
        }

        if (_ignoreNumbers && word.Any(char.IsDigit))
        {
            return true;
        }

        if (_ignoreUrls)
        {
            int a = start;
            int b = start + word.Length;
            while (a > 0 && !char.IsWhiteSpace(text[a - 1]))
            {
                a--;
            }

            while (b < text.Length && !char.IsWhiteSpace(text[b]))
            {
                b++;
            }

            var token = text[a..b];
            if (token.Contains("://")
                || token.Contains('@')
                || token.StartsWith("www.", StringComparison.OrdinalIgnoreCase)
                || token.Contains('\\')
                || token.Count(c => c == '/') > 1)
            {
                return true;
            }
        }

        return false;
    }

    public IReadOnlyList<string> Suggest(string word) => Checker.IsAvailable ? Checker.Suggest(word) : [];

    public void IgnoreAll(string word)
    {
        Checker.Ignore(word);
        _custom.Add(word);
        RefreshAll();
    }

    public void AddToDictionary(string word)
    {
        _custom.Add(word);
        if (_persistAdd)
        {
            Checker.Add(word);
        }
        else
        {
            Checker.Ignore(word);
        }

        WordAdded?.Invoke(this, new SpellingWordEventArgs(word));
        RefreshAll();
    }

    /// <summary>
    /// All errors in a watched control (for a "check document" pass or a count in a status bar).
    /// </summary>
    public IReadOnlyList<SpellingError> CheckControl(Control control) => BoxOf(control) is { } box ? Check(box.Text) : [];

    /// <summary>
    /// The text to check with positions that match the box's character indexes: for rich text the raw text (table marks
    /// count as characters there, unlike in Text), with those marks turned into spaces.
    /// </summary>
    internal static string CheckableText(TextBoxBase box)
    {
        if (box is not RichTextBox rtb)
        {
            return box.Text;
        }

        var s = XRichTextEditor.RawTextOf(rtb).ToCharArray();
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] is '\uFFF9' or '\uFFFB' or '\u0007' or '\uFFFC')
            {
                s[i] = ' ';
            }
        }

        return new string(s);
    }

    /// <summary>
    /// Raised when ignore lists, custom words or settings change (watchers re-check).
    /// </summary>
    internal event EventHandler? Changed;

    internal Color EffectiveSquiggle => _squiggle.IsEmpty ? Color.FromArgb(232, 17, 35) : _squiggle;
    internal bool AsYouType => _asYouType;

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var w in _windows.Values)
            {
                w.Detach();
            }

            _windows.Clear();
            (_checker as IDisposable)?.Dispose();
        }

        base.Dispose(disposing);
    }
}
