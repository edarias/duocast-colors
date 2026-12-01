using System.Diagnostics;
using DuoCastColors.UI;

namespace DuoCastColors;

internal sealed class MainForm : Form
{
    // Layout, in 96-dpi pixels (the form scales itself for other DPIs).
    private const int W = 560, Pad = 24, Inner = W - 2 * Pad;

    private readonly StatusPill _status = new();
    private readonly MicPreview _mic3d = new();
    private readonly EffectTile[] _tiles;
    private readonly ColorSwatch _swatch1 = new(), _swatch2 = new();
    private readonly Label _swatch1Label = DimLabel(""), _swatch2Label = DimLabel(""), _autoColors = DimLabel("Colors change by themselves in this effect.");
    private readonly FlatSlider _speed = new() { Minimum = (int)Effects.MinSeconds, Maximum = (int)Effects.MaxSeconds };
    private readonly FlatSlider _brightness = new() { Minimum = 0, Maximum = 100, Step = 5 };
    private readonly Label _speedLabel = TextLabel("Loop length"), _speedValue = ValueLabel();
    private readonly Label _brightLabel = TextLabel("Brightness"), _brightValue = ValueLabel();
    private readonly ToggleSwitch _live = new() { Checked = true };
    private readonly Label _liveLabel = TextLabel("Show it on the mic while I choose");
    private readonly FlowLayoutPanel _favorites = new() { WrapContents = true, AutoScroll = true, BackColor = Theme.Background };
    private readonly Label _noFavorites = DimLabel("No favorites yet. Save a look you like to switch back to it in one click.");
    private readonly PillButton _addFavorite = new() { Text = "+ Save as favorite", Style = PillStyle.Ghost };
    private readonly PillButton _save = new() { Text = "Save to mic", Style = PillStyle.Primary };
    private readonly PillButton _close = new() { Text = "Close" };
    private readonly PillButton _reset = new() { Text = "Factory reset", Style = PillStyle.Ghost };
    private readonly ToolTip _tip = new();

    private readonly System.Windows.Forms.Timer _tick = new() { Interval = 1000 / DuoCast.FramesPerSecond };
    private readonly System.Windows.Forms.Timer _connectTimer = new() { Interval = 2000 };

    private readonly AppState _state;
    private DuoCast? _mic;
    private EffectKind _kind;
    private Color _c1, _c2;
    private List<Color[]> _frames = [];
    private int _frame;
    private bool _busy;
    /// <summary>The mic's stored brightness (when found, or as last saved), restored if the window closes with an unsaved change.</summary>
    private int? _micBrightnessAtOpen;
    private readonly Font _chipFont = Theme.Regular(9.5f);
    private DateTime _holdStatusUntil;

