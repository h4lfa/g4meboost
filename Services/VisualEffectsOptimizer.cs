using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace G4meBoost.Services
{
    public static class VisualEffectsOptimizer
    {
        private const string DesktopPath = @"Control Panel\Desktop";
        private const string DwmPath = @"SOFTWARE\Microsoft\Windows\DWM";
        private const string PersonalizePath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private const string ExplorerAdvPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        private const string VisualFxPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects";

        [StructLayout(LayoutKind.Sequential)]
        private struct ANIMATIONINFO
        {
            public uint cbSize;
            public int iMinAnimate;
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref ANIMATIONINFO pvParam, uint fWinIni);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, out bool pvParam, uint fWinIni);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, uint Msg, IntPtr wParam, string lParam,
            uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        private static readonly IntPtr HWND_BROADCAST = new(0xFFFF);
        private const uint WM_SETTINGCHANGE = 0x001A;
        private const uint SMTO_ABORTIFHUNG = 0x0002;

        private const uint SPI_SETANIMATION = 0x0049;
        private const uint SPI_SETMENUANIMATION = 0x1003;
        private const uint SPI_SETCOMBOBOXANIMATION = 0x1005;
        private const uint SPI_SETLISTBOXSMOOTHSCROLLING = 0x1007;
        private const uint SPI_SETTOOLTIPANIMATION = 0x1017;
        private const uint SPI_GETDROPSHADOW = 0x1024;
        private const uint SPI_SETDROPSHADOW = 0x1025;
        private const uint SPI_SETUIEFFECTS = 0x103F;
        private const uint SPI_SETCLIENTAREAANIMATION = 0x1043;

        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;
        private const uint SPIF_BOTH = SPIF_UPDATEINIFILE | SPIF_SENDCHANGE;

        public static void DisableAnimations()
        {
            using var key = Registry.CurrentUser.OpenSubKey(DesktopPath, true)
                            ?? Registry.CurrentUser.CreateSubKey(DesktopPath);
            key?.SetValue("MenuShowDelay", "0", RegistryValueKind.String);

            using var explorer = Registry.CurrentUser.OpenSubKey(ExplorerAdvPath, true)
                                 ?? Registry.CurrentUser.CreateSubKey(ExplorerAdvPath);
            explorer?.SetValue("TaskbarAnimations", 0, RegistryValueKind.DWord);

            using var vfx = Registry.CurrentUser.OpenSubKey(VisualFxPath, true)
                            ?? Registry.CurrentUser.CreateSubKey(VisualFxPath);
            vfx?.SetValue("VisualFXSetting", 2, RegistryValueKind.DWord);

            var anim = new ANIMATIONINFO { cbSize = (uint)Marshal.SizeOf<ANIMATIONINFO>(), iMinAnimate = 0 };
            SystemParametersInfo(SPI_SETANIMATION, anim.cbSize, ref anim, SPIF_BOTH);
            SystemParametersInfo(SPI_SETCLIENTAREAANIMATION, 0, IntPtr.Zero, SPIF_BOTH);
            SystemParametersInfo(SPI_SETMENUANIMATION, 0, IntPtr.Zero, SPIF_BOTH);
            SystemParametersInfo(SPI_SETCOMBOBOXANIMATION, 0, IntPtr.Zero, SPIF_BOTH);
            SystemParametersInfo(SPI_SETLISTBOXSMOOTHSCROLLING, 0, IntPtr.Zero, SPIF_BOTH);
            SystemParametersInfo(SPI_SETTOOLTIPANIMATION, 0, IntPtr.Zero, SPIF_BOTH);
            SystemParametersInfo(SPI_SETUIEFFECTS, 0, IntPtr.Zero, SPIF_BOTH);

            // Preserve shadow preference if shadows were not explicitly disabled
            if (!AreShadowsDisabledRegistry())
                SystemParametersInfo(SPI_SETDROPSHADOW, 0, new IntPtr(1), SPIF_BOTH);

            SendMessageTimeout(HWND_BROADCAST, WM_SETTINGCHANGE, IntPtr.Zero, "WindowMetrics", SMTO_ABORTIFHUNG, 500, out _);
        }

        public static void EnableAnimations()
        {
            using var key = Registry.CurrentUser.OpenSubKey(DesktopPath, true);
            key?.SetValue("MenuShowDelay", "400", RegistryValueKind.String);

            using var explorer = Registry.CurrentUser.OpenSubKey(ExplorerAdvPath, true);
            explorer?.SetValue("TaskbarAnimations", 1, RegistryValueKind.DWord);

            using var vfx = Registry.CurrentUser.OpenSubKey(VisualFxPath, true);
            vfx?.SetValue("VisualFXSetting", 0, RegistryValueKind.DWord);

            SystemParametersInfo(SPI_SETUIEFFECTS, 0, new IntPtr(1), SPIF_BOTH);
            var anim = new ANIMATIONINFO { cbSize = (uint)Marshal.SizeOf<ANIMATIONINFO>(), iMinAnimate = 1 };
            SystemParametersInfo(SPI_SETANIMATION, anim.cbSize, ref anim, SPIF_BOTH);
            SystemParametersInfo(SPI_SETCLIENTAREAANIMATION, 0, new IntPtr(1), SPIF_BOTH);
            SystemParametersInfo(SPI_SETMENUANIMATION, 0, new IntPtr(1), SPIF_BOTH);
            SystemParametersInfo(SPI_SETCOMBOBOXANIMATION, 0, new IntPtr(1), SPIF_BOTH);
            SystemParametersInfo(SPI_SETLISTBOXSMOOTHSCROLLING, 0, new IntPtr(1), SPIF_BOTH);
            SystemParametersInfo(SPI_SETTOOLTIPANIMATION, 0, new IntPtr(1), SPIF_BOTH);

            if (AreShadowsDisabledRegistry())
                SystemParametersInfo(SPI_SETDROPSHADOW, 0, IntPtr.Zero, SPIF_BOTH);

            SendMessageTimeout(HWND_BROADCAST, WM_SETTINGCHANGE, IntPtr.Zero, "WindowMetrics", SMTO_ABORTIFHUNG, 500, out _);
        }

        public static bool AreAnimationsDisabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(DesktopPath);
            return key?.GetValue("MenuShowDelay") as string == "0";
        }

        public static void DisableTransparency()
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizePath, true)
                            ?? Registry.CurrentUser.CreateSubKey(PersonalizePath);
            key?.SetValue("EnableTransparency", 0, RegistryValueKind.DWord);

            SendMessageTimeout(HWND_BROADCAST, WM_SETTINGCHANGE, IntPtr.Zero, "ImmersiveColorSet", SMTO_ABORTIFHUNG, 1000, out _);
        }

        public static void EnableTransparency()
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizePath, true)
                            ?? Registry.CurrentUser.CreateSubKey(PersonalizePath);
            key?.SetValue("EnableTransparency", 1, RegistryValueKind.DWord);

            SendMessageTimeout(HWND_BROADCAST, WM_SETTINGCHANGE, IntPtr.Zero, "ImmersiveColorSet", SMTO_ABORTIFHUNG, 1000, out _);
        }

        public static bool IsTransparencyDisabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizePath);
            return key?.GetValue("EnableTransparency") is int v && v == 0;
        }

        public static void DisableShadows()
        {
            using var dwm = Registry.CurrentUser.OpenSubKey(DwmPath, true)
                            ?? Registry.CurrentUser.CreateSubKey(DwmPath);
            dwm?.SetValue("EnableAeroPeek", 0, RegistryValueKind.DWord);

            using var explorer = Registry.CurrentUser.OpenSubKey(ExplorerAdvPath, true)
                                 ?? Registry.CurrentUser.CreateSubKey(ExplorerAdvPath);
            explorer?.SetValue("ListviewShadow", 0, RegistryValueKind.DWord);

            SystemParametersInfo(SPI_SETDROPSHADOW, 0, IntPtr.Zero, SPIF_BOTH);
            SendMessageTimeout(HWND_BROADCAST, WM_SETTINGCHANGE, IntPtr.Zero, "WindowMetrics", SMTO_ABORTIFHUNG, 500, out _);
        }

        public static void EnableShadows()
        {
            using var dwm = Registry.CurrentUser.OpenSubKey(DwmPath, true);
            dwm?.SetValue("EnableAeroPeek", 1, RegistryValueKind.DWord);

            using var explorer = Registry.CurrentUser.OpenSubKey(ExplorerAdvPath, true);
            explorer?.SetValue("ListviewShadow", 1, RegistryValueKind.DWord);

            SystemParametersInfo(SPI_SETDROPSHADOW, 0, new IntPtr(1), SPIF_BOTH);
            SendMessageTimeout(HWND_BROADCAST, WM_SETTINGCHANGE, IntPtr.Zero, "WindowMetrics", SMTO_ABORTIFHUNG, 500, out _);
        }

        private static bool AreShadowsDisabledRegistry()
        {
            using var explorer = Registry.CurrentUser.OpenSubKey(ExplorerAdvPath);
            return explorer?.GetValue("ListviewShadow") is int v && v == 0;
        }

        public static bool AreShadowsDisabled()
        {
            if (SystemParametersInfo(SPI_GETDROPSHADOW, 0, out bool dropShadow, 0) && !dropShadow)
                return true;
            return AreShadowsDisabledRegistry();
        }
    }
}
