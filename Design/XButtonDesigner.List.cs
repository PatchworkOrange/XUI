using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Controls;
using XUI.Icons;

namespace XUI.Design;

public partial class XButtonDesigner
{
    private sealed class List : XActionList
    {
        private XButton B => (XButton)Component;

        public string Text
        {
            get
            {
                return Get<string>("Text");
            }
            set
            {
                Set("Text", value);
            }
        }

        public ButtonStyle Style
        {
            get
            {
                return Get<ButtonStyle>("Style");
            }
            set
            {
                Set("Style", value);
            }
        }

        public int CornerRadius
        {
            get
            {
                return Get<int>("CornerRadius");
            }
            set
            {
                Set("CornerRadius", value);
            }
        }

        public int BorderWidth
        {
            get
            {
                return Get<int>("BorderWidth");
            }
            set
            {
                Set("BorderWidth", value);
            }
        }

        public Image? Image
        {
            get
            {
                return Get<Image>("Image");
            }
            set
            {
                Set("Image", value);
            }
        }

        [TypeConverter(typeof(GlyphNameConverter))]
        public string Glyph
        {
            get
            {
                return Get<string>("Glyph");
            }
            set
            {
                Set("Glyph", value);
            }
        }

        public TextImageRelation TextImageRelation
        {
            get
            {
                return Get<TextImageRelation>("TextImageRelation");
            }
            set
            {
                Set("TextImageRelation", value);
            }
        }

        public bool GradientEnabled
        {
            get
            {
                return Get<bool>("GradientEnabled");
            }
            set
            {
                Set("GradientEnabled", value);
            }
        }

        public Color GradientEndColor
        {
            get
            {
                return Get<Color>("GradientEndColor");
            }
            set
            {
                Set("GradientEndColor", value);
            }
        }

        public bool IsToggle
        {
            get
            {
                return Get<bool>("IsToggle");
            }
            set
            {
                Set("IsToggle", value);
            }
        }

        public DialogResult DialogResult
        {
            get
            {
                return Get<DialogResult>("DialogResult");
            }
            set
            {
                Set("DialogResult", value);
            }
        }

        public Color NormalFill
        {
            get
            {
                return B.FillColors.Normal;
            }
            set
            {
                Change("FillColors", () =>
                {
                    B.FillColors.Normal = value;
                });
            }
        }

        public Color HoverFill
        {
            get
            {
                return B.FillColors.Hover;
            }
            set
            {
                Change("FillColors", () =>
                {
                    B.FillColors.Hover = value;
                });
            }
        }

        public Color PressedFill
        {
            get
            {
                return B.FillColors.Pressed;
            }
            set
            {
                Change("FillColors", () =>
                {
                    B.FillColors.Pressed = value;
                });
            }
        }

        public Color NormalText
        {
            get
            {
                return B.TextColors.Normal;
            }
            set
            {
                Change("TextColors", () =>
                {
                    B.TextColors.Normal = value;
                });
            }
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public void ResetColors()
        {
            Change("FillColors", B.FillColors.Reset);
            Change("TextColors", B.TextColors.Reset);
            Change("BorderColors", B.BorderColors.Reset);
            RefreshPanel();
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                new DesignerActionHeaderItem("Appearance"),
                XActionList.P("Text", "Text"),
                XActionList.P("Style", "Style"),
                XActionList.P("CornerRadius", "Corner radius"),
                XActionList.P("BorderWidth", "Border width"),
                XActionList.P("Image", "Image"),
                XActionList.P("Glyph", "Glyph (icon)"),
                XActionList.P("TextImageRelation", "Image position"),
                new DesignerActionHeaderItem("Colors"),
                XActionList.P("NormalFill", "Fill", "Colors"),
                XActionList.P("HoverFill", "Hover fill", "Colors"),
                XActionList.P("PressedFill", "Pressed fill", "Colors"),
                XActionList.P("NormalText", "Text color", "Colors"),
                XActionList.P("GradientEnabled", "Gradient", "Colors"),
                XActionList.P("GradientEndColor", "Gradient end", "Colors"),
                M("ResetColors", "Reset colors to theme", "Colors"),
                new DesignerActionHeaderItem("Behavior"),
                XActionList.P("IsToggle", "Toggle button", "Behavior"),
                XActionList.P("DialogResult", "Dialog result", "Behavior")
            };
        }
    }
}
