using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Controls;
using XUI.Editors;

namespace XUI.Design;

public partial class XCodeEditorDesigner
{
    private sealed class List : XActionList
    {
        [TypeConverter(typeof(LanguageNameConverter))]
        public string Language
        {
            get => Get<string>(nameof(Language));
            set => Set(nameof(Language), value);
        }

        public bool ShowLineNumbers
        {
            get => Get<bool>(nameof(ShowLineNumbers));
            set => Set(nameof(ShowLineNumbers), value);
        }

        public bool ReadOnly
        {
            get => Get<bool>(nameof(ReadOnly));
            set => Set(nameof(ReadOnly), value);
        }

        public int TabSize
        {
            get => Get<int>(nameof(TabSize));
            set => Set(nameof(TabSize), value);
        }

        public bool InsertSpaces
        {
            get => Get<bool>(nameof(InsertSpaces));
            set => Set(nameof(InsertSpaces), value);
        }

        public bool ShowWhitespace
        {
            get => Get<bool>(nameof(ShowWhitespace));
            set => Set(nameof(ShowWhitespace), value);
        }

        public Font CodeFont
        {
            get => Get<Font>(nameof(CodeFont));
            set => Set(nameof(CodeFont), value);
        }

        public XSpellChecker? SpellChecker
        {
            get => Get<XSpellChecker>(nameof(SpellChecker));
            set => Set(nameof(SpellChecker), value);
        }

        public CodeSpellCheckScope SpellCheckScope
        {
            get => Get<CodeSpellCheckScope>(nameof(SpellCheckScope));
            set => Set(nameof(SpellCheckScope), value);
        }

        public bool AutoComplete
        {
            get => Get<bool>(nameof(AutoComplete));
            set => Set(nameof(AutoComplete), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                P(nameof(Language), "Language", "Behavior"),
                P(nameof(CodeFont), "Font"),
                P(nameof(ShowLineNumbers), "Line numbers"),
                P(nameof(ShowWhitespace), "Show whitespace"),
                P(nameof(TabSize), "Tab size", "Behavior"),
                P(nameof(InsertSpaces), "Insert spaces", "Behavior"),
                P(nameof(ReadOnly), "Read only", "Behavior"),
                P(nameof(AutoComplete), "IntelliSense (auto-complete)", "Behavior"),
                P(nameof(SpellChecker), "Spell checker (comments, strings)", "Spelling"),
                P(nameof(SpellCheckScope), "Spell check", "Spelling")
            };
        }
    }
}
