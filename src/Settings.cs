using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nfgss;

public enum FillMode
{
    /// <summary>Show the whole image, letterboxing with black bars (no cropping).</summary>
    Fit,
    /// <summary>Fill the whole screen, cropping the overflow (macOS-like).</summary>
    Fill,
}

/// <summary>
/// User configuration, persisted as JSON under %APPDATA%\nfgss\settings.json.
/// </summary>
public sealed class Settings
{
    public List<string> Folders { get; set; } = new();
    public bool Recursive { get; set; } = true;

    /// <summary>Images smaller than either bound (in pixels) are skipped.</summary>
    public int MinWidth { get; set; } = 800;
    public int MinHeight { get; set; } = 600;

    /// <summary>How long each image stays before advancing.</summary>
    public double DisplaySeconds { get; set; } = 8.0;

    /// <summary>Crossfade duration between images.</summary>
    public double FadeSeconds { get; set; } = 1.5;

    public FillMode Fill { get; set; } = FillMode.Fit;

    [JsonIgnore]
    public static string ConfigDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "nfgss");

    [JsonIgnore]
    public static string ConfigPath => Path.Combine(ConfigDirectory, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static Settings Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                var loaded = JsonSerializer.Deserialize<Settings>(json, JsonOptions);
                if (loaded != null)
                    return loaded;
            }
        }
        catch
        {
            // Corrupt/unreadable settings fall back to defaults rather than crashing the saver.
        }
        return new Settings();
    }

    public void Save()
    {
        Directory.CreateDirectory(ConfigDirectory);
        var json = JsonSerializer.Serialize(this, JsonOptions);
        File.WriteAllText(ConfigPath, json);
    }
}
