using System.Text.Json;

namespace TooOldFor1Drive;

/// <summary>
/// Loads and saves the configuration file (config.json) next to the executable.
/// </summary>
public static class ConfigManager
{
    private static readonly string ConfigPath = Path.Combine(AppContext.BaseDirectory, "config.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    public static bool Exists() => File.Exists(ConfigPath);

    public static AppConfig Load()
    {
        var json = File.ReadAllText(ConfigPath);
        var config = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);

        if (config is null)
        {
            throw new InvalidOperationException($"The configuration file '{ConfigPath}' is corrupted or empty.");
        }

        return config;
    }

    public static void Save(AppConfig config)
    {
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(ConfigPath, json);
    }
}
