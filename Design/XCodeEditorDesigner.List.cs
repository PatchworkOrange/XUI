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
            get
            {
                return Get<string>("Language");
            }
            set
            {
                Set("Language", value);
            }
        }

        public bool ShowLineNumbers
        {
            get
            {
                return Get<bool>("ShowLineNumbers");
            }
            set
            {
                Set("ShowLineNumbers", value);
            }
        }

        public bool ReadOnly
        {
            get
            {
                return Get<bool>("ReadOnly");
            }
            set
            {
                Set("ReadOnly", value);
            }
        }

        public int TabSize
        {
            get
            {
                return Get<int>("TabSize");
            }
            set
            {
                Set("TabSize", value);
            }
        }

        public bool InsertSpaces
        {
            get
            {
                return Get<bool>("InsertSpaces");
            }
            set
            {
                Set("InsertSpaces", value);
            }
        }

        public bool ShowWhitespace
        {
            get
            {
                return Get<bool>("ShowWhitespace");
            }
            set
            {
                Set("ShowWhitespace", value);
            }
        }

        public Font CodeFont
        {
            get
            {
                return Get<Font>("CodeFont");
            }
            set
            {
                Set("CodeFont", value);
            }
        }

        public XSpellChecker? SpellChecker
        {
            get
            {
                return Get<XSpellChecker>("SpellChecker");
            }
            set
            {
                Set("SpellChecker", value);
            }
        }

        public CodeSpellCheckScope SpellCheckScope
        {
            get
            {
                return Get<CodeSpellCheckScope>("SpellCheckScope");
            }
            set
            {
                Set("SpellCheckScope", value);
            }
        }

        public bool AutoComplete
        {
            get
            {
                return Get<bool>("AutoComplete");
            }
            set
            {
                Set("AutoComplete", value);
            }
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                XActionList.P("Language", "Language", "Behavior"),
                XActionList.P("CodeFont", "Font"),
                XActionList.P("ShowLineNumbers", "Line numbers"),
                XActionList.P("ShowWhitespace", "Show whitespace"),
                XActionList.P("TabSize", "Tab size", "Behavior"),
                XActionList.P("InsertSpaces", "Insert spaces", "Behavior"),
                XActionList.P("ReadOnly", "Read only", "Behavior"),
                XActionList.P("AutoComplete", "IntelliSense (auto-complete)", "Behavior"),
                XActionList.P("SpellChecker", "Spell checker (comments, strings)", "Spelling"),
                XActionList.P("SpellCheckScope", "Spell check", "Spelling")
            };
        }
    }
}
