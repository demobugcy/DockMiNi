using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Windows.Media;

namespace DockMini.Helpers;

public class AppSettings
{
    public int WinLeft { get; set; } = -1;
    public int WinTop { get; set; } = -1;
    public int WinWidth { get; set; } = -1;
    public int WinHeight { get; set; } = -1;

    public double FontSize { get; set; } = 12;
    public string FontColor { get; set; } = "Gray";
    public double Opacity { get; set; } = 0.6;
    public int NovelLineCount { get; set; } = 3;

    public bool HasBgColor { get; set; } = false;
    public string BgColor { get; set; } = "Black";

    public int PositionMode { get; set; } = 3;
    public bool PositionLocked { get; set; } = true;

    public int AutoHideSeconds { get; set; } = 0;

    public string NovelDefaultFolder { get; set; } = string.Empty;
    public string VideoDefaultFolder { get; set; } = string.Empty;

    public int CurrentMode { get; set; } = 0;

    public int FundRefreshSeconds { get; set; } = 60;

    public List<FundSettings> Funds { get; set; } = new();
}

public class FundSettings
{
    public string Code { get; set; } = string.Empty;
    public decimal Share { get; set; } = 0; // 份额（份）
}

public static class SettingsManager
{
    private static readonly string SettingsFilePath = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory,
        "settings.json");

    private static AppSettings? _cachedSettings;

    public static AppSettings Load()
    {
        if (_cachedSettings != null)
            return _cachedSettings;

        try
        {
            if (File.Exists(SettingsFilePath))
            {
                string json = File.ReadAllText(SettingsFilePath);
                _cachedSettings = JsonSerializer.Deserialize<AppSettings>(json);
            }
        }
        catch
        {
        }

        _cachedSettings ??= new AppSettings();
        return _cachedSettings;
    }

    public static void Save()
    {
        if (_cachedSettings == null) return;

        try
        {
            string json = JsonSerializer.Serialize(_cachedSettings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsFilePath, json);
        }
        catch
        {
        }
    }

    public static Color ParseColor(string colorName, Color fallback)
    {
        try
        {
            var result = ColorConverter.ConvertFromString(colorName);
            if (result is Color c)
                return c;
        }
        catch
        {
        }
        return fallback;
    }

    public static string ColorToString(Color color)
    {
        return color.ToString();
    }
}
