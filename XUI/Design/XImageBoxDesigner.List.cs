using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Controls;

namespace XUI.Design;

public partial class XImageBoxDesigner
{
    private sealed class List : XActionList
    {
        public Image? Image
        {
            get => Get<Image>(nameof(Image));
            set => Set(nameof(Image), value);
        }

        public ImageBoxSizeMode SizeMode
        {
            get => Get<ImageBoxSizeMode>(nameof(SizeMode));
            set => Set(nameof(SizeMode), value);
        }

        public ImageBoxBackground BackgroundStyle
        {
            get => Get<ImageBoxBackground>(nameof(BackgroundStyle));
            set => Set(nameof(BackgroundStyle), value);
        }

        public ImageInterpolation Interpolation
        {
            get => Get<ImageInterpolation>(nameof(Interpolation));
            set => Set(nameof(Interpolation), value);
        }

        public bool AllowZoom
        {
            get => Get<bool>(nameof(AllowZoom));
            set => Set(nameof(AllowZoom), value);
        }

        public bool AllowPan
        {
            get => Get<bool>(nameof(AllowPan));
            set => Set(nameof(AllowPan), value);
        }

        public bool ShowImageInfo
        {
            get => Get<bool>(nameof(ShowImageInfo));
            set => Set(nameof(ShowImageInfo), value);
        }

        public XUI.Drawing.CornerShape CornerShape
        {
            get => Get<XUI.Drawing.CornerShape>(nameof(CornerShape));
            set => Set(nameof(CornerShape), value);
        }

        public int CornerRadius
        {
            get => Get<int>(nameof(CornerRadius));
            set => Set(nameof(CornerRadius), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                P(nameof(Image), "Image"),
                P(nameof(SizeMode), "Size mode"),
                P(nameof(BackgroundStyle), "Transparency background"),
                P(nameof(Interpolation), "Scaling quality"),
                P(nameof(CornerShape), "Corner shape"),
                P(nameof(CornerRadius), "Corner radius"),
                P(nameof(AllowZoom), "Wheel zoom", "Behavior"),
                P(nameof(AllowPan), "Drag to pan", "Behavior"),
                P(nameof(ShowImageInfo), "Show info overlay", "Behavior")
            };
        }
    }
}
