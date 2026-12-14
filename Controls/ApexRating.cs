using System.ComponentModel;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A themed star-rating control: click or drag to set a value (optionally in half steps), hover shows a preview.
/// Uses icon-font glyphs so it scales crisply; timer-free.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[Design.SmartTag(nameof(Value), nameof(Maximum), nameof(AllowHalf), nameof(ReadOnly), nameof(ItemSize))]
[Description("Star rating control with optional half steps, hover preview and themed colours.")]
public class XRating : XControl
{
    private int _max = 5;
    private int _itemSize = 24;
    private double _value;
    private double _hover = -1;
    private bool _allowHalf;
    private bool _readOnly;
    private Color _onColor;
    private Color _offColor;
    private string _onGlyph = "E735";
    private string _offGlyph = "E734"; // FavoriteStarFill / FavoriteStar

    public XRating()
    {
        AnimationDuration = 0;
        Size = new Size(24 * 5 + 8, 32);
    }

    protected override Size DefaultSize => new(24 * 5 + 8, 32);

    public event EventHandler? ValueChanged;

    [Category("Behavior"), DefaultValue(5)]
    public int Maximum
    {
        get => _max;
        set
        {
            _max = Math.Clamp(value, 1, 20);
            _value = Math.Min(_value, _max);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(0.0)]
    public double Value
    {
        get => _value;
        set
        {
            double v = Math.Clamp(_allowHalf ? Math.Round(value * 2) / 2 : Math.Round(value), 0, _max);
            if (Math.Abs(v - _value) < 1e-9)
            {
                return;
            }

            _value = v;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool AllowHalf
    {
        get => _allowHalf;
        set
        {
            _allowHalf = value;
            Value = _value;
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool ReadOnly
    {
        get => _readOnly;
        set
        {
            _readOnly = value;
            Cursor = value ? Cursors.Default : Cursors.Hand;
        }
    }

    [Category("Appearance"), DefaultValue(24)]
    public int ItemSize
    {
        get => _itemSize;
        set
        {
            _itemSize = Math.Clamp(value, 8, 128);
            Invalidate();
        }
    }

    [Category("Appearance")]
    public Color OnColor
    {
        get => _onColor;
        set
        {
            _onColor = value;
            Invalidate();
        }
    }

    [Category("Appearance")]
    public Color OffColor
    {
        get => _offColor;
        set
        {
            _offColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeOnColor() => !_onColor.IsEmpty;
    private bool ShouldSerializeOffColor() => !_offColor.IsEmpty;
    private void ResetOnColor() => OnColor = Color.Empty;
    private void ResetOffColor() => OffColor = Color.Empty;

    [Category("Appearance"), DefaultValue("E735")]
    public string FilledGlyph
    {
        get => _onGlyph;
        set
        {
            _onGlyph = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue("E734")]
    public string EmptyGlyph
    {
        get => _offGlyph;
        set
        {
            _offGlyph = value ?? "";
            Invalidate();
        }
    }

    private int Size1 => S(_itemSize);

    private double ValueAt(int x)
    {
        double raw = (double)x / Math.Max(1, Size1);
        double v = _allowHalf ? Math.Ceiling(raw * 2) / 2 : Math.Ceiling(raw);
        return Math.Clamp(v, 0, _max);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        Color on = _onColor.Or(t.Warning);
        Color off = _offColor.Or(ColorUtil.WithAlpha(t.Text, 60));
        double shown = _hover >= 0 ? _hover : _value;
        int sz = Size1;
        for (int i = 0; i < _max; i++)
        {
            var cell = new Rectangle(i * sz, (Height - sz) / 2, sz, sz);
            GlyphPainter.Draw(g, _offGlyph, cell, off, sz * 0.9f);
            double fill = Math.Clamp(shown - i, 0, 1);
            if (fill <= 0)
            {
                continue;
            }

            if (fill >= 1)
            {
                GlyphPainter.Draw(g, _onGlyph, cell, on, sz * 0.9f);
            }
            else
            {
                var state = g.Save();
                g.SetClip(
                    new Rectangle(cell.X, cell.Y, (int)(cell.Width * fill), cell.Height),
                    System.Drawing.Drawing2D.CombineMode.Intersect);
                GlyphPainter.Draw(g, _onGlyph, cell, on, sz * 0.9f);
                g.Restore(state);
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_readOnly)
        {
            return;
        }

        double v = ValueAt(e.X);
        if (Math.Abs(v - _hover) > 1e-9)
        {
            _hover = v;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hover >= 0)
        {
            _hover = -1;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_readOnly || e.Button != MouseButtons.Left)
        {
            return;
        }

        double v = ValueAt(e.X);
        Value = Math.Abs(v - _value) < 1e-9 ? 0 : v; // click the current value again to clear
    }
}
