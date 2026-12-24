using System.Globalization;

namespace XUI.Grid;

public partial class XGrid
{
    private sealed partial class SortKey
    {
        private enum Kind
        {
            Long,
            Double,
            Decimal,
            Rank,
            Object
        }
    }
}