    public MainForm()
    {
        Text = "DuoCast Colors";
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Font = Theme.Regular(10f);
        KeyPreview = true;
        Icon = MakeIcon();

        _state = SettingsStore.Load();
        var look = _state.Current;
        _kind = look.Kind; _c1 = look.Color1; _c2 = look.Color2;
        _speed.Value = (int)Math.Round(look.Seconds);
        _brightness.Value = look.Brightness;

        // Header
        var title = new Label { Text = "DuoCast Colors", AutoSize = true, Font = Theme.Semibold(16f), ForeColor = Theme.Text, Location = new Point(Pad - 2, 16) };
        var subtitle = DimLabel("Lighting for the HyperX DuoCast and QuadCast S, saved in the mic");
        subtitle.Location = new Point(Pad, 50);
        _status.SetBounds(W - Pad - 180, 22, 180, 28);

        // Preview
        _mic3d.SetBounds(Pad, 82, Inner, 210);

        // Effects
        var effectHeader = SectionLabel("EFFECT", 308);
        _tiles = Effects.All.Select(e => new EffectTile(e.Kind, e.Name, e.Description)).ToArray();
        int tileW = (Inner - 2 * 12) / 3, tileH = 60;
        for (int i = 0; i < _tiles.Length; i++)
        {
            var t = _tiles[i];
            t.SetBounds(Pad + (i % 3) * (tileW + 12), 332 + (i / 3) * (tileH + 12), tileW, tileH);
            t.Click += (_, _) => { _kind = t.Kind; Rebuild(); };
        }

        // Colors
        var colorHeader = SectionLabel("COLOR", 480);
        _swatch1.SetBounds(Pad - 3, 500, 40, 40);
        _swatch1Label.Location = new Point(Pad + 42, 511);
        _swatch2.SetBounds(Pad + Inner / 2 - 3, 500, 40, 40);
        _swatch2Label.Location = new Point(Pad + Inner / 2 + 42, 511);
        _autoColors.Location = new Point(Pad, 511);
        _swatch1.Click += (_, _) => PickColor(1);
        _swatch2.Click += (_, _) => PickColor(2);

        // Sliders
        PlaceSliderRow(_speedLabel, _speed, _speedValue, 556);
        PlaceSliderRow(_brightLabel, _brightness, _brightValue, 594);
        _speed.ValueChanged += (_, _) => Rebuild();
        _brightness.ValueChanged += (_, _) => UpdateValues();
        _brightness.ValueCommitted += (_, _) => ApplyBrightnessLive();

        // Live toggle
        _live.SetBounds(Pad, 636, 44, 24);
        _liveLabel.Location = new Point(Pad + 54, 637);

        // Favorites
        var favHeader = SectionLabel("FAVORITES", 682);
        _addFavorite.SetBounds(W - Pad - 160, 674, 160, 30);
        _addFavorite.Click += (_, _) => AddFavorite();
        _favorites.SetBounds(Pad - 4, 708, Inner + 8, 84);
        _noFavorites.MaximumSize = new Size(Inner, 0);
        _noFavorites.Location = new Point(Pad, 712);

        // Bottom bar
        var divider = new Panel { BackColor = Theme.Border, Bounds = new Rectangle(0, 804, W, 1) };
        _reset.SetBounds(Pad - 8, 822, 130, 38);
        _close.SetBounds(W - Pad - 150 - 12 - 100, 822, 100, 38);
        _save.SetBounds(W - Pad - 150, 822, 150, 38);
        _save.Click += async (_, _) => await SaveAsync();
        _close.Click += (_, _) => Close();
        _reset.Click += async (_, _) => await ResetAsync();
        _tip.SetToolTip(_reset, "Restore HyperX's original lighting in the mic");
        _tip.SetToolTip(_save, "Write this look into the mic's memory. The mic keeps it with nothing running.");

        ClientSize = new Size(W, 882);
        Controls.AddRange([title, subtitle, _status, _mic3d, effectHeader, .. _tiles, colorHeader, _swatch1, _swatch1Label,
            _swatch2, _swatch2Label, _autoColors, _speedLabel, _speed, _speedValue, _brightLabel, _brightness, _brightValue,
            _live, _liveLabel, favHeader, _addFavorite, _noFavorites, _favorites, divider, _reset, _close, _save]);
        _noFavorites.BringToFront();

        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        _tick.Tick += (_, _) => Tick();
        _connectTimer.Tick += (_, _) => TryConnect();

        BuildFavorites();
        Rebuild();
        TryConnect();
        _tick.Start();
        _connectTimer.Start();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyDarkTitleBar(this);
    }

    // ---------- small builders ----------

    private static Label DimLabel(string text) => new() { Text = text, AutoSize = true, ForeColor = Theme.TextDim, Font = Theme.Regular(9.5f) };
    private static Label TextLabel(string text) => new() { Text = text, AutoSize = true, ForeColor = Theme.Text };
    private static Label ValueLabel() => new() { AutoSize = false, ForeColor = Theme.TextDim, TextAlign = ContentAlignment.MiddleRight, Size = new Size(60, 24) };

