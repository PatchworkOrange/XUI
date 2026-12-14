using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace XUI.Imaging;

/// <summary>
/// Eve's self-portrait, drawn by code: a flat-illustration portrait (auburn
/// hair, teal eyes, rust sweater, "E" pendant, cut-corner border in her
/// theme) rendered to a PNG, plus a talking loop — frames with a moving
/// mouth, a blink and a gentle bob — saved as an animated GIF she plays
/// in an image box while she speaks. Assets are generated once into the
/// caller's folder (Eve keeps hers under Data\avatar).
/// </summary>
public static class EveAvatar
{
    public const string PortraitFileName = "eve-portrait.png";
    public const string TalkingFileName = "eve-talking-v2.gif"; // v2: v1 frames were row-flipped

    /// <summary>
    /// Generates (once) and returns the portrait PNG + talking GIF paths in <paramref name="directory"/>.
    /// </summary>
    public static (string PortraitPath, string TalkingPath) EnsureAssets(string directory)
    {
        Directory.CreateDirectory(directory);
        string portrait = Path.Combine(directory, PortraitFileName);
        string talking = Path.Combine(directory, TalkingFileName);
        if (File.Exists(portrait) && new FileInfo(portrait).Length > 4096
            && File.Exists(talking) && new FileInfo(talking).Length > 4096)
        {
            return (portrait, talking);
        }

        using (var img = Render(640, mouthOpen: 0, eyesClosed: false, bobY: 0))
        {
            img.Save(portrait, ImageFormat.Png);
        }

        var frames = new List<Bitmap>();
        try
        {
            double[] mouthPattern = [0, 0.35, 0.9, 0.25, 0.7, 0.1, 0.85, 0.3, 0, 0.55, 1.0, 0.2, 0.65, 0.15, 0, 0];
            for (int i = 0; i < mouthPattern.Length; i++)
            {
                int bob = (int)Math.Round(Math.Sin(i * Math.PI / 8) * 3);
                frames.Add(Render(480, mouthPattern[i], eyesClosed: i == 9, bobY: bob));
            }

            SaveAnimatedGif(frames, talking);
        }
        finally
        {
            foreach (var frame in frames)
            {
                frame.Dispose();
            }
        }

        return (portrait, talking);
    }

    /// <summary>
    /// Writes a looping GIF89a by hand (modern GDI+ dropped the multi-frame
    /// encoder parameters). One shared 256-colour palette is built from a
    /// quantised histogram of all frames; pixels are emitted as literal LZW
    /// codes in ≤200-pixel runs between CLEAR codes, which keeps the code
    /// size pinned at 9 bits — larger than a textbook compressor, trivially
    /// correct, and only ~250 KB/frame for a local asset.
    /// </summary>
    private static void SaveAnimatedGif(IReadOnlyList<Bitmap> frames, string path)
    {
        try
        {
            WriteGif(frames, path);
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or ArgumentException or IOException)
        {
            // Fall back to a static first frame so she still has a "talking" image.
            frames[0].Save(path, ImageFormat.Gif);
        }
    }

    private static void WriteGif(IReadOnlyList<Bitmap> frames, string path)
    {
        int w = frames[0].Width;
        int h = frames[0].Height;
        var palette = BuildPalette(frames);
        var nearest = BuildNearestMap(palette);

        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            bw.Write("GIF89a"u8);
            bw.Write((ushort)w);
            bw.Write((ushort)h);
            bw.Write((byte)0xF7); // GCT present, 8-bit colour resolution, 256 entries
            bw.Write((byte)0);
            bw.Write((byte)0);
            foreach (var c in palette)
            {
                bw.Write(c.R);
                bw.Write(c.G);
                bw.Write(c.B);
            }

            // NETSCAPE2.0 loop-forever extension.
            bw.Write(new byte[] { 0x21, 0xFF, 0x0B });
            bw.Write("NETSCAPE2.0"u8);
            bw.Write(new byte[] { 0x03, 0x01, 0x00, 0x00, 0x00 });

            foreach (var frame in frames)
            {
                // Graphic Control Extension: disposal=1 (do not dispose), delay 9 (90 ms).
                bw.Write(new byte[] { 0x21, 0xF9, 0x04, 0x04, 0x09, 0x00, 0x00, 0x00 });
                // Image descriptor (no local table — global palette).
                bw.Write((byte)0x2C);
                bw.Write((ushort)0);
                bw.Write((ushort)0);
                bw.Write((ushort)w);
                bw.Write((ushort)h);
                bw.Write((byte)0x00);

                byte[] indices = FrameIndices(frame, nearest);
                bw.Write((byte)8); // LZW minimum code size
                byte[] packed = LzwLiteralCompress(indices);
                for (int offset = 0; offset < packed.Length; offset += 255)
                {
                    int count = Math.Min(255, packed.Length - offset);
                    bw.Write((byte)count);
                    bw.Write(packed, offset, count);
                }

                bw.Write((byte)0); // block terminator
            }

            bw.Write((byte)0x3B); // trailer
        }

