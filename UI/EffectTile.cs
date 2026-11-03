namespace DuoCastColors.UI;

/// <summary>A clickable effect card with a tiny animated preview of the two LEDs.</summary>
internal sealed class EffectTile : DarkControl
{
    private bool _hover, _selected;
    private Color _accent = Theme.DefaultAccent;
    private readonly Font _title = Theme.Semibold(10f);
    private readonly Font _sub = Theme.Regular(8.5f);

    public EffectKind Kind { get; }
    public string Title { get; }
    public string Subtitle { get; }
    public List<Color[]> Frames { get; set; } = [];
    public int Frame { get; set; }

    public bool Selected { get => _selected; set { _selected = value; Invalidate(); } }
    public Color Accent { get => _accent; set { _accent = value; Invalidate(); } }

    public EffectTile(EffectKind kind, string title, string subtitle)
    {
        Kind = kind; Title = title; Subtitle = subtitle;
        TabStop = true;
        Cursor = Cursors.Hand;
        AccessibleName = title;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { Focus(); base.OnMouseDown(e); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        var r = new RectangleF(1, 1, Width - 2, Height - 2);
        using (var path = Theme.Round(r, 12 * S))
        {
            Color fill = _selected ? Theme.Blend(Theme.Card, _accent, 0.12) : _hover ? Theme.CardHover : Theme.Card;
            using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            Color edge = _selected ? _accent : Focused ? Theme.Blend(Theme.Border, Color.White, 0.3) : Theme.Border;
            using var p = new Pen(edge, (_selected ? 2 : 1) * S);
            g.DrawPath(p, path);
        }

        int dotsWidth = (int)(44 * S);
        var textRect = new Rectangle((int)(12 * S), (int)(9 * S), Width - dotsWidth - (int)(16 * S), (int)(20 * S));
        TextRenderer.DrawText(g, Title, _title, textRect, Theme.Text, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        textRect.Y += (int)(21 * S);
        TextRenderer.DrawText(g, Subtitle, _sub, textRect, Theme.TextDim, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);

        if (Frames.Count == 0) return;
        var f = Frames[Frame % Frames.Count];
        float d = 12 * S, cy = Height / 2f, x2 = Width - 14 * S - d, x1 = x2 - d - 6 * S;
        DrawLed(g, f[0], x1, cy - d / 2, d);
        DrawLed(g, f[1], x2, cy - d / 2, d);
    }

    private void DrawLed(Graphics g, Color c, float x, float y, float d)
    {
        float glow = d * 0.6f;
        double lum = (c.R + c.G + c.B) / (3.0 * 255);
        using (var gb = new SolidBrush(Theme.WithAlpha(c, (int)(90 * lum + 10))))
            g.FillEllipse(gb, x - glow / 2, y - glow / 2, d + glow, d + glow);
        using (var b = new SolidBrush(lum < 0.03 ? Theme.Track : c)) g.FillEllipse(b, x, y, d, d);
    }
}
