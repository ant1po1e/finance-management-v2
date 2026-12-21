using System.IO;
using System.Text.Json;

namespace TabunganCeritanya.Services;

public sealed class AppSettings
{
    public string Theme { get; set; } = "Light";
    public bool HideBalances { get; set; }
    public string? PinHash { get; set; }
    public string? PinSalt { get; set; }
    public long MonthlyBudget { get; set; }
}

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private readonly string _path;

    public SettingsService(string directory)
    {
        _path = Path.Combine(directory, "settings.json");
        Current = Load();
    }

    public AppSettings Current { get; }

    public void Save() => File.WriteAllText(_path, JsonSerializer.Serialize(Current, Options));

    private AppSettings Load()
    {
        try
        {
            if (!File.Exists(_path)) return new AppSettings();

            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path)) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }
}
