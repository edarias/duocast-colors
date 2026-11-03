namespace DuoCastColors;

internal enum EffectKind { Solid, TwoColors, Breathing, Blink, ColorCycle, RainbowWave }

internal sealed record EffectSettings(EffectKind Kind, Color Color1, Color Color2, double Seconds, int Brightness);

/// <summary>Turns an effect choice into frames (25 per second), one color per LED.</summary>
internal static class Effects
{
    public static readonly (EffectKind Kind, string Name, string Description, bool UsesColor1, bool UsesColor2, bool UsesSpeed)[] All =
    [
        (EffectKind.Solid,       "Solid",        "One steady color",     true,  false, false),
        (EffectKind.TwoColors,   "Two colors",   "One color per LED",    true,  true,  false),
        (EffectKind.Breathing,   "Breathing",    "Fades in and out",     true,  false, true),
        (EffectKind.Blink,       "Blink",        "Swaps two colors",     true,  true,  true),
        (EffectKind.ColorCycle,  "Color cycle",  "All colors in turn",   false, false, true),
        (EffectKind.RainbowWave, "Rainbow wave", "LEDs out of step",     false, false, true),
    ];

    public static (EffectKind Kind, string Name, string Description, bool UsesColor1, bool UsesColor2, bool UsesSpeed) Info(EffectKind kind) =>
        All.First(e => e.Kind == kind);

    public const double MinSeconds = 1, MaxSeconds = DuoCast.MaxFrames / (double)DuoCast.FramesPerSecond;

    public static List<Color[]> Build(EffectSettings s)
    {
        int n = s.Kind is EffectKind.Solid or EffectKind.TwoColors
            ? DuoCast.FramesPerSecond
            : (int)Math.Round(Math.Clamp(s.Seconds, MinSeconds, MaxSeconds) * DuoCast.FramesPerSecond);

        var frames = new List<Color[]>(n);
        for (int i = 0; i < n; i++)
        {
            double t = (double)i / n; // 0..1 through one loop
            frames.Add(s.Kind switch
            {
                EffectKind.Solid => [s.Color1, s.Color1],
                EffectKind.TwoColors => [s.Color1, s.Color2],
                EffectKind.Breathing => Both(Scale(s.Color1, (1 - Math.Cos(2 * Math.PI * t)) / 2)),
                EffectKind.Blink => Both(t < 0.5 ? s.Color1 : s.Color2),
                EffectKind.ColorCycle => Both(Hue(t)),
                EffectKind.RainbowWave => [Hue(t), Hue(t + 1.0 / 3)],
                _ => [Color.Black, Color.Black],
            });
        }
        return frames;
    }

    private static Color[] Both(Color c) => [c, c];

    private static Color Scale(Color c, double k) =>
        Color.FromArgb((int)Math.Round(c.R * k), (int)Math.Round(c.G * k), (int)Math.Round(c.B * k));

    /// <summary>Fully saturated color at hue position 0..1.</summary>
    private static Color Hue(double h)
    {
        h = (h % 1 + 1) % 1 * 6;
        double x = 1 - Math.Abs(h % 2 - 1);
        (double r, double g, double b) = (int)h switch
        {
            0 => (1.0, x, 0.0), 1 => (x, 1.0, 0.0), 2 => (0.0, 1.0, x),
            3 => (0.0, x, 1.0), 4 => (x, 0.0, 1.0), _ => (1.0, 0.0, x),
        };
        return Color.FromArgb((int)(r * 255), (int)(g * 255), (int)(b * 255));
    }
}
