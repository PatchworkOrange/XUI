namespace XUI.Ribbon;

internal sealed partial class CheckOutline
{
    public sealed record Row(object? Tag, int Level, string Text, Image? Image, bool Checked)
    {
        public bool Checked { get; set; } = Checked;
    }
}
