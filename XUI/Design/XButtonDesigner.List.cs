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
        private XButton B => Target<XButton>();

        public string Text
        {
            get => Get<string>(nameof(Text));
            set => Set(nameof(Text), value);
        }

        public ButtonStyle Style
        {
            get => Get<ButtonStyle>(nameof(Style));
            set => Set(nameof(Style), value);
        }

        public XUI.Drawing.CornerShape CornerShape
        {
            get => Get<XUI.Drawing.CornerShape>(nameof(CornerShape));
            set => Set(nameof(CornerShape), value);
        }

        public int AnimationDuration
        {
            get => Get<int>(nameof(AnimationDuration));
            set => Set(nameof(AnimationDuration), value);
        }

        public int CornerRadius
        {
            get => Get<int>(nameof(CornerRadius));
            set => Set(nameof(CornerRadius), value);
        }

        public int BorderWidth
        {
            get => Get<int>(nameof(BorderWidth));
            set => Set(nameof(BorderWidth), value);
        }

        public Image? Image
        {
            get => Get<Image>(nameof(Image));
            set => Set(nameof(Image), value);
        }

        [TypeConverter(typeof(GlyphNameConverter))]
        public string Glyph
        {
            get => Get<string>(nameof(Glyph));
            set => Set(nameof(Glyph), value);
        }

        public TextImageRelation TextImageRelation
        {
            get => Get<TextImageRelation>(nameof(TextImageRelation));
            set => Set(nameof(TextImageRelation), value);
        }

        public bool GradientEnabled
        {
            get => Get<bool>(nameof(GradientEnabled));
            set => Set(nameof(GradientEnabled), value);
        }

        public Color GradientEndColor
        {
            get => Get<Color>(nameof(GradientEndColor));
            set => Set(nameof(GradientEndColor), value);
        }

        public bool IsToggle
        {
            get => Get<bool>(nameof(IsToggle));
            set => Set(nameof(IsToggle), value);
        }

        public DialogResult DialogResult
        {
            get => Get<DialogResult>(nameof(DialogResult));
            set => Set(nameof(DialogResult), value);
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
                P(nameof(Text), "Text"),
                P(nameof(Style), "Style"),
                P(nameof(CornerShape), "Corner shape"),
                P(nameof(CornerRadius), "Corner radius"),
                P(nameof(BorderWidth), "Border width"),
                P(nameof(Image), "Image"),
                P(nameof(Glyph), "Glyph (icon)"),
                P(nameof(TextImageRelation), "Image position"),
                new DesignerActionHeaderItem("Colors"),
                P(nameof(NormalFill), "Fill", "Colors"),
                P(nameof(HoverFill), "Hover fill", "Colors"),
                P(nameof(PressedFill), "Pressed fill", "Colors"),
                P(nameof(NormalText), "Text color", "Colors"),
                P(nameof(GradientEnabled), "Gradient", "Colors"),
                P(nameof(GradientEndColor), "Gradient end", "Colors"),
                M("ResetColors", "Reset colors to theme", "Colors"),
                new DesignerActionHeaderItem("Behavior"),
                P(nameof(AnimationDuration), "Animation (ms)", "Behavior"),
                P(nameof(IsToggle), "Toggle button", "Behavior"),
                P(nameof(DialogResult), "Dialog result", "Behavior")
            };
        }
    }
}
