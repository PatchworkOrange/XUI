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
            get
            {
                return Get<Image>("Image");
            }
            set
            {
                Set("Image", value);
            }
        }

        public ImageBoxSizeMode SizeMode
        {
            get
            {
                return Get<ImageBoxSizeMode>("SizeMode");
            }
            set
            {
                Set("SizeMode", value);
            }
        }

        public ImageBoxBackground BackgroundStyle
        {
            get
            {
                return Get<ImageBoxBackground>("BackgroundStyle");
            }
            set
            {
                Set("BackgroundStyle", value);
            }
        }

        public ImageInterpolation Interpolation
        {
            get
            {
                return Get<ImageInterpolation>("Interpolation");
            }
            set
            {
                Set("Interpolation", value);
            }
        }

        public bool AllowZoom
        {
            get
            {
                return Get<bool>("AllowZoom");
            }
            set
            {
                Set("AllowZoom", value);
            }
        }

        public bool AllowPan
        {
            get
            {
                return Get<bool>("AllowPan");
            }
            set
            {
                Set("AllowPan", value);
            }
        }

        public bool ShowImageInfo
        {
            get
            {
                return Get<bool>("ShowImageInfo");
            }
            set
            {
                Set("ShowImageInfo", value);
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

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                XActionList.P("Image", "Image"),
                XActionList.P("SizeMode", "Size mode"),
                XActionList.P("BackgroundStyle", "Transparency background"),
                XActionList.P("Interpolation", "Scaling quality"),
                XActionList.P("CornerRadius", "Corner radius"),
                XActionList.P("AllowZoom", "Wheel zoom", "Behavior"),
                XActionList.P("AllowPan", "Drag to pan", "Behavior"),
                XActionList.P("ShowImageInfo", "Show info overlay", "Behavior")
            };
        }
    }
}