    private static Label SectionLabel(string text, int y) =>
        new() { Text = text, AutoSize = true, ForeColor = Theme.TextDim, Font = Theme.Semibold(8.5f), Location = new Point(Pad, y) };

    private static void PlaceSliderRow(Label label, FlatSlider slider, Label value, int y)
    {
        label.Location = new Point(Pad, y + 2);
        slider.SetBounds(Pad + 110, y, Inner - 110 - 70, 26);
        value.Location = new Point(Pad + Inner - 60, y + 1);
    }

    private static Icon? MakeIcon()
    {
        try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
        catch { return null; }
    }

    // ---------- state ----------

    private EffectSettings Current => new(_kind, _c1, _c2, _speed.Value, _brightness.Value);

    private Color Accent => Effects.Info(_kind).UsesColor1 ? Theme.AccentFrom(_c1) : Theme.DefaultAccent;

    private void Rebuild()
    {
        var info = Effects.Info(_kind);
        _swatch1.Visible = _swatch1Label.Visible = info.UsesColor1;
        _swatch2.Visible = _swatch2Label.Visible = info.UsesColor2;
        _autoColors.Visible = !info.UsesColor1;
        _swatch1.Color = _c1; _swatch2.Color = _c2;
        _swatch1Label.Text = _kind == EffectKind.TwoColors ? $"LED 1  {Hex(_c1)}" : Hex(_c1);
        _swatch2Label.Text = _kind == EffectKind.TwoColors ? $"LED 2  {Hex(_c2)}" : $"Second  {Hex(_c2)}";
        _speed.Enabled = info.UsesSpeed && !_busy;
        _speedLabel.ForeColor = info.UsesSpeed ? Theme.Text : Theme.Blend(Theme.TextDim, Theme.Background, 0.4);

        _frames = Effects.Build(Current);
        _frame = 0;
        var accent = Accent;
        foreach (var t in _tiles)
        {
            t.Selected = t.Kind == _kind;
            t.Accent = accent;
            t.Frames = Effects.Build(Current with { Kind = t.Kind, Seconds = Math.Min(_speed.Value, 6) });
        }
        _speed.Accent = _brightness.Accent = _live.Accent = _save.Accent = accent;
        UpdateValues();
    }

    private void UpdateValues()
    {
        _speedValue.Text = Effects.Info(_kind).UsesSpeed ? $"{_speed.Value} s" : "—";
        _brightValue.Text = $"{_brightness.Value}%";
    }

    private static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    private void PickColor(int which)
    {
        using var dlg = new ColorDialog { Color = which == 1 ? _c1 : _c2, FullOpen = true, AnyColor = true };
        DebugLog.Write($"Color picker {which} opened");
        var result = dlg.ShowDialog(this);
        DebugLog.Write($"Color picker {which} closed: {result}, {Hex(dlg.Color)}");
        if (result != DialogResult.OK) return;
        if (which == 1) _c1 = dlg.Color; else _c2 = dlg.Color;
        Rebuild();
    }

    // ---------- animation and live preview ----------

    private void Tick()
    {
        if (_frames.Count == 0) return;
        var f = _frames[_frame % _frames.Count];
        _frame++;
        double k = _brightness.Value / 100.0;
        _mic3d.Show(Scale(f[0], k), Scale(f[1], k));
        foreach (var t in _tiles) { t.Frame = _frame; t.Invalidate(); }

        if (_mic == null || _busy || !_live.Checked) return;
        try { _mic.ShowLive(f[0], f[1]); }
        catch (IOException) { Disconnect(); }
    }

    private static Color Scale(Color c, double k) =>
        Color.FromArgb((int)(c.R * k), (int)(c.G * k), (int)(c.B * k));

    private void ApplyBrightnessLive()
    {
        if (_mic == null || _busy) return;
        try { _mic.SetBrightness(_brightness.Value); }
        catch (IOException) { Disconnect(); }
    }

