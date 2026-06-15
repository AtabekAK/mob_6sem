using System.Text.Json;
using RectangleTrainer.Core.Enums;

namespace RectangleTrainer.Core.Settings;

public class AppSettings
{
    public bool DarkTheme { get; set; } = false;
    public MeasureMode MeasureMode { get; set; } = MeasureMode.BySides;
    public GameMode GameMode { get; set; } = GameMode.Quiz;
    public bool InfinityLives { get; set; } = false;

    private static readonly string AppDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RectangleTrainer");

    private static readonly string FilePath = Path.Combine(AppDirectory, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new AppSettings();
            var json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save()
    {
        try
        {
            if (!Directory.Exists(AppDirectory))
                Directory.CreateDirectory(AppDirectory);

            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath, json);
        }
        catch
        {
            // настройки не критичны для работы приложения — ошибки сохранения игнорируем
        }
    }
}
