namespace XUI.Charts;

public partial class XDigitalGauge
{
    private readonly record struct Cell(int Mask, bool Dot, bool Colon);
}