    // ---------- connection ----------

    private void TryConnect()
    {
        if (_busy) return;
        if (_mic != null && !DuoCast.IsPresent())
        {
            Disconnect();
            return;
        }
        if (_mic == null)
        {
            _mic = DuoCast.TryOpen();
            if (_mic != null)
            {
                _mic3d.LitHead = _mic.Model.LitHead;
                try
                {
                    int? b = _mic.ReadBrightness();
                    _micBrightnessAtOpen ??= b;
                    if (!SettingsStore.Exists && b.HasValue) _brightness.Value = b.Value;
                }
                catch (IOException) { Disconnect(); }
            }
        }
        SetEnabled(_mic != null);
        if (_mic != null && DateTime.UtcNow < _holdStatusUntil) return; // keep "Saved ✓" visible for a moment
        if (_mic == null) SetStatus("Mic not found", Theme.Bad, "Plug in a DuoCast or QuadCast S; this window will find it.");
        else if (NgenuityRunning()) SetStatus("NGENUITY is running", Theme.Warn, "NGENUITY will overwrite these colors. Close it before saving.");
        else if (_mic.Model.Tested) SetStatus("Mic ready", Theme.Ok, $"Connected to the {_mic.Model.Name}.");
        else SetStatus("Mic ready (saving untested)", Theme.Warn, $"Connected to the {_mic.Model.Name}. Live colors should work; nobody has confirmed yet that this model keeps a saved look.");
    }

    private static bool NgenuityRunning()
    {
        // Dispose every Process object: each one can hold a handle (the leak this tool replaces).
        var list = Process.GetProcessesByName("NGenuity2Helper");
        foreach (var p in list) p.Dispose();
        return list.Length > 0;
    }

    private void Disconnect()
    {
        _mic?.Dispose();
        _mic = null;
        SetEnabled(false);
        SetStatus("Mic disconnected", Theme.Bad, "Plug the mic in again.");
    }

    // ---------- actions ----------

    private async Task SaveAsync()
    {
        if (_mic == null) return;
        if (NgenuityRunning() && Ask("NGENUITY is running and will overwrite the mic's colors. Save anyway?") != DialogResult.Yes) return;

        var look = Current;
        var frames = _frames;
        var mic = _mic;
        if (await RunBusy("Saving…", () => { mic.SetBrightness(look.Brightness); mic.Upload(frames); }))
        {
            _state.Current = look;
            SettingsStore.Save(_state);
            _micBrightnessAtOpen = look.Brightness;
            if (mic.Model.Tested)
                SetStatus("Saved in the mic ✓", Theme.Ok, "The mic keeps this look on its own, on any PC. You can close this window.");
            else
                SetStatus("Sent. Replug the mic to check", Theme.Warn, $"Saving is untested on the {mic.Model.Name}: unplug it and plug it back in to check that the look stayed.");
            _holdStatusUntil = DateTime.UtcNow.AddSeconds(8);
        }
    }

    private async Task ResetAsync()
    {
        if (_mic == null) return;
        if (Ask("Restore HyperX's original lighting in the mic?") != DialogResult.Yes) return;
        var mic = _mic;
        if (await RunBusy("Resetting…", mic.FactoryReset))
        {
            _live.Checked = false;
            SetStatus("Factory lighting restored", Theme.Ok, "Live preview is off so you can see the mic's own lighting.");
            _holdStatusUntil = DateTime.UtcNow.AddSeconds(8);
        }
    }

