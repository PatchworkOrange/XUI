using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using XUI.Controls;
using XUI.Forms;

namespace XUI.Pdf;

public sealed partial class PdfSignatureDialog : XForm
{
    private Mode _mode = Mode.Draw;

    private Bitmap? _loaded;

    public static readonly string[] ScriptFonts = new string[9] {
        "Segoe Script",
        "Lucida Handwriting",
        "Ink Free",
        "Brush Script MT",
        "Segoe Print",
        "Freestyle Script",
        "Mistral",
        "Bradley Hand ITC",
        "Kristen ITC" };

    public Bitmap? Result { get; private set; }

    private Color InkColor => _blue.Checked ? Color.FromArgb(24, 55, 150) : Color.FromArgb(20, 20, 24);

    public PdfSignatureDialog()
    {
        InitializeComponent();
        foreach (string item in ScriptFonts.Where((string f) => FontFamily.Families.Any((FontFamily x) => x.Name == f)))
        {
            _font.Items.Add(item);
        }

        if (_font.Items.Count == 0)
        {
            _font.Items.Add("Segoe UI");
        }

        _font.SelectedIndex = 0;
        _pad.PaintOverlay = PaintPreview;
        SetMode(Mode.Draw);
    }

    public PdfSignatureDialog(Font font)
        : this()
    {
        Font = font;
    }

    private void DrawButton_Click(object? sender, EventArgs e)
    {
        SetMode(Mode.Draw);
    }

    private void TypeButton_Click(object? sender, EventArgs e)
    {
        SetMode(Mode.Type);
    }

    private void ImageButton_Click(object? sender, EventArgs e)
    {
        SetMode(Mode.Image);
    }

    private void BlackButton_Click(object? sender, EventArgs e)
    {
        _black.Checked = true;
        _blue.Checked = false;
        _pad.Ink = InkColor;
    }

    private void BlueButton_Click(object? sender, EventArgs e)
    {
        _blue.Checked = true;
        _black.Checked = false;
        _pad.Ink = InkColor;
    }

    private void Preview_Changed(object? sender, EventArgs e)
    {
        _pad?.Invalidate();
    }

    private void ClearButton_Click(object? sender, EventArgs e)
    {
        _pad.Strokes.Clear();
        _name.Text = "";
        _loaded?.Dispose();
        _loaded = null;
        _pad.Invalidate();
    }

    private void OpenButton_Click(object? sender, EventArgs e)
    {
        LoadPicture();
    }

