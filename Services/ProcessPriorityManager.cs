using System;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using G4meBoost.Helpers;
using Microsoft.Win32;

namespace G4meBoost.Services
{
    public static class ProcessPriorityManager
    {
        private const string SystemProfilePath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
        private const string GamesTaskPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games";
        private const string GraphicsDriversPath = @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers";
        private const string KernelPath = @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel";

        [DllImport("ntdll.dll")]
        private static extern int NtSetTimerResolution(uint DesiredResolution, bool SetResolution, out uint CurrentResolution);

        // ── Gaming CPU Priority (MMCSS) ──
        public static void SetGamingPriority()
        {
            using var profile = Registry.LocalMachine.OpenSubKey(SystemProfilePath, true)
                                ?? Registry.LocalMachine.CreateSubKey(SystemProfilePath);
            profile?.SetValue("SystemResponsiveness", 0, RegistryValueKind.DWord);

            using var games = Registry.LocalMachine.OpenSubKey(GamesTaskPath, true)
                              ?? Registry.LocalMachine.CreateSubKey(GamesTaskPath);
            games?.SetValue("Priority", 6, RegistryValueKind.DWord);
            games?.SetValue("Scheduling Category", "High", RegistryValueKind.String);
            games?.SetValue("SFIO Priority", "High", RegistryValueKind.String);
        }

        public static void ResetPriority()
        {
            using var profile = Registry.LocalMachine.OpenSubKey(SystemProfilePath, true);
            profile?.SetValue("SystemResponsiveness", 20, RegistryValueKind.DWord);

            using var games = Registry.LocalMachine.OpenSubKey(GamesTaskPath, true);
            games?.SetValue("Priority", 2, RegistryValueKind.DWord);
            games?.SetValue("Scheduling Category", "Medium", RegistryValueKind.String);
            games?.SetValue("SFIO Priority", "Normal", RegistryValueKind.String);
        }

        public static bool IsGamingPrioritySet()
        {
            using var games = Registry.LocalMachine.OpenSubKey(GamesTaskPath);
            return games?.GetValue("Priority") is int v && v >= 6;
        }

        // ── GPU Priority ──
        public static void SetGpuPriority()
        {
            using var games = Registry.LocalMachine.OpenSubKey(GamesTaskPath, true)
                              ?? Registry.LocalMachine.CreateSubKey(GamesTaskPath);
            games?.SetValue("GPU Priority", 8, RegistryValueKind.DWord);
        }

        public static void ResetGpuPriority()
        {
            using var games = Registry.LocalMachine.OpenSubKey(GamesTaskPath, true);
            games?.SetValue("GPU Priority", 2, RegistryValueKind.DWord);
        }

        public static bool IsGpuPriorityMax()
        {
            using var games = Registry.LocalMachine.OpenSubKey(GamesTaskPath);
            return games?.GetValue("GPU Priority") is int v && v >= 8;
        }

        // ── High Resolution Timer ──
        public static void EnableHighResTimer()
        {
            using var key = Registry.LocalMachine.OpenSubKey(KernelPath, true)
                            ?? Registry.LocalMachine.CreateSubKey(KernelPath);
            key?.SetValue("GlobalTimerResolutionRequests", 1, RegistryValueKind.DWord);
            try { NtSetTimerResolution(5000, true, out _); } catch { }
        }

        public static void DisableHighResTimer()
        {
            using var key = Registry.LocalMachine.OpenSubKey(KernelPath, true);
            key?.SetValue("GlobalTimerResolutionRequests", 0, RegistryValueKind.DWord);
            try { NtSetTimerResolution(5000, false, out _); } catch { }
        }

        public static bool IsHighResTimerEnabled()
        {
            using var key = Registry.LocalMachine.OpenSubKey(KernelPath);
            return key?.GetValue("GlobalTimerResolutionRequests") is int v && v == 1;
        }

        // ── Hardware-Accelerated GPU Scheduling (HAGS) (Stage 5.5) ──
        public static void EnableHags()
        {
            using var key = Registry.LocalMachine.OpenSubKey(GraphicsDriversPath, true)
                            ?? Registry.LocalMachine.CreateSubKey(GraphicsDriversPath);
            key?.SetValue("HwSchMode", 2, RegistryValueKind.DWord);
        }

        public static void DisableHags()
        {
            using var key = Registry.LocalMachine.OpenSubKey(GraphicsDriversPath, true);
            key?.SetValue("HwSchMode", 1, RegistryValueKind.DWord);
        }

        public static bool IsHagsEnabled()
        {
            using var key = Registry.LocalMachine.OpenSubKey(GraphicsDriversPath);
            return key?.GetValue("HwSchMode") is int v && v == 2;
        }

        // ── CPU Core Parking (Stage 5.5) ──
        private const string SubProcessor = "54533251-82be-4824-96c1-47b60b740d00";
        private const string CpMinCores = "0cc5b647-c1df-4637-891a-dec35c318583";

        public static void DisableCoreParking()
        {
            CmdHelper.Run("powercfg.exe", $"/setacvalueindex scheme_current {SubProcessor} {CpMinCores} 100");
            CmdHelper.Run("powercfg.exe", "/setactive scheme_current");
        }

        public static void EnableCoreParking()
        {
            CmdHelper.Run("powercfg.exe", $"/setacvalueindex scheme_current {SubProcessor} {CpMinCores} 5");
            CmdHelper.Run("powercfg.exe", "/setactive scheme_current");
        }

        public static bool IsCoreParkingDisabled()
        {
            try
            {
                var (_, output) = CmdHelper.Run("powercfg.exe", $"/qh scheme_current {SubProcessor} {CpMinCores}");
                int idx = output.IndexOf("0cc5b647", StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    string tail = output.Substring(idx);
                    // Look for AC setting hex index (e.g. 0x00000064 = 100%)
                    var matches = Regex.Matches(tail, @"0x([0-9a-fA-F]{8})");
                    if (matches.Count > 0)
                    {
                        // Skip min/max/inc bounds: AC index is the 4th hex value if bounds exist, or check last two
                        // Even safer: check last two 0x... values (AC and DC)
                        if (matches.Count >= 2)
                        {
                            string acHex = matches[matches.Count - 2].Groups[1].Value;
                            int acVal = Convert.ToInt32(acHex, 16);
                            return acVal >= 100;
                        }
                    }
                }
            }
            catch { }
            return false;
        }
    }
}
