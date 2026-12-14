namespace XUI.Icons;

public partial class XIconProvider
{
    private sealed class Entry
    {
        public string Glyph = "";
        public Color Color = Color.Empty;
        public Image? Generated;
    }
}
