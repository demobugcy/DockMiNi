using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace DockMini.Helpers;

public static class BookProgressManager
{
    private static readonly string ProgressFilePath = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory,
        "book_progress.json");

    private static Dictionary<string, int>? _progressCache;

    public static int GetProgress(string filePath)
    {
        if (string.IsNullOrEmpty(filePath)) return 0;

        EnsureLoaded();

        string key = GetFileKey(filePath);
        if (_progressCache != null && _progressCache.TryGetValue(key, out int line))
        {
            return line;
        }
        return 0;
    }

    public static void SaveProgress(string filePath, int lineIndex)
    {
        if (string.IsNullOrEmpty(filePath)) return;

        EnsureLoaded();

        string key = GetFileKey(filePath);
        if (_progressCache == null)
            _progressCache = new Dictionary<string, int>();

        _progressCache[key] = lineIndex;
        SaveToFile();
    }

    private static void EnsureLoaded()
    {
        if (_progressCache != null) return;

        try
        {
            if (File.Exists(ProgressFilePath))
            {
                string json = File.ReadAllText(ProgressFilePath);
                _progressCache = JsonSerializer.Deserialize<Dictionary<string, int>>(json);
            }
        }
        catch
        {
            _progressCache = new Dictionary<string, int>();
        }

        _progressCache ??= new Dictionary<string, int>();
    }

    private static void SaveToFile()
    {
        try
        {
            string? dir = Path.GetDirectoryName(ProgressFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(_progressCache);
            File.WriteAllText(ProgressFilePath, json);
        }
        catch
        {
        }
    }

    private static string GetFileKey(string filePath)
    {
        try
        {
            return Path.GetFullPath(filePath).ToLowerInvariant();
        }
        catch
        {
            return filePath.ToLowerInvariant();
        }
    }
}
