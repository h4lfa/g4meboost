using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace G4meBoost.Services
{
    public class TrackedGameItem
    {
        public string Name { get; set; } = "";
        public string ExeName { get; set; } = ""; // e.g., "cs2.exe" or "cs2"
        public string FullPath { get; set; } = "";
    }

    public class UserSettings
    {
        public int SchemaVersion { get; set; } = 0;
        public string Language { get; set; } = "ru";
        public bool AutoCleanRamOnGameMode { get; set; } = true;
        public bool MinimizeToTray { get; set; } = true;
        public bool AutoDetectGames { get; set; } = false;
        public bool AutoKillProcesses { get; set; } = false;
        public string ActivePreset { get; set; } = "Custom";
        public List<TrackedGameItem> TrackedGames { get; set; } = new();
        public List<string> KillTargetProcesses { get; set; } = new()
        {
            "chrome", "msedge", "opera"
        };
        public List<string> CustomKillTargetProcesses { get; set; } = new();
    }

    public static class SettingsManager
    {
        private const int CurrentSchemaVersion = 2;
        private static readonly string SettingsFilePath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "settings.json");

        public static UserSettings Load()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    string json = File.ReadAllText(SettingsFilePath);
                    var settings = JsonSerializer.Deserialize<UserSettings>(json);
                    if (settings != null)
                    {
                        settings.TrackedGames ??= new();
                        settings.KillTargetProcesses ??= new();
                        settings.CustomKillTargetProcesses ??= new();
                        if (settings.SchemaVersion < CurrentSchemaVersion)
                        {
                            var legacyDefaults = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                            {
                                "EpicGamesLauncher", "Battle.net", "EADesktop", "OneDrive"
                            };
                            settings.KillTargetProcesses.RemoveAll(p => legacyDefaults.Contains(p));
                            settings.SchemaVersion = CurrentSchemaVersion;
                            Save(settings);
                        }
                        return settings;
                    }
                }
            }
            catch { }
            return new UserSettings { SchemaVersion = CurrentSchemaVersion };
        }

        public static void Save(UserSettings settings)
        {
            try
            {
                string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsFilePath, json);
            }
            catch { }
        }
    }
}
