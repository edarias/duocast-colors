using System.Drawing.Drawing2D;

namespace DuoCastColors.UI;

/// <summary>A stylized mic whose two light zones show the current frame.</summary>
internal sealed class MicPreview : DarkControl
{
    private Color _led1 = Color.Black, _led2 = Color.Black;
    private readonly Font _small = Theme.Regular(8f);
    private bool _litHead;

    /// <summary>
    /// False (DuoCast): both zones are halves of the light ring. True (QuadCast S): zone 1 lights the head
    /// through the grille and zone 2 is the ring.
    /// </summary>
    public bool LitHead
    {
        get => _litHead;
        set { if (_litHead != value) { _litHead = value; Invalidate(); } }
    }

    public void Show(Color led1, Color led2)
    {
        if (led1 == _led1 && led2 == _led2) return;
        _led1 = led1; _led2 = led2;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        float s = S;
        var card = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        using (var path = Theme.Round(card, 16 * s))
        {
            using var bg = new LinearGradientBrush(card, Theme.Card, Theme.Background, LinearGradientMode.Vertical);
            g.FillPath(bg, path);
            using var p = new Pen(Theme.Border, s);
            g.DrawPath(p, path);
        }

        float cx = Width / 2f;
        float headW = 84 * s, headH = 120 * s;
        float headTop = 22 * s;
        var head = new RectangleF(cx - headW / 2, headTop, headW, headH);
        float ringY = head.Bottom - 6 * s, ringH = 12 * s;

        // Glow behind the mic.
        if (_litHead)
        {
            Glow(g, _led1, new PointF(cx, head.Y + headH * 0.35f), headW * 1.25f);
            Glow(g, _led2, new PointF(cx, ringY + ringH / 2), headW * 1.1f);
        }
        else
        {
            Glow(g, _led1, new PointF(cx - headW * 0.35f, ringY + ringH / 2), headW * 0.8f);
            Glow(g, _led2, new PointF(cx + headW * 0.35f, ringY + ringH / 2), headW * 0.8f);
        }

        // Stand: arm, stem and base.
        using (var standBrush = new SolidBrush(Color.FromArgb(0x2A, 0x2D, 0x35)))
        {
            g.FillRectangle(standBrush, cx - 6 * s, ringY + ringH, 12 * s, 26 * s);
            using var basePath = Theme.Round(new RectangleF(cx - 46 * s, ringY + ringH + 24 * s, 92 * s, 12 * s), 6 * s);
            g.FillPath(standBrush, basePath);
        }

        // Head: dark capsule. On a mic with a lit head, zone 1 shows through the grille.
        using (var headPath = Theme.Round(head, headW / 2))
        {
            using (var body = new LinearGradientBrush(head, Color.FromArgb(0x30, 0x33, 0x3C), Color.FromArgb(0x17, 0x19, 0x1E), LinearGradientMode.Horizontal))
                g.FillPath(body, headPath);

            var state = g.Save();
            g.SetClip(headPath);
            var lit = new RectangleF(head.X, head.Y, head.Width, head.Height * 0.78f);
            if (_litHead)
            {
                using var light = new LinearGradientBrush(lit, Theme.WithAlpha(_led1, 235), Theme.WithAlpha(_led1, 0), LinearGradientMode.Vertical);
                g.FillRectangle(light, lit);
            }
            using (var mesh = new Pen(Color.FromArgb(70, 0, 0, 0), 1.5f * s))
                for (float y = head.Y + 6 * s; y < head.Bottom; y += 5 * s)
                    g.DrawLine(mesh, head.X, y, head.Right, y);
            using (var shine = new LinearGradientBrush(head, Color.FromArgb(40, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Horizontal))
                g.FillRectangle(shine, head.X, head.Y, head.Width * 0.45f, head.Height);
            g.Restore(state);

            using var outline = new Pen(Color.FromArgb(0x3A, 0x3E, 0x48), 1.5f * s);
            g.DrawPath(outline, headPath);
        }

        // Light ring at the bottom of the head: zone 2 alone, or zone 1 on the left half and zone 2 on the right.
        var ring = new RectangleF(cx - headW / 2 - 4 * s, ringY, headW + 8 * s, ringH);
        using (var ringPath = Theme.Round(ring, ringH / 2))
        {
            using (var rb = new SolidBrush(Color.FromArgb(0x22, 0x24, 0x2A))) g.FillPath(rb, ringPath);
            if (_litHead) FillRing(g, ringPath, ring, ring, _led2);
            else
            {
                FillRing(g, ringPath, ring, new RectangleF(ring.X, ring.Y, ring.Width / 2, ring.Height), _led1);
                FillRing(g, ringPath, ring, new RectangleF(cx, ring.Y, ring.Width / 2, ring.Height), _led2);
            }
            using var rp = new Pen(Color.FromArgb(0x3A, 0x3E, 0x48), s);
            g.DrawPath(rp, ringPath);
        }

        // Zone labels.
        int labelY = (int)(ringY - 3 * s), labelW = (int)(90 * s), labelH = (int)(18 * s);
        var lbl2 = new Rectangle((int)(ring.Right + 12 * s), labelY, labelW, labelH);
        if (_litHead)
        {
            var lbl1 = new Rectangle((int)(head.Right + 16 * s), (int)(head.Y + headH * 0.25f), labelW, labelH);
            TextRenderer.DrawText(g, "LED 1", _small, lbl1, Theme.TextDim, TextFormatFlags.Left);
        }
        else
        {
            var lbl1 = new Rectangle((int)(ring.X - 12 * s) - labelW, labelY, labelW, labelH);
            TextRenderer.DrawText(g, "LED 1", _small, lbl1, Theme.TextDim, TextFormatFlags.Right);
        }
        TextRenderer.DrawText(g, "LED 2", _small, lbl2, Theme.TextDim, TextFormatFlags.Left);
    }

    /// <summary>Fills the part of the ring inside <paramref name="part"/> with a lit color, if it is not black.</summary>
    private static void FillRing(Graphics g, GraphicsPath ringPath, RectangleF ring, RectangleF part, Color c)
    {
        if (Luma(c) <= 0.02) return;
        var state = g.Save();
        g.SetClip(part, CombineMode.Intersect);
        using var lb = new LinearGradientBrush(ring, Theme.WithAlpha(c, 255), Theme.WithAlpha(Theme.Blend(c, Color.Black, 0.45), 255), LinearGradientMode.Vertical);
        g.FillPath(lb, ringPath);
        g.Restore(state);
    }

    private static double Luma(Color c) => (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255;

    private static void Glow(Graphics g, Color c, PointF center, float radius)
    {
        double lum = Luma(c);
        if (lum < 0.02) return;
        using var path = new GraphicsPath();
        path.AddEllipse(center.X - radius, center.Y - radius * 0.8f, radius * 2, radius * 1.6f);
        using var brush = new PathGradientBrush(path)
        {
            CenterColor = Theme.WithAlpha(c, (int)(110 * Math.Min(1, lum + 0.4))),
            SurroundColors = [Theme.WithAlpha(c, 0)],
        };
        g.FillPath(brush, path);
    }
}
