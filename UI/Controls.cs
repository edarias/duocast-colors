using System.Drawing.Drawing2D;

namespace DuoCastColors.UI;

internal enum PillStyle { Primary, Secondary, Ghost }

/// <summary>Rounded button.</summary>
internal sealed class PillButton : DarkControl
{
    private bool _hover, _down;
    private Color _accent = Theme.DefaultAccent;

    public PillStyle Style { get; set; } = PillStyle.Secondary;
    public Color Accent { get => _accent; set { _accent = value; Invalidate(); } }

    public PillButton()
    {
        Cursor = Cursors.Hand;
        TabStop = true;
        Font = Theme.Semibold(10f);
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Focus(); Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        using var path = Theme.Round(r, Height / 2f);

        Color fill, text, border;
        switch (Style)
        {
            case PillStyle.Primary:
                fill = _down ? Theme.Blend(Accent, Color.Black, 0.2) : _hover ? Theme.Blend(Accent, Color.White, 0.12) : Accent;
                text = Theme.TextOn(fill);
                border = fill;
                break;
            case PillStyle.Secondary:
                fill = _down ? Theme.Track : _hover ? Theme.CardHover : Theme.Card;
                text = Theme.Text;
                border = Theme.Border;
                break;
            default:
                fill = _down ? Theme.Card : _hover ? Theme.Card : BackColor;
                text = _hover ? Theme.Text : Theme.TextDim;
                border = _hover ? Theme.Border : BackColor;
                break;
        }
        if (!Enabled) { fill = Theme.Blend(fill, BackColor, 0.6); text = Theme.Blend(text, BackColor, 0.55); border = Theme.Blend(border, BackColor, 0.6); }

        using (var b = new SolidBrush(fill)) g.FillPath(b, path);
        using (var p = new Pen(Focused && Enabled ? Theme.Blend(border, Color.White, 0.35) : border, Math.Max(1f, S))) g.DrawPath(p, path);
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Horizontal slider.</summary>
internal sealed class FlatSlider : DarkControl
{
    private int _min, _max = 100, _value;
    private bool _drag, _hover;
    private Color _accent = Theme.DefaultAccent;

    public event EventHandler? ValueChanged;
    /// <summary>Raised when the user lets go (mouse up or a key step).</summary>
    public event EventHandler? ValueCommitted;

    public int Minimum { get => _min; set { _min = value; Value = _value; } }
    public int Maximum { get => _max; set { _max = value; Value = _value; } }
    public int Step { get; set; } = 1;
    public Color Accent { get => _accent; set { _accent = value; Invalidate(); } }

    public int Value
    {
        get => _value;
        set
        {
            int v = Math.Clamp(value, _min, _max);
            if (v == _value) return;
            _value = v;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public FlatSlider() { TabStop = true; Cursor = Cursors.Hand; }

    private float ThumbRadius => 8 * S;

    private int ValueAt(int x)
    {
        float x0 = ThumbRadius, x1 = Width - ThumbRadius;
        double t = Math.Clamp((x - x0) / Math.Max(1, x1 - x0), 0, 1);
        int raw = (int)Math.Round(_min + t * (_max - _min));
        return (int)(Math.Round((double)raw / Step) * Step);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        _drag = true; Capture = true; Focus();
        Value = ValueAt(e.X);
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e) { if (_drag) Value = ValueAt(e.X); base.OnMouseMove(e); }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_drag) { _drag = false; Capture = false; ValueCommitted?.Invoke(this, EventArgs.Empty); Invalidate(); }
        base.OnMouseUp(e);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        int before = _value;
        switch (e.KeyCode)
        {
            case Keys.Left or Keys.Down: Value -= Step; break;
            case Keys.Right or Keys.Up: Value += Step; break;
            case Keys.Home: Value = _min; break;
            case Keys.End: Value = _max; break;
        }
        if (_value != before) ValueCommitted?.Invoke(this, EventArgs.Empty);
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        float r = ThumbRadius, h = 4 * S, cy = Height / 2f;
        float x0 = r, x1 = Width - r;
        float t = _max == _min ? 0 : (float)(_value - _min) / (_max - _min);
        float tx = x0 + t * (x1 - x0);
        Color accent = Enabled ? Accent : Theme.Blend(Theme.TextDim, BackColor, 0.5);

        using (var track = Theme.Round(new RectangleF(x0, cy - h / 2, x1 - x0, h), h / 2))
        using (var b = new SolidBrush(Theme.Track)) g.FillPath(b, track);
        if (tx > x0)
        {
            using var fillPath = Theme.Round(new RectangleF(x0, cy - h / 2, tx - x0, h), h / 2);
            using var b = new SolidBrush(accent);
            g.FillPath(b, fillPath);
        }

        float tr = (_drag || _hover || Focused) ? r : r * 0.85f;
        if (Focused && Enabled)
            using (var halo = new SolidBrush(Theme.WithAlpha(accent, 60))) g.FillEllipse(halo, tx - tr - 4 * S, cy - tr - 4 * S, (tr + 4 * S) * 2, (tr + 4 * S) * 2);
        using (var tb = new SolidBrush(Enabled ? Color.White : Theme.TextDim)) g.FillEllipse(tb, tx - tr, cy - tr, tr * 2, tr * 2);
        using (var tp = new Pen(accent, 2 * S)) g.DrawEllipse(tp, tx - tr, cy - tr, tr * 2, tr * 2);
    }
}

/// <summary>On/off switch.</summary>
internal sealed class ToggleSwitch : DarkControl
{
    private bool _checked;
    private Color _accent = Theme.DefaultAccent;

    public event EventHandler? CheckedChanged;
    public Color Accent { get => _accent; set { _accent = value; Invalidate(); } }

    public bool Checked
    {
        get => _checked;
        set { if (_checked == value) return; _checked = value; Invalidate(); CheckedChanged?.Invoke(this, EventArgs.Empty); }
    }

    public ToggleSwitch() { TabStop = true; Cursor = Cursors.Hand; }

    protected override void OnClick(EventArgs e) { Focus(); Checked = !Checked; base.OnClick(e); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space) { Checked = !Checked; e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        var r = new RectangleF(1, 1, Width - 2, Height - 2);
        Color on = Enabled ? Accent : Theme.Blend(Accent, BackColor, 0.6);
        using (var path = Theme.Round(r, r.Height / 2))
        {
            using var b = new SolidBrush(_checked ? on : Theme.Track);
            g.FillPath(b, path);
            if (Focused) using (var p = new Pen(Theme.Blend(Theme.Border, Color.White, 0.4), S)) g.DrawPath(p, path);
        }
        float d = r.Height - 6 * S;
        float x = _checked ? r.Right - d - 3 * S : r.X + 3 * S;
        using var knob = new SolidBrush(_checked ? Theme.TextOn(on) == Color.White ? Color.White : Color.FromArgb(0x10, 0x10, 0x14) : Theme.TextDim);
        g.FillEllipse(knob, x, r.Y + 3 * S, d, d);
    }
}

/// <summary>Round color sample that opens a color picker when clicked.</summary>
internal sealed class ColorSwatch : DarkControl
{
    private Color _color = Color.Blue;
    private bool _hover;

    public Color Color { get => _color; set { _color = value; Invalidate(); } }

    public ColorSwatch() { TabStop = true; Cursor = Cursors.Hand; }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        float pad = 3 * S;
        var r = new RectangleF(pad, pad, Width - 2 * pad, Height - 2 * pad);
        using (var b = new SolidBrush(Enabled ? _color : Theme.Blend(_color, BackColor, 0.6))) g.FillEllipse(b, r);
        using var p = new Pen(_hover || Focused ? Theme.Text : Theme.Border, 2 * S);
        g.DrawEllipse(p, r);
    }
}

/// <summary>Small pill showing a colored dot and a short status.</summary>
internal sealed class StatusPill : DarkControl
{
    private Color _dot = Theme.TextDim;

    public Color Dot { get => _dot; set { _dot = value; Invalidate(); } }

    public StatusPill() { Font = Theme.Regular(9f); }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        using (var path = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), Height / 2f))
        using (var b = new SolidBrush(Theme.Card))
        using (var p = new Pen(Theme.Border, S))
        {
            g.FillPath(b, path);
            g.DrawPath(p, path);
        }
        float d = 8 * S, cx = 12 * S;
        using (var glow = new SolidBrush(Theme.WithAlpha(_dot, 70))) g.FillEllipse(glow, cx - d, Height / 2f - d, d * 2, d * 2);
        using (var dot = new SolidBrush(_dot)) g.FillEllipse(dot, cx - d / 2, Height / 2f - d / 2, d, d);
        var tr = new Rectangle((int)(cx + 10 * S), 0, Width - (int)(cx + 14 * S), Height);
        TextRenderer.DrawText(g, Text, Font, tr, Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
    }
}
