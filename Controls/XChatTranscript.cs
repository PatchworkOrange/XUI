using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace XUI.Controls;

/// <summary>
/// Scrollable chat transcript with left/right message bubbles (bot/user),
/// speaker labels, word-wrapped text and automatic scrolling to the latest
/// message. Mouse wheel scrolls; new messages stick to the bottom.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(AutoScrollToBottom))]
[Description("Scrollable chat transcript with message bubbles.")]
public class XChatTranscript : XControl
{
    private readonly List<ChatMessage> _messages = [];
    private readonly List<(RectangleF Rect, RectangleF Bubble, ChatMessage Message)> _layout = [];
    private int _scrollY;
    private bool _autoScroll = true;
    private int _contentHeight;

    public XChatTranscript()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = false;
    }

    protected override Size DefaultSize => new(700, 500);

    public IReadOnlyList<ChatMessage> Messages => _messages;

    [Category("Behavior"), DefaultValue(true)]
    [Description("Scroll to the newest message when one is added.")]
    public bool AutoScrollToBottom
    {
        get => _autoScroll;
        set
        {
            _autoScroll = value;
            if (value)
            {
                ScrollToBottom();
            }
        }
    }

    public void AddMessage(bool isUser, string speaker, string text)
    {
        _messages.Add(new ChatMessage(isUser, speaker, text.Trim()));
        Relayout();
        if (_autoScroll)
        {
            ScrollToBottom();
        }

        Invalidate();
    }

    public void SetMessages(IEnumerable<ChatMessage> messages)
    {
        _messages.Clear();
        _messages.AddRange(messages);
        Relayout();
        if (_autoScroll)
        {
            ScrollToBottom();
        }

        Invalidate();
    }

    public void ClearMessages()
    {
        _messages.Clear();
        _layout.Clear();
        _scrollY = 0;
        _contentHeight = 0;
        Invalidate();
    }

    private void ScrollToBottom()
    {
        _scrollY = Math.Max(0, _contentHeight - Height);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Relayout();
        if (_autoScroll)
        {
            ScrollToBottom();
        }
    }

    /// <summary>
    /// Extracts code blocks from a message: fenced (```) blocks first, else indented groups.
    /// </summary>
    public static IReadOnlyList<string> ExtractCodeBlocks(string? text)
    {
        var blocks = new List<string>();
        if (string.IsNullOrWhiteSpace(text))
        {
            return blocks;
        }

        foreach (System.Text.RegularExpressions.Match m in
                 System.Text.RegularExpressions.Regex.Matches(text,
                     @"```[A-Za-z0-9#+\-]*\r?\n(.*?)```",
                     System.Text.RegularExpressions.RegexOptions.Singleline))
        {
            string block = m.Groups[1].Value.Trim('\r', '\n');
            if (block.Trim().Length > 0)
            {
                blocks.Add(block);
            }
        }

        if (blocks.Count > 0)
        {
            return blocks;
        }

        var current = new List<string>();
        void Flush()
        {
            if (current.Count >= 2)
            {
                blocks.Add(string.Join("\n", current));
            }

            current.Clear();
        }

        foreach (string line in text.Replace("\r\n", "\n").Split('\n'))
        {
            if (line.StartsWith("    ", StringComparison.Ordinal) || line.StartsWith('\t'))
            {
                current.Add(line.TrimStart());
            }
            else
            {
                Flush();
            }
        }

        Flush();
        return blocks;
    }

    private ChatMessage? MessageAt(Point point)
    {
        int contentY = point.Y + _scrollY;
        foreach (var (block, _, message) in _layout)
        {
            if (block.Contains(point.X, contentY))
            {
                return message;
            }
        }

        return null;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Right)
        {
            return;
        }

        var message = MessageAt(e.Location);
        if (message == null)
        {
            return;
        }

        var menu = new ContextMenuStrip();
        var copyMessage = new ToolStripMenuItem("Copy message");
        copyMessage.Click += (_, _) =>
        {
            try
            {
                Clipboard.SetText(message.Text);
            }
            catch (Exception)
            {
            }
        };
        menu.Items.Add(copyMessage);

        var blocks = ExtractCodeBlocks(message.Text);
        var copyCode = new ToolStripMenuItem(
            blocks.Count > 1 ? $"Copy all code blocks ({blocks.Count})" : "Copy code block")
        {
            Enabled = blocks.Count > 0,
        };
        copyCode.Click += (_, _) =>
        {
            try
            {
                Clipboard.SetText(string.Join("\n\n", blocks));
            }
            catch (Exception)
            {
            }
        };
        menu.Items.Add(copyCode);
        menu.Closed += (_, _) => menu.Dispose();
        menu.Show(this, e.Location);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        int max = Math.Max(0, _contentHeight - Height);
        _scrollY = Math.Clamp(_scrollY - Math.Sign(e.Delta) * 60, 0, max);
        Invalidate();
    }

    private void Relayout()
    {
        _layout.Clear();
        int availableWidth = Math.Max(100, Width - S(24));
        int bubbleMaxWidth = (int)(availableWidth * 0.72);
        int y = S(10);
        using var g = CreateGraphics();
        foreach (var message in _messages)
        {
            int textWidth = Math.Max(40, bubbleMaxWidth - S(24));
            var measured = TextRenderer.MeasureText(g, message.Text, Font,
                new Size(textWidth, int.MaxValue / 2),
                TextFormatFlags.WordBreak | TextFormatFlags.Left);
            int bubbleHeight = Math.Max(S(30), measured.Height + S(16));
            int headerHeight = message.Speaker.Length > 0 ? S(16) : 0;
            int bubbleWidth = Math.Min(bubbleMaxWidth, Math.Max(S(60), measured.Width + S(24)));
            int x = message.IsUser
                ? Width - S(12) - bubbleWidth
                : S(12);
            var block = new RectangleF(x, y, bubbleWidth, headerHeight + bubbleHeight);
            var bubble = new RectangleF(x, y + headerHeight, bubbleWidth, bubbleHeight);
            _layout.Add((block, bubble, message));
            y += headerHeight + bubbleHeight + S(10);
        }

        _contentHeight = y + S(10);
        int maxScroll = Math.Max(0, _contentHeight - Height);
        if (_scrollY > maxScroll)
        {
            _scrollY = maxScroll;
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        using (var bg = new SolidBrush(Theme.Window))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        if (_layout.Count == 0)
        {
            TextRenderer.DrawText(g, "No messages yet — say hello!", Font,
                ClientRectangle, Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            return;
        }

        var state = g.Save();
        try
        {
            foreach (var (block, bubble, message) in _layout)
            {
                float top = block.Top - _scrollY;
                if (top + block.Height < 0 || top > Height)
                {
                    continue;
                }

                float bubbleTop = bubble.Top - _scrollY;
                var bubbleRect = new RectangleF(bubble.X, bubbleTop, bubble.Width, bubble.Height);

                if (message.Speaker.Length > 0)
                {
                    var speakerRect = new RectangleF(bubble.X, top, bubble.Width, S(16));
                    var flags = message.IsUser
                        ? TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                        : TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
                    TextRenderer.DrawText(g, message.Speaker, Font,
                        Rectangle.Round(speakerRect), Theme.TextMuted, flags);
                }

                using var path = RoundedRect(bubbleRect, S(10));
                using var brush = new SolidBrush(message.IsUser ? Theme.Accent : Theme.SurfaceAlt);
                g.FillPath(brush, path);

                var textRect = new RectangleF(
                    bubble.X + S(12), bubbleTop + S(8),
                    bubble.Width - S(24), bubble.Height - S(16));
                TextRenderer.DrawText(g, message.Text, Font, Rectangle.Round(textRect),
                    message.IsUser ? Theme.AccentText : Theme.Text,
                    TextFormatFlags.WordBreak | TextFormatFlags.Left | TextFormatFlags.Top);
            }
        }
        finally
        {
            g.Restore(state);
        }
    }

    private static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
        if (d <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }

        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
