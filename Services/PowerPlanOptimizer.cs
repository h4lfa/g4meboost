using G4meBoost.Helpers;
using System;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace G4meBoost.Services
{
    public static class PowerPlanOptimizer
    {
        public const string BalancedGuid = "381b4222-f694-41f0-9685-ff5bb260df2e";
        public const string HighPerfGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
        public const string UltimateGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";

        // Windows 10/11 Power Mode Overlay GUIDs (used on Modern Standby S0ix laptops)
        private static readonly Guid OverlayBalancedGuid = Guid.Empty;
        private static readonly Guid OverlayMaxPerfGuid = new("ded574b5-45a0-4f42-8737-46345c09c238");

        private static string _lastS0ixTarget = "ultimate";

        [DllImport("powrprof.dll")]
        private static extern uint PowerSetActiveOverlayScheme(ref Guid OverlaySchemeGuid);

        [DllImport("powrprof.dll")]
        private static extern uint PowerGetActualOverlayScheme(out Guid ActualOverlayGuid);

        public static void SetBalanced()
        {
            CmdHelper.Run("powercfg.exe", $"/setactive {BalancedGuid}");
            TrySetOverlay(OverlayBalancedGuid);
        }

        public static void SetHighPerformance()
        {
            EnsurePlanExists(HighPerfGuid);
            CmdHelper.Run("powercfg.exe", $"/setactive {HighPerfGuid}");
        }

        public static void SetUltimatePerformance()
        {
            EnsurePlanExists(UltimateGuid);
            CmdHelper.Run("powercfg.exe", $"/setactive {UltimateGuid}");
        }

        private static bool TrySetOverlay(Guid overlayGuid)
        {
            try
            {
                Guid g = overlayGuid;
                return PowerSetActiveOverlayScheme(ref g) == 0;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsMaxPerformanceOverlayActive()
        {
            try
            {
                return PowerGetActualOverlayScheme(out Guid g) == 0 && g == OverlayMaxPerfGuid;
            }
            catch
            {
                return false;
            }
        }

        public static void EnsurePlanExists(string guid)
        {
            var (_, output) = CmdHelper.Run("powercfg.exe", "/list");
            if (!output.Contains(guid, StringComparison.OrdinalIgnoreCase))
            {
                CmdHelper.Run("powercfg.exe", $"/duplicatescheme {guid} {guid}");
            }
        }

        public static bool IsModernStandbySupported()
        {
            var (_, output) = CmdHelper.Run("powercfg.exe", "/a");
            return output.Contains("S0", StringComparison.OrdinalIgnoreCase);
        }

        public static string GetActivePlanGuid()
        {
            var (_, output) = CmdHelper.Run("powercfg.exe", "/getactivescheme");
            var match = Regex.Match(output, @"([0-9a-fA-F\-]{36})");
            return match.Success ? match.Groups[1].Value.ToLowerInvariant() : BalancedGuid;
        }

        private static string GetClassicPlanType()
        {
            var (_, output) = CmdHelper.Run("powercfg.exe", "/getactivescheme");
            var match = Regex.Match(output, @"([0-9a-fA-F\-]{36})");
            string guid = match.Success ? match.Groups[1].Value.ToLowerInvariant() : BalancedGuid;

            if (string.Equals(guid, UltimateGuid, StringComparison.OrdinalIgnoreCase))
                return "ultimate";
            if (string.Equals(guid, HighPerfGuid, StringComparison.OrdinalIgnoreCase))
                return "high";
            if (string.Equals(guid, BalancedGuid, StringComparison.OrdinalIgnoreCase))
                return "balanced";

            if (output.Contains("Ultimate", StringComparison.OrdinalIgnoreCase) ||
                output.Contains("Максимальная", StringComparison.OrdinalIgnoreCase))
                return "ultimate";
            if (output.Contains("High performance", StringComparison.OrdinalIgnoreCase) ||
                output.Contains("Высокая", StringComparison.OrdinalIgnoreCase))
                return "high";
            if (output.Contains("Balanced", StringComparison.OrdinalIgnoreCase) ||
                output.Contains("Сбалансированная", StringComparison.OrdinalIgnoreCase))
                return "balanced";

            return "other";
        }

        public static string GetActivePlanType()
        {
            string classic = GetClassicPlanType();
            if (classic == "ultimate" || classic == "high")
                return classic;

            if (IsMaxPerformanceOverlayActive())
                return _lastS0ixTarget == "high" ? "high" : "ultimate";

            return classic;
        }

        public static void SetPlanByType(string type)
        {
            switch (type?.ToLowerInvariant())
            {
                case "ultimate":
                    SetUltimatePerformance();
                    break;
                case "high":
                    SetHighPerformance();
                    break;
                case "balanced":
                default:
                    SetBalanced();
                    break;
            }
        }

        public static bool TrySetPlanByType(string type, out bool usedOverlayFallback, out bool blockedByModernStandby)
        {
            string target = type?.ToLowerInvariant() ?? "balanced";
            usedOverlayFallback = false;
            blockedByModernStandby = false;

            if (target == "balanced")
            {
                SetBalanced();
                return true;
            }

            SetPlanByType(target);
            string actualClassic = GetClassicPlanType();
            if (string.Equals(actualClassic, target, StringComparison.OrdinalIgnoreCase))
            {
                // Also ensure overlay is reset to balanced when classic high/ultimate is natively active
                TrySetOverlay(OverlayBalancedGuid);
                return true;
            }

            // Classic scheme could not be activated (common on Modern Standby S0ix laptops) -> switch Power Mode Overlay
            if (IsModernStandbySupported() || actualClassic == "balanced")
            {
                _lastS0ixTarget = target;
                if (TrySetOverlay(OverlayMaxPerfGuid) && IsMaxPerformanceOverlayActive())
                {
                    usedOverlayFallback = true;
                    blockedByModernStandby = true;
                    return true;
                }
            }

            blockedByModernStandby = IsModernStandbySupported();
            return false;
        }

        public static bool IsGamingPowerPlanActive()
        {
            string type = GetActivePlanType();
            return type == "high" || type == "ultimate";
        }

        public static string GetActivePlanDisplayName()
        {
            string classic = GetClassicPlanType();
            if (classic == "balanced" && IsMaxPerformanceOverlayActive())
            {
                string label = _lastS0ixTarget == "high"
                    ? Localization.Loc.Get("pwr_high")
                    : Localization.Loc.Get("pwr_ultimate");
                return string.Format(Localization.Loc.Get("pwr_s0ix_tag"), label);
            }

            return classic switch
            {
                "ultimate" => Localization.Loc.Get("pwr_ultimate"),
                "high" => Localization.Loc.Get("pwr_high"),
                "balanced" => Localization.Loc.Get("pwr_balanced"),
                _ => GetActivePlanGuid()
            };
        }
    }
}
