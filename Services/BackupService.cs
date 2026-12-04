using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using G4meBoost.Helpers;
using Microsoft.Win32;

namespace G4meBoost.Services
{
    public class RegistryValueBackup
    {
        public string Hive { get; set; } = "HKCU";
        public string SubKey { get; set; } = "";
        public string ValueName { get; set; } = "";
        public bool Existed { get; set; }
        public string ValueKind { get; set; } = "DWord";
        public string? StringValue { get; set; }
        public int? IntValue { get; set; }
    }

    public class SystemDefaultsBackup
    {
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string PowerPlanGuid { get; set; } = PowerPlanOptimizer.BalancedGuid;
        public int CoreParkingAc { get; set; } = 5;
        public Dictionary<string, int> ServiceStartTypes { get; set; } = new();
        public List<RegistryValueBackup> RegistryValues { get; set; } = new();
    }

    public static class BackupService
    {
        private static readonly string BackupFilePath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "backup_defaults.json");

        private static readonly string[] TrackedServices =
        {
            "SysMain", "WSearch", "DiagTrack", "dmwappushservice", "WerSvc", "MapsBroker", "Fax"
        };

        private static readonly (string Hive, string SubKey, string ValueName)[] TrackedRegistryKeys =
        {
            ("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex"),
            ("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness"),
            ("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Priority"),
            ("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "GPU Priority"),
            ("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Scheduling Category"),
            ("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "SFIO Priority"),
            ("HKLM", @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode"),
            ("HKLM", @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests"),

            ("HKCU", @"Control Panel\Desktop", "MenuShowDelay"),
            ("HKCU", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAnimations"),
            ("HKCU", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ListviewShadow"),
            ("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting"),
            ("HKCU", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency"),
            ("HKCU", @"SOFTWARE\Microsoft\Windows\DWM", "EnableAeroPeek"),

            ("HKCU", @"SOFTWARE\Microsoft\GameBar", "AllowAutoGameMode"),
            ("HKCU", @"SOFTWARE\Microsoft\GameBar", "AutoGameModeEnabled"),
            ("HKCU", @"SOFTWARE\Microsoft\GameBar", "ShowStartupPanel"),
            ("HKCU", @"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled"),
            ("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR"),
            ("HKCU", @"System\GameConfigStore", "GameDVR_Enabled"),
            ("HKCU", @"System\GameConfigStore", "GameDVR_FSEBehavior"),
            ("HKCU", @"System\GameConfigStore", "GameDVR_FSEBehaviorMode"),
            ("HKCU", @"System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode"),
            ("HKCU", @"System\GameConfigStore", "GameDVR_DXGIHonorFSEWindowsCompatible"),

            ("HKCU", @"Control Panel\Mouse", "MouseSpeed"),
            ("HKCU", @"Control Panel\Mouse", "MouseThreshold1"),
            ("HKCU", @"Control Panel\Mouse", "MouseThreshold2"),
            ("HKCU", @"Control Panel\Accessibility\StickyKeys", "Flags"),
            ("HKCU", @"Control Panel\Accessibility\Keyboard Response", "Flags"),
            ("HKCU", @"Control Panel\Accessibility\ToggleKeys", "Flags"),
        };

        public static bool HasBackup() => File.Exists(BackupFilePath);

        /// <summary>Snapshots original system state to backup_defaults.json if it doesn't exist yet.</summary>
        public static void EnsureBackupExists()
        {
            if (File.Exists(BackupFilePath)) return;

            try
            {
                var backup = new SystemDefaultsBackup
                {
                    PowerPlanGuid = PowerPlanOptimizer.GetActivePlanGuid(),
                    CoreParkingAc = ReadCurrentCoreParkingAc()
                };

                // 1. Services
                foreach (var svc in TrackedServices)
                {
                    try
                    {
                        using var key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{svc}");
                        if (key?.GetValue("Start") is int startVal)
                            backup.ServiceStartTypes[svc] = startVal;
                    }
                    catch { }
                }

                // 2. Fixed Registry Keys
                foreach (var (hive, subKey, valName) in TrackedRegistryKeys)
                {
                    backup.RegistryValues.Add(ReadRegistryBackup(hive, subKey, valName));
                }

                // 3. Dynamic Network Interfaces
                try
                {
                    const string ifacesPath = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces";
                    using var ifaces = Registry.LocalMachine.OpenSubKey(ifacesPath);
                    if (ifaces != null)
                    {
                        foreach (var sub in ifaces.GetSubKeyNames())
                        {
                            string fullSub = $@"{ifacesPath}\{sub}";
                            using var iface = ifaces.OpenSubKey(sub);
                            var ip = iface?.GetValue("DhcpIPAddress") as string ?? iface?.GetValue("IPAddress") as string;
                            if (string.IsNullOrEmpty(ip) || ip == "0.0.0.0") continue;

                            backup.RegistryValues.Add(ReadRegistryBackup("HKLM", fullSub, "TcpNoDelay"));
                            backup.RegistryValues.Add(ReadRegistryBackup("HKLM", fullSub, "TcpAckFrequency"));
                        }
                    }
                }
                catch { }

                string json = JsonSerializer.Serialize(backup, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(BackupFilePath, json);
            }
            catch { }
        }

        private static RegistryValueBackup ReadRegistryBackup(string hive, string subKey, string valName)
        {
            var entry = new RegistryValueBackup { Hive = hive, SubKey = subKey, ValueName = valName };
            try
            {
                var root = hive == "HKLM" ? Registry.LocalMachine : Registry.CurrentUser;
                using var key = root.OpenSubKey(subKey);
                if (key != null)
                {
                    object? val = key.GetValue(valName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if (val != null)
                    {
                        entry.Existed = true;
                        var kind = key.GetValueKind(valName);
                        entry.ValueKind = kind.ToString();
                        if (kind == RegistryValueKind.DWord && val is int iv)
                            entry.IntValue = iv;
                        else
                            entry.StringValue = val.ToString();
                    }
                }
            }
            catch { }
            return entry;
        }

        private static int ReadCurrentCoreParkingAc()
        {
            try
            {
                var (_, output) = CmdHelper.Run("powercfg.exe",
                    "/qh scheme_current 54533251-82be-4824-96c1-47b60b740d00 0cc5b647-c1df-4637-891a-dec35c318583");
                int idx = output.IndexOf("0cc5b647", StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    var matches = Regex.Matches(output.Substring(idx), @"0x([0-9a-fA-F]{8})");
                    if (matches.Count >= 2)
                        return Convert.ToInt32(matches[matches.Count - 2].Groups[1].Value, 16);
                }
            }
            catch { }
            return 5;
        }

        /// <summary>Restores all tracked registry keys, services, and power plan from backup_defaults.json.</summary>
        public static void RestoreToStock()
        {
            if (!File.Exists(BackupFilePath))
            {
                // Fallback: set balanced and enable services
                PowerPlanOptimizer.SetBalanced();
                ServiceOptimizer.EnableAll();
                return;
            }

            try
            {
                string json = File.ReadAllText(BackupFilePath);
                var backup = JsonSerializer.Deserialize<SystemDefaultsBackup>(json);
                if (backup == null) return;

                // 1. Restore Services
                foreach (var kv in backup.ServiceStartTypes)
                {
                    try
                    {
                        string startMode = kv.Value switch
                        {
                            2 => "auto",
                            3 => "demand",
                            4 => "disabled",
                            _ => "demand"
                        };
                        CmdHelper.SetServiceStartup(kv.Key, startMode);
                        if (kv.Value == 2)
                            CmdHelper.RunSc(kv.Key, "start");
                    }
                    catch { }
                }

                // 2. Restore Registry Values
                foreach (var entry in backup.RegistryValues)
                {
                    try
                    {
                        var root = entry.Hive == "HKLM" ? Registry.LocalMachine : Registry.CurrentUser;
                        if (!entry.Existed)
                        {
                            using var key = root.OpenSubKey(entry.SubKey, true);
                            key?.DeleteValue(entry.ValueName, false);
                        }
                        else
                        {
                            using var key = root.OpenSubKey(entry.SubKey, true) ?? root.CreateSubKey(entry.SubKey);
                            if (entry.ValueKind == "DWord" && entry.IntValue.HasValue)
                                key?.SetValue(entry.ValueName, entry.IntValue.Value, RegistryValueKind.DWord);
                            else if (entry.StringValue != null)
                                key?.SetValue(entry.ValueName, entry.StringValue, RegistryValueKind.String);
                        }
                    }
                    catch { }
                }

                // 3. Restore Power Plan & Core Parking
                if (!string.IsNullOrWhiteSpace(backup.PowerPlanGuid))
                    CmdHelper.Run("powercfg.exe", $"/setactive {backup.PowerPlanGuid}");

                CmdHelper.Run("powercfg.exe",
                    $"/setacvalueindex scheme_current 54533251-82be-4824-96c1-47b60b740d00 0cc5b647-c1df-4637-891a-dec35c318583 {backup.CoreParkingAc}");
                CmdHelper.Run("powercfg.exe", "/setactive scheme_current");
            }
            catch { }
        }
    }
}