    private void OkButton_Click(object? sender, EventArgs e)
    {
        Result = Build();
        if (Result != null)
        {
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    public static Bitmap? Create(IWin32Window? owner, Font font)
    {
        using PdfSignatureDialog pdfSignatureDialog = new PdfSignatureDialog(font);
        return (pdfSignatureDialog.ShowDialog(owner) == DialogResult.OK) ? pdfSignatureDialog.Result : null;
    }

    private void SetMode(Mode mode)
    {
        _mode = mode;
        _draw.Checked = mode == Mode.Draw;
        _type.Checked = mode == Mode.Type;
        _image.Checked = mode == Mode.Image;
        XTextBox name = _name;
        bool visible = (_font.Visible = mode == Mode.Type);
        name.Visible = visible;
        XButton open = _open;
        visible = (_whiteOut.Visible = mode == Mode.Image);
        open.Visible = visible;
        XButton black = _black;
        visible = (_blue.Visible = mode != Mode.Image);
        black.Visible = visible;
        _pad.Drawing = mode == Mode.Draw;
        int num = _draw.Bottom + LogicalToDeviceUnits(12);
        _pad.Top = ((mode == Mode.Draw) ? num : (num + LogicalToDeviceUnits(44)));
        _pad.Height = ((mode == Mode.Draw) ? LogicalToDeviceUnits(220) : LogicalToDeviceUnits(176));
        _pad.Invalidate();
        if (mode == Mode.Type)
        {
            _name.Focus();
        }
    }

    private void LoadPicture()
    {
        using OpenFileDialog openFileDialog = new OpenFileDialog
        {
            Filter = "Pictures|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|All files|*.*"
        };
        if (openFileDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            using Image original = Image.FromFile(openFileDialog.FileName);
            _loaded?.Dispose();
            _loaded = new Bitmap(original);
        }
        catch (Exception ex) when (ex is OutOfMemoryException || ex is ArgumentException || ex is IOException)
        {
            XMessageBox.Show("That file isn't a picture this computer can read.", "Signature");
        }

        _pad.Invalidate();
    }

    private void PaintPreview(Graphics g, Rectangle r)
    {
        if (_mode == Mode.Type && _name.Text.Trim().Length > 0)
        {
            using (Font font = FitFont(g, _name.Text.Trim(), r))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                using SolidBrush brush = new SolidBrush(InkColor);
                using StringFormat format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.DrawString(_name.Text.Trim(), font, brush, r, format);
                return;
            }
        }

        if (_mode == Mode.Image && _loaded != null)
        {
            using (Bitmap bitmap = (_whiteOut.Checked ? RemoveWhite(_loaded) : new Bitmap(_loaded)))
            {
                float num = Math.Min((float)r.Width / (float)bitmap.Width, (float)r.Height / (float)bitmap.Height) * 0.9f;
                RectangleF rect = new RectangleF(
                    (float)r.Left + ((float)r.Width - (float)bitmap.Width * num) / 2f,
                    (float)r.Top + ((float)r.Height - (float)bitmap.Height * num) / 2f,
                    (float)bitmap.Width * num,
                    (float)bitmap.Height * num);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(bitmap, rect);
                return;
            }
        }

        if (_mode != Mode.Draw)
        {
            TextRenderer.DrawText(
                g,
                (_mode == Mode.Type) ? "Type your name above" : "Open a picture of your signature",
                Font,
                r,
                Color.Gray,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private Font FitFont(Graphics g, string text, Rectangle r)
    {
        string familyName = _font.SelectedItem as string ?? Font.FontFamily.Name;
        for (float num = (float)r.Height * 0.45f; num > 8f; num *= 0.9f)
        {
            Font font = new Font(familyName, num, FontStyle.Regular, GraphicsUnit.Pixel);
            if (g.MeasureString(text, font).Width <= (float)r.Width * 0.9f)
            {
                return font;
            }

            font.Dispose();
        }

        return new Font(familyName, 8f, FontStyle.Regular, GraphicsUnit.Pixel);
    }

    internal static Bitmap RemoveWhite(Bitmap src)
    {
        Bitmap bitmap = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height));
        }

        BitmapData bitmapData = bitmap.LockBits(
            new Rectangle(0, 0, bitmap.Width, bitmap.Height),
            ImageLockMode.ReadWrite,
            PixelFormat.Format32bppArgb);
        try
        {
            byte[] array = new byte[bitmap.Width * 4];
            for (int i = 0; i < bitmap.Height; i++)
            {
                Marshal.Copy(bitmapData.Scan0 + i * bitmapData.Stride, array, 0, array.Length);
                for (int j = 0; j < bitmap.Width; j++)
                {
                    int num = j * 4;
                    int num2 = (array[num] + array[num + 1] + array[num + 2]) / 3;
                    int val = ((num2 < 235) ? ((num2 <= 160) ? 255 : ((235 - num2) * 255 / 75)) : 0);
                    array[num + 3] = (byte)Math.Min(array[num + 3], val);
                }

                Marshal.Copy(array, 0, bitmapData.Scan0 + i * bitmapData.Stride, array.Length);
            }
        }
        finally
        {
            bitmap.UnlockBits(bitmapData);
        }

        return bitmap;
    }

    internal Bitmap? Build()
    {
        Rectangle rectangle = new Rectangle(0, 0, _pad.Width * 3, _pad.Height * 3);
        Bitmap bitmap;
        if (_mode == Mode.Draw)
        {
            if (_pad.Strokes.All((List<PointF> s) => s.Count == 0))
            {
                return null;
            }

            bitmap = new Bitmap(rectangle.Width, rectangle.Height, PixelFormat.Format32bppArgb);
            using Graphics graphics = Graphics.FromImage(bitmap);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using Pen pen = new Pen(InkColor, _pad.PenWidth * 3f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
            foreach (List<PointF> item in _pad.Strokes.Where((List<PointF> s) => s.Count > 0))
            {
                if (item.Count == 1)
                {
                    graphics.FillEllipse(
                        new SolidBrush(InkColor),
                        item[0].X * 3f - pen.Width / 2f,
                        item[0].Y * 3f - pen.Width / 2f,
                        pen.Width,
                        pen.Width);
                    continue;
                }

                graphics.DrawCurve(pen, item.Select((PointF p) => new PointF(p.X * 3f, p.Y * 3f)).ToArray(), 0.4f);
            }
        }
        else if (_mode == Mode.Type)
        {
            if (_name.Text.Trim().Length == 0)
            {
                return null;
            }

            bitmap = new Bitmap(rectangle.Width, rectangle.Height, PixelFormat.Format32bppArgb);
            using Graphics graphics2 = Graphics.FromImage(bitmap);
            using Font font = FitFont(graphics2, _name.Text.Trim(), rectangle);
            graphics2.TextRenderingHint = TextRenderingHint.AntiAlias;
            using SolidBrush brush = new SolidBrush(InkColor);
            using StringFormat format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            graphics2.DrawString(_name.Text.Trim(), font, brush, rectangle, format);
        }
        else
        {
            if (_loaded == null)
            {
                return null;
            }

            bitmap = (_whiteOut.Checked ? RemoveWhite(_loaded) : new Bitmap(_loaded));
        }

        Bitmap bitmap2 = Trim(bitmap);
        if (bitmap2 != bitmap)
        {
            bitmap.Dispose();
        }

        return bitmap2;
    }

    internal static Bitmap Trim(Bitmap bmp)
    {
        int num = bmp.Width;
        int num2 = bmp.Height;
        int num3 = -1;
        int num4 = -1;
        BitmapData bitmapData = bmp.LockBits(
            new Rectangle(0, 0, bmp.Width, bmp.Height),
            ImageLockMode.ReadOnly,
            PixelFormat.Format32bppArgb);
        try
        {
            byte[] array = new byte[bmp.Width * 4];
            for (int i = 0; i < bmp.Height; i++)
            {
                Marshal.Copy(bitmapData.Scan0 + i * bitmapData.Stride, array, 0, array.Length);
                for (int j = 0; j < bmp.Width; j++)
                {
                    if (array[j * 4 + 3] > 16)
                    {
                        if (j < num)
                        {
                            num = j;
                        }

                        if (j > num3)
                        {
                            num3 = j;
                        }

                        if (i < num2)
                        {
                            num2 = i;
                        }

                        if (i > num4)
                        {
                            num4 = i;
                        }
                    }
                }
            }
        }
        finally
        {
            bmp.UnlockBits(bitmapData);
        }

        if (num3 < 0)
        {
            return bmp;
        }

        int num5 = Math.Max(2, Math.Min(bmp.Width, bmp.Height) / 60);
        Rectangle rect = Rectangle.FromLTRB(
            Math.Max(0, num - num5),
            Math.Max(0, num2 - num5),
            Math.Min(bmp.Width, num3 + num5 + 1),
            Math.Min(bmp.Height, num4 + num5 + 1));
        return bmp.Clone(rect, PixelFormat.Format32bppArgb);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _loaded?.Dispose();
        }

        base.Dispose(disposing);
    }
}
