namespace XUI.Grid;

internal sealed partial class GridFilterPopup
{
    internal sealed class ValueItem(string text, int count, bool isChecked)
    {
        public string Text = text;
        public int Count = count;
        public bool Checked = isChecked;
    }
}
