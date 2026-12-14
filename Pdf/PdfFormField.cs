namespace XUI.Pdf;

public sealed record PdfFormField
{
    public string Name { get; set; } = "";

    public PdfFieldKind Kind
 { get; set; }

    public string Value { get; set; } = "";

    public string DefaultValue { get; set; } = "";

    public IReadOnlyList<string> Options { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> ExportValues { get; set; } = Array.Empty<string>();

    public bool IsReadOnly
 { get; set; }

    public bool IsRequired
 { get; set; }

    public bool IsMultiline
 { get; set; }

    public bool IsPassword
 { get; set; }

    public bool IsEditable
 { get; set; }

    public int MaxLength
 { get; set; }

    public float FontSize
 { get; set; }

    public HorizontalAlignment Alignment
 { get; set; }

    public string ToolTip { get; set; } = "";

    public IReadOnlyList<PdfFieldWidget> Widgets { get; set; } = Array.Empty<PdfFieldWidget>();

    internal PdfRef? Ref
 { get; set; }

    internal string DA { get; set; } = "";

    public bool IsChecked
    {
        get
        {
            PdfFieldKind kind = Kind;
            return (kind == PdfFieldKind.CheckBox || kind == PdfFieldKind.RadioButton) && Value.Length > 0 && Value != "Off";
        }
    }

    public bool IsFillable
    {
        get
        {
            int result;
            if (!IsReadOnly)
            {
                PdfFieldKind kind = Kind;
                result = ((kind != PdfFieldKind.PushButton && kind != PdfFieldKind.Signature) ? 1 : 0);
            }
            else
            {
                result = 0;
            }

            return (byte)result != 0;
        }
    }
}
