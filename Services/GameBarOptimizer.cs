using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace G4meBoost.Services
{
    public static class GameBarOptimizer
    {
        private const string GameBarPath = @"SOFTWARE\Microsoft\GameBar";
        private const string GameDvrPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR";
        private const string GameStorePath = @"System\GameConfigStore";
        private const string MousePath = @"Control Panel\Mouse";
        private const string StickyKeysPath = @"Control Panel\Accessibility\StickyKeys";
        private const string FilterKeysPath = @"Control Panel\Accessibility\Keyboard Response";
        private const string ToggleKeysPath = @"Control Panel\Accessibility\ToggleKeys";

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, int[] pvParam, uint fWinIni);

        private const uint SPI_SETMOUSE = 0x0004;
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;

        // ── Game Bar ──
        public static void DisableGameBar()
        {
            using var key = Registry.CurrentUser.OpenSubKey(GameBarPath, true)
                            ?? Registry.CurrentUser.CreateSubKey(GameBarPath);
            key?.SetValue("AllowAutoGameMode", 0, RegistryValueKind.DWord);
            key?.SetValue("AutoGameModeEnabled", 0, RegistryValueKind.DWord);

            using var dvr = Registry.CurrentUser.OpenSubKey(GameDvrPath, true)
                            ?? Registry.CurrentUser.CreateSubKey(GameDvrPath);
            dvr?.SetValue("AppCaptureEnabled", 0, RegistryValueKind.DWord);

            using var policy = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\GameDVR", true)
                               ?? Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Policies\Microsoft\Windows\GameDVR");
            policy?.SetValue("AllowGameDVR", 0, RegistryValueKind.DWord);
        }

        public static void EnableGameBar()
        {
            using var key = Registry.CurrentUser.OpenSubKey(GameBarPath, true);
            key?.SetValue("AllowAutoGameMode", 1, RegistryValueKind.DWord);
            key?.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord);

            using var dvr = Registry.CurrentUser.OpenSubKey(GameDvrPath, true);
            dvr?.SetValue("AppCaptureEnabled", 1, RegistryValueKind.DWord);

            using var policy = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\GameDVR", true);
            policy?.DeleteValue("AllowGameDVR", false);
        }

        public static bool IsGameBarDisabled()
        {
            using var dvr = Registry.CurrentUser.OpenSubKey(GameDvrPath);
            return dvr?.GetValue("AppCaptureEnabled") is int v && v == 0;
        }

        // ── Game DVR ──
        public static void DisableGameDvr()
        {
            using var key = Registry.CurrentUser.OpenSubKey(GameStorePath, true)
                            ?? Registry.CurrentUser.CreateSubKey(GameStorePath);
            key?.SetValue("GameDVR_Enabled", 0, RegistryValueKind.DWord);
            key?.SetValue("GameDVR_FSEBehavior", 2, RegistryValueKind.DWord);
        }

        public static void EnableGameDvr()
        {
            using var key = Registry.CurrentUser.OpenSubKey(GameStorePath, true);
            key?.SetValue("GameDVR_Enabled", 1, RegistryValueKind.DWord);
            key?.DeleteValue("GameDVR_FSEBehavior", false);
        }

        public static bool IsGameDvrDisabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(GameStorePath);
            return key?.GetValue("GameDVR_Enabled") is int v && v == 0;
        }

        // ── Fullscreen Optimizations ──
        public static void DisableFullscreenOptimizations()
        {
            using var key = Registry.CurrentUser.OpenSubKey(GameStorePath, true)
                            ?? Registry.CurrentUser.CreateSubKey(GameStorePath);
            key?.SetValue("GameDVR_FSEBehaviorMode", 2, RegistryValueKind.DWord);
            key?.SetValue("GameDVR_HonorUserFSEBehaviorMode", 1, RegistryValueKind.DWord);
            key?.SetValue("GameDVR_DXGIHonorFSEWindowsCompatible", 1, RegistryValueKind.DWord);
        }

        public static void EnableFullscreenOptimizations()
        {
            using var key = Registry.CurrentUser.OpenSubKey(GameStorePath, true);
            key?.DeleteValue("GameDVR_FSEBehaviorMode", false);
            key?.DeleteValue("GameDVR_HonorUserFSEBehaviorMode", false);
            key?.DeleteValue("GameDVR_DXGIHonorFSEWindowsCompatible", false);
        }

        public static bool AreFullscreenOptimizationsDisabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(GameStorePath);
            return key?.GetValue("GameDVR_FSEBehaviorMode") is int v && v == 2;
        }

        // ── Game Bar Tips ──
        public static void DisableTips()
        {
            using var key = Registry.CurrentUser.OpenSubKey(GameBarPath, true)
                            ?? Registry.CurrentUser.CreateSubKey(GameBarPath);
            key?.SetValue("ShowStartupPanel", 0, RegistryValueKind.DWord);
        }

        public static void EnableTips()
        {
            using var key = Registry.CurrentUser.OpenSubKey(GameBarPath, true);
            key?.SetValue("ShowStartupPanel", 1, RegistryValueKind.DWord);
        }

        public static bool AreTipsDisabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(GameBarPath);
            return key?.GetValue("ShowStartupPanel") is int v && v == 0;
        }

        // ── Mouse Acceleration (Stage 5.5) ──
        public static void DisableMouseAcceleration()
        {
            using var key = Registry.CurrentUser.OpenSubKey(MousePath, true)
                            ?? Registry.CurrentUser.CreateSubKey(MousePath);
            key?.SetValue("MouseSpeed", "0", RegistryValueKind.String);
            key?.SetValue("MouseThreshold1", "0", RegistryValueKind.String);
            key?.SetValue("MouseThreshold2", "0", RegistryValueKind.String);

            SystemParametersInfo(SPI_SETMOUSE, 0, new[] { 0, 0, 0 }, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
        }

        public static void EnableMouseAcceleration()
        {
            using var key = Registry.CurrentUser.OpenSubKey(MousePath, true);
            key?.SetValue("MouseSpeed", "1", RegistryValueKind.String);
            key?.SetValue("MouseThreshold1", "6", RegistryValueKind.String);
            key?.SetValue("MouseThreshold2", "10", RegistryValueKind.String);

            SystemParametersInfo(SPI_SETMOUSE, 0, new[] { 6, 10, 1 }, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
        }

        public static bool IsMouseAccelerationDisabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(MousePath);
            return key?.GetValue("MouseSpeed")?.ToString() == "0";
        }

        // ── Sticky & Filter Keys (Stage 5.5) ──
        public static void DisableStickyKeys()
        {
            using var sticky = Registry.CurrentUser.OpenSubKey(StickyKeysPath, true)
                               ?? Registry.CurrentUser.CreateSubKey(StickyKeysPath);
            sticky?.SetValue("Flags", "506", RegistryValueKind.String);

            using var filter = Registry.CurrentUser.OpenSubKey(FilterKeysPath, true)
                               ?? Registry.CurrentUser.CreateSubKey(FilterKeysPath);
            filter?.SetValue("Flags", "122", RegistryValueKind.String);

            using var toggle = Registry.CurrentUser.OpenSubKey(ToggleKeysPath, true)
                               ?? Registry.CurrentUser.CreateSubKey(ToggleKeysPath);
            toggle?.SetValue("Flags", "58", RegistryValueKind.String);
        }

        public static void EnableStickyKeys()
        {
            using var sticky = Registry.CurrentUser.OpenSubKey(StickyKeysPath, true);
            sticky?.SetValue("Flags", "510", RegistryValueKind.String);

            using var filter = Registry.CurrentUser.OpenSubKey(FilterKeysPath, true);
            filter?.SetValue("Flags", "126", RegistryValueKind.String);

            using var toggle = Registry.CurrentUser.OpenSubKey(ToggleKeysPath, true);
            toggle?.SetValue("Flags", "62", RegistryValueKind.String);
        }

        public static bool AreStickyKeysDisabled()
        {
            using var sticky = Registry.CurrentUser.OpenSubKey(StickyKeysPath);
            return sticky?.GetValue("Flags")?.ToString() == "506";
        }
    }
}
