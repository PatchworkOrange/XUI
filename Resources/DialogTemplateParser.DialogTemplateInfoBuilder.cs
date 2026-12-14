namespace XUI.Resources;

public static partial class DialogTemplateParser
{
    private sealed class DialogTemplateInfoBuilder
    {
        public uint Style
 { get; set; }

        public uint ExStyle
 { get; set; }

        public short X
 { get; set; }

        public short Y
 { get; set; }

        public short Cx
 { get; set; }

        public short Cy
 { get; set; }

        public string Caption { get; set; } = "";

        public string? MenuName
 { get; set; }

        public string? ClassName
 { get; set; }

        public List<DialogItemInfo> Items { get; } = [];

        public DialogTemplateInfo Build() => new()
        {
            Style = Style,
            ExStyle = ExStyle,
            X = X,
            Y = Y,
            Cx = Cx,
            Cy = Cy,
            Caption = Caption,
            MenuName = MenuName,
            ClassName = ClassName,
            Items = Items,
        };
    }
}