        File.WriteAllBytes(path, ms.ToArray());
    }

    private static List<Color> BuildPalette(IReadOnlyList<Bitmap> frames)
    {
        var sums = new Dictionary<int, (long R, long G, long B, long N)>();
        foreach (var frame in frames)
        {
            ForEachPixel(frame, 4, (r, g, b) =>
            {
                int key = ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3);
                var cur = sums.GetValueOrDefault(key);
                sums[key] = (cur.R + r, cur.G + g, cur.B + b, cur.N + 1);
            });
        }

        var top = sums.OrderByDescending(kv => kv.Value.N).Take(256).ToList();
        var palette = top.Select(kv => Color.FromArgb(
            (byte)(kv.Value.R / kv.Value.N), (byte)(kv.Value.G / kv.Value.N), (byte)(kv.Value.B / kv.Value.N))).ToList();
        while (palette.Count < 256)
        {
            palette.Add(Color.Black);
        }

        return palette;
    }

    private static byte[] BuildNearestMap(List<Color> palette)
    {
        var map = new byte[32768];
        for (int key = 0; key < 32768; key++)
        {
            int r = ((key >> 10) & 31) << 3;
            int g = ((key >> 5) & 31) << 3;
            int b = (key & 31) << 3;
            int best = 0;
            long bestDist = long.MaxValue;
            for (int i = 0; i < palette.Count; i++)
            {
                long dr = r - palette[i].R;
                long dg = g - palette[i].G;
                long db = b - palette[i].B;
                long d = dr * dr + dg * dg + db * db;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }

            map[key] = (byte)best;
        }

        return map;
    }

    private static byte[] FrameIndices(Bitmap frame, byte[] nearest)
    {
        var indices = new byte[frame.Width * frame.Height];
        int pos = 0;
        ForEachPixel(frame, 1, (r, g, b) =>
        {
            int key = ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3);
            indices[pos++] = nearest[key];
        });
        return indices;
    }

    private static void ForEachPixel(Bitmap frame, int step, Action<int, int, int> visit)
    {
        var rect = new Rectangle(0, 0, frame.Width, frame.Height);
        var data = frame.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            int strideAbs = Math.Abs(data.Stride);
            var bytes = new byte[strideAbs * frame.Height];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            bool bottomUp = data.Stride < 0;
            for (int y = 0; y < frame.Height; y += step)
            {
                int row = bottomUp ? frame.Height - 1 - y : y; // GDI+ Scan0 starts at the TOP row for positive stride
                int rowOff = row * strideAbs;
                for (int x = 0; x < frame.Width; x += step)
                {
                    int off = rowOff + x * 4; // BGRA
                    visit(bytes[off + 2], bytes[off + 1], bytes[off]);
                }
            }
        }
        finally
        {
            frame.UnlockBits(data);
        }
    }

    /// <summary>
    /// Literal-code LZW: CLEAR + ≤200 nine-bit literals per run, then EOI. No dictionary growth.
    /// </summary>
    private static byte[] LzwLiteralCompress(byte[] indices)
    {
        var output = new List<byte>();
        int bitBuffer = 0;
        int bitCount = 0;
        void Emit(int code)
        {
            bitBuffer |= code << bitCount;
            bitCount += 9;
            while (bitCount >= 8)
            {
                output.Add((byte)(bitBuffer & 0xFF));
                bitBuffer >>= 8;
                bitCount -= 8;
            }
        }

        const int runLength = 200;
        for (int start = 0; start < indices.Length; start += runLength)
        {
            Emit(256); // CLEAR
            int end = Math.Min(indices.Length, start + runLength);
            for (int i = start; i < end; i++)
            {
                Emit(indices[i]);
            }
        }

        Emit(257); // EOI
        if (bitCount > 0)
        {
            output.Add((byte)(bitBuffer & 0xFF));
        }

        return output.ToArray();
    }

    // ------------------------------------------------------------------ portrait

    private static Bitmap Render(int size, double mouthOpen, bool eyesClosed, int bobY)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.ScaleTransform(size / 640f, size / 640f); // design space: 640×640

        // Background: deep teal gradient + soft bokeh.
        using (var bg = new LinearGradientBrush(new Rectangle(0, 0, 640, 640),
                   Color.FromArgb(18, 52, 59), Color.FromArgb(24, 26, 30),
                   LinearGradientMode.Vertical))
        {
            g.FillRectangle(bg, 0, 0, 640, 640);
        }

        DrawBokeh(g);
        g.TranslateTransform(0, bobY);

        var skin = new SolidBrush(Color.FromArgb(244, 207, 168));
        var skinShadow = new SolidBrush(Color.FromArgb(224, 170, 126));
        var hair = new SolidBrush(Color.FromArgb(110, 53, 32));
        var hairDark = new SolidBrush(Color.FromArgb(84, 38, 24));

        // Back hair mass + side locks.
        g.FillEllipse(hair, 148, 52, 344, 500);
        g.FillEllipse(hairDark, 138, 280, 104, 320);
        g.FillEllipse(hairDark, 398, 280, 104, 320);

        // Shoulders / rust sweater.
        using (var sweater = new SolidBrush(Color.FromArgb(184, 79, 25)))
        {
            var pts = new[]
            {
                new Point(96, 640), new Point(170, 462), new Point(250, 430),
                new Point(390, 430), new Point(470, 462), new Point(544, 640),
            };
            g.FillPolygon(sweater, pts);
        }

        // Neck + necklace with E pendant.
        g.FillPolygon(skinShadow, new[]
        {
            new Point(288, 352), new Point(352, 352), new Point(358, 452), new Point(282, 452),
        });
        using (var gold = new Pen(Color.FromArgb(212, 172, 60), 4))
        {
            g.DrawBezier(gold, new Point(254, 448), new Point(286, 522), new Point(354, 522), new Point(386, 448));
        }

        using (var goldFill = new SolidBrush(Color.FromArgb(212, 172, 60)))
        {
            g.FillEllipse(goldFill, 304, 500, 32, 32);
        }

        using (var letterFont = new Font("Segoe UI", 19, FontStyle.Bold))
        {
            using (var letterBrush = new SolidBrush(Color.FromArgb(24, 26, 30)))
            {
                var fmt = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.DrawString("E", letterFont, letterBrush, new RectangleF(304, 499, 32, 32), fmt);
            }
        }

        // Ears + earrings.
        g.FillEllipse(skin, 192, 262, 30, 48);
        g.FillEllipse(skin, 418, 262, 30, 48);
        using var earring = new SolidBrush(Color.FromArgb(212, 172, 60));
        g.FillEllipse(earring, 200, 306, 14, 14);
        g.FillEllipse(earring, 426, 306, 14, 14);

        // Face.
        g.FillEllipse(skin, 204, 116, 232, 276);

        // Fringe (scalloped hairline).
        using (var fringePath = new GraphicsPath())
        {
            fringePath.AddBezier(new Point(204, 196), new Point(232, 52), new Point(408, 52), new Point(436, 196));
            fringePath.AddBezier(new Point(436, 196), new Point(402, 226), new Point(384, 196), new Point(356, 218));
            fringePath.AddBezier(new Point(356, 218), new Point(332, 190), new Point(312, 220), new Point(288, 196));
            fringePath.AddBezier(new Point(288, 196), new Point(262, 224), new Point(238, 198), new Point(204, 196));
            fringePath.CloseFigure();
            g.FillPath(hair, fringePath);
        }

        // Side locks over cheeks.
        g.FillEllipse(hair, 186, 214, 42, 196);
        g.FillEllipse(hair, 412, 214, 42, 196);

        DrawEyes(g, eyesClosed);
        DrawFaceDetails(g, skinShadow, mouthOpen);

        // Cut-corner (TL/BR) theme border.
        using var borderPen = new Pen(Color.FromArgb(184, 79, 25), 6);
        var border = new[]
        {
            new Point(58, 10), new Point(630, 10), new Point(630, 582),
            new Point(582, 630), new Point(10, 630), new Point(10, 58),
        };
        g.DrawPolygon(borderPen, border);

        skin.Dispose();
        skinShadow.Dispose();
        hair.Dispose();
        hairDark.Dispose();
        return bmp;
    }

    private static void DrawBokeh(Graphics g)
    {
        var spots = new (int X, int Y, int R, Color C)[]
        {
            (70, 90, 26, Color.FromArgb(50, 90, 200, 190)),
            (560, 140, 36, Color.FromArgb(40, 240, 120, 70)),
            (510, 540, 30, Color.FromArgb(36, 90, 200, 190)),
            (96, 480, 20, Color.FromArgb(36, 240, 200, 80)),
            (590, 420, 18, Color.FromArgb(30, 255, 255, 255)),
        };
        foreach (var (x, y, r, c) in spots)
        {
            using var brush = new SolidBrush(c);
            g.FillEllipse(brush, x - r, y - r, r * 2, r * 2);
        }
    }

    private static void DrawEyes(Graphics g, bool eyesClosed)
    {
        using var lash = new Pen(Color.FromArgb(46, 28, 18), 5);
        foreach (int cx in new[] { 272, 368 })
        {
            using var brow = new Pen(Color.FromArgb(84, 38, 24), 6);
            g.DrawBezier(brow,
                new Point(cx - 34, 240), new Point(cx - 10, 228), new Point(cx + 14, 230), new Point(cx + 34, 238));
            if (eyesClosed)
            {
                g.DrawBezier(lash,
                    new Point(cx - 24, 270), new Point(cx - 8, 282), new Point(cx + 8, 282), new Point(cx + 24, 270));
                continue;
            }

            using (var white = new SolidBrush(Color.White))
            {
                g.FillEllipse(white, cx - 21, 256, 42, 26);
            }

            using (var iris = new SolidBrush(Color.FromArgb(28, 140, 124)))
            {
                g.FillEllipse(iris, cx - 11, 257, 22, 24);
            }

            using (var pupil = new SolidBrush(Color.FromArgb(16, 20, 22)))
            {
                g.FillEllipse(pupil, cx - 5, 263, 10, 12);
            }

            using (var sparkle = new SolidBrush(Color.White))
            {
                g.FillEllipse(sparkle, cx + 1, 260, 6, 6);
            }

            g.DrawArc(lash, cx - 24, 252, 48, 32, 180, 180);
        }
    }

    private static void DrawFaceDetails(Graphics g, Brush skinShadow, double mouthOpen)
    {
        // Blush.
        using (var blush = new SolidBrush(Color.FromArgb(56, 232, 122, 116)))
        {
            g.FillEllipse(blush, 222, 318, 46, 18);
            g.FillEllipse(blush, 372, 318, 46, 18);
        }

        // Nose.
        using (var nose = new Pen(Color.FromArgb(206, 150, 102), 3))
        {
            g.DrawLine(nose, new Point(321, 286), new Point(313, 316));
            g.DrawArc(nose, 306, 308, 18, 12, 20, 120);
        }

        _ = skinShadow;

        using var lipPen = new Pen(Color.FromArgb(164, 66, 44), 4);
        if (mouthOpen < 0.15)
        {
            // Closed gentle smile.
            g.DrawArc(lipPen, 292, 336, 56, 32, 20, 140);
            using var lowerLip = new SolidBrush(Color.FromArgb(190, 96, 74));
            g.FillEllipse(lowerLip, 306, 360, 28, 8);
        }
        else
        {
            float openH = (float)(8 + 34 * mouthOpen);
            var mouthRect = new RectangleF(320 - 27, 352 - openH / 2, 54, openH);
            using (var mouth = new SolidBrush(Color.FromArgb(92, 30, 34)))
            {
                g.FillEllipse(mouth, mouthRect);
            }

            using (var teeth = new SolidBrush(Color.White))
            {
                g.FillRectangle(teeth, mouthRect.X + 8, mouthRect.Y + 2, mouthRect.Width - 16,
                    Math.Min(9f, openH * 0.3f));
            }

            using (var tongue = new SolidBrush(Color.FromArgb(216, 110, 120)))
            {
                g.FillEllipse(tongue, mouthRect.X + 12, mouthRect.Bottom - 11, mouthRect.Width - 24, 9);
            }

            g.DrawEllipse(lipPen, mouthRect);
        }
    }
}
