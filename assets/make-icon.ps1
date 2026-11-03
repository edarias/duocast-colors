# Draws the DuoCast Colors icon at every Windows icon size and writes assets\app.ico plus PNG previews.
# Original artwork: a glowing studio mic on a dark tile. No third-party logos.
param([string]$OutDir = $PSScriptRoot)

Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class IconArt
{
    static readonly Color Purple = Color.FromArgb(0x8B, 0x7C, 0xFF);
    static readonly Color Cyan = Color.FromArgb(0x22, 0xD3, 0xEE);

    static GraphicsPath Round(RectangleF r, float rad)
    {
        var p = new GraphicsPath();
        float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static Bitmap Draw(int size)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            float s = size / 256f;
            bool tiny = size <= 24;   // fewer details so it stays readable
            bool small = size <= 48;

            // Tile
            var tile = new RectangleF(tiny ? 0 : 8 * s, tiny ? 0 : 8 * s, tiny ? size : 240 * s, tiny ? size : 240 * s);
            using (var tp = Round(tile, (tiny ? 40 : 56) * s))
            {
                using (var tb = new LinearGradientBrush(tile, Color.FromArgb(0x25, 0x28, 0x31), Color.FromArgb(0x0E, 0x0F, 0x13), 90f))
                    g.FillPath(tb, tp);
                if (!tiny)
                    using (var edge = new Pen(Color.FromArgb(70, 255, 255, 255), Math.Max(1f, 2 * s))) g.DrawPath(edge, tp);
            }

            // Glow
            if (!tiny)
            {
                using (var gp = new GraphicsPath())
                {
                    var gr = new RectangleF(28 * s, 22 * s, 200 * s, 196 * s);
                    gp.AddEllipse(gr);
                    using (var glow = new PathGradientBrush(gp))
                    {
                        glow.CenterColor = Color.FromArgb(small ? 120 : 150, Purple);
                        glow.SurroundColors = new[] { Color.FromArgb(0, Cyan) };
                        g.FillPath(glow, gp);
                    }
                }
            }

            // Mic head (capsule)
            float hw = (tiny ? 120 : 104) * s, hh = (tiny ? 150 : 132) * s;
            var head = new RectangleF(128 * s - hw / 2, (tiny ? 26 : 38) * s, hw, hh);
            using (var hp = Round(head, hw / 2))
            {
                using (var hb = new LinearGradientBrush(head, Purple, Cyan, 60f)) g.FillPath(hb, hp);
                if (!small)
                {
                    var state = g.Save();
                    g.SetClip(hp);
                    using (var mesh = new Pen(Color.FromArgb(55, 10, 10, 30), 4 * s))
                        for (float y = head.Y + 16 * s; y < head.Bottom - 8 * s; y += 12 * s)
                            g.DrawLine(mesh, head.X, y, head.Right, y);
                    var shineRect = new RectangleF(head.X, head.Y, head.Width * 0.5f, head.Height);
                    using (var shine = new LinearGradientBrush(shineRect, Color.FromArgb(80, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 0f))
                        g.FillRectangle(shine, shineRect.X, shineRect.Y, shineRect.Width - 1, shineRect.Height);
                    g.Restore(state);
                }
            }

            // Light ring under the head
            float rw = hw + (tiny ? 16 : 20) * s, rh = (tiny ? 26 : 18) * s;
            var ring = new RectangleF(128 * s - rw / 2, head.Bottom - rh * 0.55f, rw, rh);
            using (var rp = Round(ring, rh / 2))
            using (var rb = new SolidBrush(Color.FromArgb(0xEC, 0xFE, 0xFF)))
                g.FillPath(rb, rp);

            // Stand
            using (var sb = new SolidBrush(Color.FromArgb(0xC8, 0xCC, 0xD6)))
            {
                float stemW = (tiny ? 28 : 16) * s;
                float stemTop = ring.Bottom, stemBottom = (tiny ? 222 : 206) * s;
                g.FillRectangle(sb, 128 * s - stemW / 2, stemTop, stemW, stemBottom - stemTop);
                float bw = (tiny ? 150 : 112) * s, bh = (tiny ? 28 : 16) * s;
                using (var bp = Round(new RectangleF(128 * s - bw / 2, stemBottom - bh / 3, bw, bh), bh / 2))
                    g.FillPath(sb, bp);
            }
        }
        return bmp;
    }

    /// <summary>Writes a .ico holding PNG-compressed images (supported since Windows Vista).</summary>
    public static void WriteIco(string path, int[] sizes)
    {
        var images = new byte[sizes.Length][];
        for (int i = 0; i < sizes.Length; i++)
            using (var bmp = Draw(sizes[i]))
            using (var ms = new MemoryStream()) { bmp.Save(ms, ImageFormat.Png); images[i] = ms.ToArray(); }

        using (var fs = File.Create(path))
        using (var w = new BinaryWriter(fs))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)0); w.Write((byte)0);
                w.Write((short)1); w.Write((short)32);
                w.Write(images[i].Length); w.Write(offset);
                offset += images[i].Length;
            }
            foreach (var img in images) w.Write(img);
        }
    }
}
'@

$sizes = 16, 20, 24, 32, 40, 48, 64, 96, 128, 256
[IconArt]::WriteIco((Join-Path $OutDir 'app.ico'), [int[]]$sizes)
foreach ($s in 256, 48, 32, 16) {
    $b = [IconArt]::Draw($s); $b.Save((Join-Path $OutDir "icon-$s.png")); $b.Dispose()
}
"Wrote app.ico ($($sizes -join ', ') px) and PNG previews to $OutDir"
