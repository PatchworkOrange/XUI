using System.ComponentModel;
using System.Drawing.Design;
using System.Windows.Forms.Design;
using XUI.Icons;
using XUI.Navigation;

namespace XUI.Design;

public partial class GlyphEditor : UITypeEditor
{
    public override bool IsDropDownResizable => true;

    public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext? context)
    {
        return UITypeEditorEditStyle.DropDown;
    }

    public override object? EditValue(ITypeDescriptorContext? context, IServiceProvider provider, object? value)
    {
        if (!(provider?.GetService(typeof(IWindowsFormsEditorService)) is IWindowsFormsEditorService windowsFormsEditorService))
        {
            return value;
        }

        string text = (value as string) ?? "";
        using GlyphDropDown glyphDropDown = new GlyphDropDown(text, windowsFormsEditorService);
        windowsFormsEditorService.DropDownControl(glyphDropDown);
        if (glyphDropDown.BrowseAll)
        {
            using (XIconPickerDialog xIconPickerDialog = new XIconPickerDialog(text))
            {
                return (windowsFormsEditorService.ShowDialog(xIconPickerDialog) == DialogResult.OK) ? xIconPickerDialog.Glyph : value;
            }
        }

        return glyphDropDown.Committed ? glyphDropDown.Result : value;
    }

    public override bool GetPaintValueSupported(ITypeDescriptorContext? context)
    {
        return true;
    }

    public override void PaintValue(PaintValueEventArgs e)
    {
        string text = GlyphPainter.Resolve(e.Value as string);
        if (text.Length != 0)
        {
            Rectangle bounds = e.Bounds;
            using (SolidBrush brush = new SolidBrush(SystemColors.Window))
            {
                e.Graphics.FillRectangle(brush, bounds);
            }

            GlyphPainter.Draw(e.Graphics, text, bounds, SystemColors.WindowText, Math.Max(8, bounds.Height - 2));
        }
    }
}
