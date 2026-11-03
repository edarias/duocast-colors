using System.Text.Json;

namespace DuoCastColors;

internal sealed record Favorite(string Name, EffectSettings Look);

internal sealed class AppState
{
    /// <summary>The look last saved to the mic (the mic cannot report which effect it holds).</summary>
    public EffectSettings Current { get; set; } = SettingsStore.Default;
    public List<Favorite> Favorites { get; set; } = [];
}

internal static class SettingsStore
{
    public const int MaxFavorites = 8;

    private static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DuoCastColors");
    private static readonly string FilePath = Path.Combine(Dir, "settings.json");

    public static EffectSettings Default => new(EffectKind.Solid, Color.FromArgb(0, 0, 255), Color.FromArgb(255, 0, 0), 4, 100);

    public static bool Exists => File.Exists(FilePath);

    private sealed class LookDto
    {
        public string? Kind { get; set; }
        public string? Color1 { get; set; }
        public string? Color2 { get; set; }
        public double Seconds { get; set; } = 4;
        public int Brightness { get; set; } = 100;
    }

    private sealed class FavoriteDto
    {
        public string? Name { get; set; }
        public LookDto? Look { get; set; }
    }

    private sealed class FileDto
    {
        public LookDto? Current { get; set; }
        public List<FavoriteDto>? Favorites { get; set; }

        // Version 1.0 stored the current look as top-level fields.
        public string? Kind { get; set; }
        public string? Color1 { get; set; }
        public string? Color2 { get; set; }
        public double? Seconds { get; set; }
        public int? Brightness { get; set; }
    }

    public static AppState Load()
    {
        var state = new AppState();
        try
        {
            if (!Exists) return state;
            var f = JsonSerializer.Deserialize<FileDto>(File.ReadAllText(FilePath));
            if (f == null) return state;
            var current = f.Current ?? (f.Kind != null
                ? new LookDto { Kind = f.Kind, Color1 = f.Color1, Color2 = f.Color2, Seconds = f.Seconds ?? 4, Brightness = f.Brightness ?? 100 }
                : null);
            if (current != null) state.Current = FromDto(current);
            foreach (var fav in f.Favorites ?? [])
                if (!string.IsNullOrWhiteSpace(fav.Name) && fav.Look != null)
                    state.Favorites.Add(new Favorite(fav.Name.Trim(), FromDto(fav.Look)));
        }
        catch { /* a damaged file just means starting fresh */ }
        return state;
    }

    public static void Save(AppState state)
    {
        Directory.CreateDirectory(Dir);
        var f = new FileDto
        {
            Current = ToDto(state.Current),
            Favorites = state.Favorites.Select(x => new FavoriteDto { Name = x.Name, Look = ToDto(x.Look) }).ToList(),
        };
        File.WriteAllText(FilePath, JsonSerializer.Serialize(f, new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        }));
    }

    private static EffectSettings FromDto(LookDto d)
    {
        var def = Default;
        var kind = Enum.TryParse<EffectKind>(d.Kind, out var k) ? k : def.Kind;
        return new EffectSettings(kind, ParseColor(d.Color1, def.Color1), ParseColor(d.Color2, def.Color2),
            Math.Clamp(d.Seconds, Effects.MinSeconds, Effects.MaxSeconds), Math.Clamp(d.Brightness, 0, 100));
    }

    private static LookDto ToDto(EffectSettings e) => new()
    {
        Kind = e.Kind.ToString(), Color1 = Html(e.Color1), Color2 = Html(e.Color2), Seconds = e.Seconds, Brightness = e.Brightness,
    };

    private static Color ParseColor(string? s, Color fallback)
    {
        try { return string.IsNullOrEmpty(s) ? fallback : ColorTranslator.FromHtml(s); }
        catch { return fallback; }
    }

    private static string Html(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
}