    private async Task<bool> RunBusy(string message, Action work)
    {
        _busy = true;
        SetEnabled(false);
        SetStatus(message, Theme.Warn, "");
        try
        {
            await Task.Run(work);
            return true;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException)
        {
            SetStatus("That didn't work", Theme.Bad, ex.Message);
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        finally
        {
            _busy = false;
            if (!IsDisposed) SetEnabled(_mic != null);
        }
    }

    private DialogResult Ask(string question) =>
        MessageBox.Show(this, question, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question);

    // ---------- favorites ----------

    private void BuildFavorites()
    {
        _favorites.SuspendLayout();
        foreach (Control c in _favorites.Controls) c.Dispose();
        _favorites.Controls.Clear();
        foreach (var fav in _state.Favorites)
        {
            var info = Effects.Info(fav.Look.Kind);
            var chip = new PillButton
            {
                Text = fav.Name,
                Style = PillStyle.Secondary,
                Font = _chipFont,
                Margin = new Padding(4),
                Size = new Size(Math.Clamp(TextRenderer.MeasureText(fav.Name, _chipFont).Width + 34, 80, 240), 32),
            };
            _tip.SetToolTip(chip, $"{info.Name}{(info.UsesColor1 ? " · " + Hex(fav.Look.Color1) : "")}  ·  right-click to delete");
            chip.Click += (_, _) => LoadLook(fav.Look);
            var menu = new ContextMenuStrip { Renderer = Theme.MenuRenderer, ShowImageMargin = false };
            menu.Items.Add(new ToolStripMenuItem("Delete favorite", null, (_, _) =>
            {
                _state.Favorites.Remove(fav);
                SettingsStore.Save(_state);
                BuildFavorites();
            }) { ForeColor = Theme.Text });
            chip.ContextMenuStrip = menu;
            chip.Disposed += (_, _) => menu.Dispose();
            _favorites.Controls.Add(chip);
        }
        _favorites.ResumeLayout();
        _noFavorites.Visible = _state.Favorites.Count == 0;
        _addFavorite.Enabled = _state.Favorites.Count < SettingsStore.MaxFavorites;
        _tip.SetToolTip(_addFavorite, _addFavorite.Enabled ? "Remember this look" : $"Up to {SettingsStore.MaxFavorites} favorites; right-click one to delete it");
    }

    private void LoadLook(EffectSettings look)
    {
        _kind = look.Kind; _c1 = look.Color1; _c2 = look.Color2;
        _speed.Value = (int)Math.Round(look.Seconds);
        _brightness.Value = look.Brightness;
        Rebuild();
        ApplyBrightnessLive();
    }

    private void AddFavorite()
    {
        var info = Effects.Info(_kind);
        string suggestion = info.UsesColor1 ? $"{info.Name} {Hex(_c1)}" : info.Name;
        using var dlg = new NameDialog(suggestion, Accent);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _state.Favorites.RemoveAll(f => f.Name.Equals(dlg.Value, StringComparison.OrdinalIgnoreCase));
        _state.Favorites.Add(new Favorite(dlg.Value, Current));
        while (_state.Favorites.Count > SettingsStore.MaxFavorites) _state.Favorites.RemoveAt(0);
        SettingsStore.Save(_state);
        BuildFavorites();
    }

    // ---------- helpers ----------

    private void SetEnabled(bool on)
    {
        foreach (Control c in new Control[] { _save, _reset, _brightness, _live })
            c.Enabled = on && !_busy;
        foreach (var t in _tiles) t.Enabled = !_busy;
        _swatch1.Enabled = _swatch2.Enabled = !_busy;
        _speed.Enabled = !_busy && Effects.Info(_kind).UsesSpeed;
    }

    private void SetStatus(string text, Color dot, string tip)
    {
        _status.Text = text;
        _status.Dot = dot;
        _tip.SetToolTip(_status, tip);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        DebugLog.Write($"Window closing: reason={e.CloseReason}, mic={(_mic != null)}");
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _tick.Stop();
        _connectTimer.Stop();
        // Brightness changes go to the mic right away; undo any that were not saved.
        if (_mic != null && _micBrightnessAtOpen is int original && original != _brightness.Value)
        {
            try { _mic.SetBrightness(original); } catch (IOException) { }
        }
        _mic?.Dispose();
        _chipFont.Dispose();
        base.OnFormClosed(e);
    }
}
