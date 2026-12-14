namespace XUI.Controls;

public static partial class TearOffMenus
{
    internal sealed class TearOffStripItem : ToolStripMenuItem
    {
        public TearOffStripItem()
        {
            Text = "----------------";
            AutoSize = false;
            Height = 10;
            Margin = Padding.Empty;
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (Owner is ToolStripDropDown dd)
            {
                var loc = dd.Bounds.Location;
                CloseChain(dd);
                TearOff(dd, new Point(loc.X + 10, loc.Y + 10));
            }
        }
    }
}
