using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using G4meBoost.Localization;
using Microsoft.Win32;

namespace G4meBoost.Services
{
    public class HardwareProfile
    {
        public string CpuName { get; set; } = "Unknown CPU";
        public int PhysicalCores { get; set; }
        public int LogicalThreads { get; set; }
        public string GpuName { get; set; } = "Unknown GPU";
        public string GpuVram { get; set; } = "";
        public string RamSummary { get; set; } = "";
        public string OsVersion { get; set; } = "Windows 11";
        public long TotalRamBytes { get; set; }
    }

    public class TelemetrySnapshot
    {
        public double CpuPercent { get; set; }
        public long TotalRamBytes { get; set; }
        public long UsedByAppsBytes { get; set; }
        public long StandbyCacheBytes { get; set; }
        public long FreeBytes { get; set; }

        public double RamUsedPercent => TotalRamBytes > 0
            ? Math.Clamp((double)(TotalRamBytes - FreeBytes - StandbyCacheBytes) / TotalRamBytes * 100.0, 0, 100)
            : 0;
    }

    public static class SystemInfoService
    {
        // ── Win32 P/Invoke ──

        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME
        {
            public uint dwLowDateTime;
            public uint dwHighDateTime;
            public ulong ToUInt64() => ((ulong)dwHighDateTime << 32) | dwLowDateTime;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(out FILETIME idleTime, out FILETIME kernelTime, out FILETIME userTime);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        [StructLayout(LayoutKind.Sequential)]
        private struct PERFORMANCE_INFORMATION
        {
            public int cb;
            public UIntPtr CommitTotal;
            public UIntPtr CommitLimit;
            public UIntPtr CommitPeak;
            public UIntPtr PhysicalTotal;
            public UIntPtr PhysicalAvailable;
            public UIntPtr SystemCache;
            public UIntPtr KernelTotal;
            public UIntPtr KernelPaged;
            public UIntPtr KernelNonpaged;
            public UIntPtr PageSize;
            public uint HandleCount;
            public uint ProcessCount;
            public uint ThreadCount;
        }

        [DllImport("psapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetPerformanceInfo(out PERFORMANCE_INFORMATION pPerformanceInformation, int size);

        [DllImport("ntdll.dll")]
        private static extern int NtQuerySystemInformation(int SystemInformationClass, IntPtr SystemInformation, int SystemInformationLength, out int ReturnLength);

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_MEMORY_LIST_INFORMATION
        {
            public UIntPtr ZeroPageCount;
            public UIntPtr FreePageCount;
            public UIntPtr ModifiedPageCount;
            public UIntPtr ModifiedNoWritePageCount;
            public UIntPtr BadPageCount;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
            public UIntPtr[] PageCountByPriority;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
            public UIntPtr[] RepurposedPagesByPriority;
            public UIntPtr ModifiedPageCountPageFile;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_LOGICAL_PROCESSOR_INFORMATION
        {
            public UIntPtr ProcessorMask;
            public int Relationship;
            public long Reserved1;
            public long Reserved2;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetLogicalProcessorInformation(IntPtr Buffer, ref uint ReturnLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint GetSystemFirmwareTable(uint FirmwareTableProviderSignature, uint FirmwareTableID, IntPtr pFirmwareTableBuffer, uint BufferSize);

        // Privilege enabling for NtQuerySystemInformation(80)
        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr ProcessHandle, uint DesiredAccess, out IntPtr TokenHandle);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool LookupPrivilegeValue(string? lpSystemName, string lpName, out long lpLuid);

        [StructLayout(LayoutKind.Sequential)]
        private struct TOKEN_PRIVILEGES
        {
            public uint PrivilegeCount;
            public long Luid;
            public uint Attributes;
        }

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool AdjustTokenPrivileges(IntPtr TokenHandle, bool DisableAllPrivileges, ref TOKEN_PRIVILEGES NewState, uint BufferLength, IntPtr PreviousState, IntPtr ReturnLength);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr hObject);

        private static ulong _prevIdle;
        private static ulong _prevKernel;
        private static ulong _prevUser;
        private static bool _hasPrevCpuSample;
        private static bool _privilegeAttempted;

        private static void EnsureProfilePrivilege()
        {
            if (_privilegeAttempted) return;
            _privilegeAttempted = true;
            try
            {
                if (OpenProcessToken(GetCurrentProcess(), 0x0020 | 0x0008, out IntPtr token))
                {
                    if (LookupPrivilegeValue(null, "SeProfileSingleProcessPrivilege", out long luid))
                    {
                        var tp = new TOKEN_PRIVILEGES { PrivilegeCount = 1, Luid = luid, Attributes = 0x00000002 };
                        AdjustTokenPrivileges(token, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero);
                    }
                    CloseHandle(token);
                }
            }
            catch { }
        }

        // ── Hardware Profile (called once at startup) ──

        public static HardwareProfile GetHardwareProfile()
        {
            var profile = new HardwareProfile();

            // 1. CPU
            try
            {
                using var cpuKey = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
                var name = cpuKey?.GetValue("ProcessorNameString")?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(name))
                    profile.CpuName = name;

                profile.LogicalThreads = Environment.ProcessorCount;
                profile.PhysicalCores = GetPhysicalCoreCount();
                if (profile.PhysicalCores <= 0)
                    profile.PhysicalCores = profile.LogicalThreads;
            }
            catch { }

            // 2. GPU (Registry Display Adapters + Active Video Map)
            try
            {
                var candidates = new List<(string Name, long Vram, bool IsDiscrete, string DedupKey)>();

                // Source A: Active video devices from DEVICEMAP\VIDEO
                using (var videoMap = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\VIDEO"))
                {
                    if (videoMap != null)
                    {
                        foreach (var valName in videoMap.GetValueNames())
                        {
                            if (!valName.StartsWith(@"\Device\Video", StringComparison.OrdinalIgnoreCase)) continue;
                            var rawPath = videoMap.GetValue(valName)?.ToString();
                            if (string.IsNullOrWhiteSpace(rawPath)) continue;

                            const string hklmPrefix = @"\Registry\Machine\";
                            if (!rawPath.StartsWith(hklmPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                            string subPath = rawPath.Substring(hklmPrefix.Length);

                            using var adapter = Registry.LocalMachine.OpenSubKey(subPath);
                            TryCollectGpuAdapter(adapter, candidates);
                        }
                    }
                }

                // Source B: All installed display class adapters (0000..9999)
                using (var classKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    if (classKey != null)
                    {
                        foreach (var sub in classKey.GetSubKeyNames())
                        {
                            if (!int.TryParse(sub, out _)) continue;
                            using var adapter = classKey.OpenSubKey(sub);
                            TryCollectGpuAdapter(adapter, candidates);
                        }
                    }
                }

                // Deduplicate by PCI VEN_xxxx&DEV_xxxx or normalized DriverDesc, keeping largest VRAM
                var gpus = candidates
                    .GroupBy(c => c.DedupKey, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.OrderByDescending(x => x.IsDiscrete).ThenByDescending(x => x.Vram).First())
                    .OrderByDescending(g => g.IsDiscrete)
                    .ThenByDescending(g => g.Vram)
                    .ToList();

                if (gpus.Count == 1)
                {
                    profile.GpuName = gpus[0].Name;
                    if (gpus[0].Vram > 0)
                        profile.GpuVram = Loc.FormatBytes(gpus[0].Vram);
                }
                else if (gpus.Count >= 2)
                {
                    profile.GpuName = gpus[0].Name + "\n+ " + string.Join(" + ", gpus.Skip(1).Select(g => g.Name));
                    if (gpus[0].Vram > 0)
                        profile.GpuVram = Loc.FormatBytes(gpus[0].Vram);
                }
            }
            catch { }

            // 3. RAM (SMBIOS physical modules sum + OS usable RAM comparison)
            try
            {
                var memStatus = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(memStatus))
                {
                    long usableBytes = (long)memStatus.ullTotalPhys;
                    profile.TotalRamBytes = usableBytes;

                    var (smbiosBytes, ddrType, speedMhz) = TryGetRamSmbiosInfo();
                    long displayTotalBytes = smbiosBytes > 0 ? smbiosBytes : usableBytes;

                    double totalGb = Math.Round(displayTotalBytes / (1024.0 * 1024.0 * 1024.0), 1);
                    string totalGbStr = totalGb.ToString("0.#", CultureInfo.InvariantCulture);
                    string gbUnit = Loc.Lang == "ru" ? "ГБ" : "GB";

                    string baseSummary;
                    if (!string.IsNullOrEmpty(ddrType) && speedMhz > 0)
                        baseSummary = $"{totalGbStr} {gbUnit} {ddrType} @ {speedMhz} MT/s";
                    else if (speedMhz > 0)
                        baseSummary = $"{totalGbStr} {gbUnit} @ {speedMhz} MHz";
                    else
                        baseSummary = $"{totalGbStr} {gbUnit}";

                    if (smbiosBytes > usableBytes && (smbiosBytes - usableBytes) >= 256L * 1024L * 1024L)
                        profile.RamSummary = string.Format(Loc.Get("hw_ram_usable_fmt"), baseSummary, Loc.FormatBytes(usableBytes));
                    else
                        profile.RamSummary = baseSummary;
                }
            }
            catch { }

            // 4. Windows OS Build
            try
            {
                using var ntKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
                if (ntKey != null)
                {
                    string product = ntKey.GetValue("ProductName")?.ToString() ?? "Windows";
                    string displayVer = ntKey.GetValue("DisplayVersion")?.ToString() ?? "";
                    string buildStr = ntKey.GetValue("CurrentBuildNumber")?.ToString() ?? "";
                    string ubr = ntKey.GetValue("UBR")?.ToString() ?? "";

                    if (int.TryParse(buildStr, out int build) && build >= 22000)
                        product = product.Replace("Windows 10", "Windows 11");

                    string buildFull = string.IsNullOrEmpty(ubr) ? buildStr : $"{buildStr}.{ubr}";
                    profile.OsVersion = string.IsNullOrEmpty(displayVer)
                        ? $"{product} (Build {buildFull})"
                        : $"{product} {displayVer} (Build {buildFull})";
                }
            }
            catch { }

            return profile;
        }

        private static readonly string[] VirtualGpuKeywords =
        {
            "Basic Display", "Basic Render", "Virtual", "Remote", "Indirect",
            "Parsec", "Spacedesk", "Citrix", "Mirror", "Hyper-V"
        };

        private static void TryCollectGpuAdapter(RegistryKey? adapter, List<(string Name, long Vram, bool IsDiscrete, string DedupKey)> list)
        {
            if (adapter == null) return;
            var desc = adapter.GetValue("DriverDesc")?.ToString()?.Trim();
            if (string.IsNullOrEmpty(desc)) return;
            if (VirtualGpuKeywords.Any(k => desc.Contains(k, StringComparison.OrdinalIgnoreCase)))
                return;

            var matchingId = adapter.GetValue("MatchingDeviceId")?.ToString()?.Trim() ?? "";
            if (!string.IsNullOrEmpty(matchingId) && !matchingId.StartsWith("PCI\\", StringComparison.OrdinalIgnoreCase))
                return;

            long vram = ReadVramBytes(adapter);
            bool isDiscrete = IsDiscreteGpu(desc, matchingId);

            string dedupKey = desc;
            var pciMatch = Regex.Match(matchingId, @"VEN_[0-9A-F]{4}&DEV_[0-9A-F]{4}", RegexOptions.IgnoreCase);
            if (pciMatch.Success)
                dedupKey = pciMatch.Value.ToUpperInvariant();

            list.Add((desc, vram, isDiscrete, dedupKey));
        }

        private static bool IsDiscreteGpu(string desc, string matchingId)
        {
            if (matchingId.Contains("VEN_10DE", StringComparison.OrdinalIgnoreCase))
                return true;
            if (desc.Contains("GeForce", StringComparison.OrdinalIgnoreCase) ||
                desc.Contains("RTX", StringComparison.OrdinalIgnoreCase) ||
                desc.Contains("GTX", StringComparison.OrdinalIgnoreCase) ||
                desc.Contains("Quadro", StringComparison.OrdinalIgnoreCase) ||
                desc.Contains("Radeon RX", StringComparison.OrdinalIgnoreCase) ||
                desc.Contains("Radeon PRO", StringComparison.OrdinalIgnoreCase) ||
                desc.Contains("Arc A", StringComparison.OrdinalIgnoreCase) ||
                desc.Contains("Arc B", StringComparison.OrdinalIgnoreCase))
                return true;
            if (desc.Contains("UHD Graphics", StringComparison.OrdinalIgnoreCase) ||
                desc.Contains("Iris", StringComparison.OrdinalIgnoreCase) ||
                desc.Contains("Radeon(TM) Graphics", StringComparison.OrdinalIgnoreCase) ||
                Regex.IsMatch(desc, @"Radeon\s+\d{3}M\b", RegexOptions.IgnoreCase))
                return false;
            return false;
        }

        private static long ReadVramBytes(RegistryKey? adapter)
        {
            if (adapter == null) return 0;
            object? qw = adapter.GetValue("HardwareInformation.qwMemorySize");
            if (qw is long l && l != 0) return l > 0 ? l : unchecked((long)(ulong)l);
            if (qw is int qi && qi != 0) return (long)unchecked((uint)qi);
            if (qw is byte[] bytes)
            {
                if (bytes.Length >= 8) return BitConverter.ToInt64(bytes, 0);
                if (bytes.Length >= 4) return (long)BitConverter.ToUInt32(bytes, 0);
            }

            object? dw = adapter.GetValue("HardwareInformation.MemorySize");
            if (dw is int dwi && dwi != 0) return (long)unchecked((uint)dwi);
            if (dw is byte[] dwBytes && dwBytes.Length >= 4) return (long)BitConverter.ToUInt32(dwBytes, 0);
            return 0;
        }

        private static int GetPhysicalCoreCount()
        {
            uint len = 0;
            GetLogicalProcessorInformation(IntPtr.Zero, ref len);
            if (len == 0) return 0;

            IntPtr ptr = Marshal.AllocHGlobal((int)len);
            try
            {
                if (!GetLogicalProcessorInformation(ptr, ref len)) return 0;
                int structSize = Marshal.SizeOf<SYSTEM_LOGICAL_PROCESSOR_INFORMATION>();
                int count = (int)(len / structSize);
                int cores = 0;
                for (int i = 0; i < count; i++)
                {
                    var info = Marshal.PtrToStructure<SYSTEM_LOGICAL_PROCESSOR_INFORMATION>(ptr + i * structSize);
                    if (info.Relationship == 0) // RelationProcessorCore
                        cores++;
                }
                return cores;
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        private static (long totalPhysicalBytes, string ddrType, int speedMhz) TryGetRamSmbiosInfo()
        {
            long totalPhysicalBytes = 0;
            string bestDdr = "";
            int bestSpeed = 0;

            try
            {
                const uint RSMB = 0x52534D42;
                uint size = GetSystemFirmwareTable(RSMB, 0, IntPtr.Zero, 0);
                if (size < 8) return (0, "", 0);

                IntPtr buffer = Marshal.AllocHGlobal((int)size);
                try
                {
                    if (GetSystemFirmwareTable(RSMB, 0, buffer, size) == 0)
                        return (0, "", 0);

                    byte[] data = new byte[size];
                    Marshal.Copy(buffer, data, 0, (int)size);

                    // RawSMBIOSData header is 8 bytes
                    int idx = 8;
                    while (idx + 4 < data.Length)
                    {
                        byte type = data[idx];
                        byte length = data[idx + 1];
                        if (length < 4 || idx + length > data.Length) break;

                        if (type == 17 && length >= 0x17) // Memory Device
                        {
                            // Size at offset 0x0C (2 bytes): 0 = empty, 0xFFFF = unknown, 0x7FFF = ExtendedSize
                            ushort dimmSize = BitConverter.ToUInt16(data, idx + 0x0C);
                            if (dimmSize > 0 && dimmSize != 0xFFFF)
                            {
                                long moduleBytes = 0;
                                if (dimmSize == 0x7FFF && length >= 0x20)
                                {
                                    uint extMb = BitConverter.ToUInt32(data, idx + 0x1C) & 0x7FFFFFFFU;
                                    moduleBytes = (long)extMb * 1024L * 1024L;
                                }
                                else if ((dimmSize & 0x8000) != 0)
                                {
                                    moduleBytes = (long)(dimmSize & 0x7FFF) * 1024L;
                                }
                                else
                                {
                                    moduleBytes = (long)dimmSize * 1024L * 1024L;
                                }
                                totalPhysicalBytes += moduleBytes;

                                if (string.IsNullOrEmpty(bestDdr) || bestSpeed == 0)
                                {
                                    byte memType = data[idx + 0x12];
                                    ushort speed = BitConverter.ToUInt16(data, idx + 0x15);
                                    if (speed == 0 && length >= 0x56)
                                        speed = BitConverter.ToUInt16(data, idx + 0x54); // Configured Memory Speed

                                    string ddr = memType switch
                                    {
                                        0x18 => "DDR3",
                                        0x1A => "DDR4",
                                        0x1E => "LPDDR4",
                                        0x22 => "DDR5",
                                        0x23 => "LPDDR5",
                                        _ => ""
                                    };
                                    if (!string.IsNullOrEmpty(ddr)) bestDdr = ddr;
                                    if (speed > 0) bestSpeed = speed;
                                }
                            }
                        }

                        // Skip formatted area + double null-terminated strings
                        int next = idx + length;
                        while (next + 1 < data.Length && !(data[next] == 0 && data[next + 1] == 0))
                            next++;
                        idx = next + 2;
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }
            catch { }
            return (totalPhysicalBytes, bestDdr, bestSpeed);
        }

        // ── Live Telemetry (called only every 1.8s when visible) ──

        public static TelemetrySnapshot GetLiveTelemetry()
        {
            var snap = new TelemetrySnapshot();

            // 1. CPU %
            try
            {
                if (GetSystemTimes(out var idleFt, out var kernelFt, out var userFt))
                {
                    ulong idle = idleFt.ToUInt64();
                    ulong kernel = kernelFt.ToUInt64();
                    ulong user = userFt.ToUInt64();

                    if (_hasPrevCpuSample)
                    {
                        ulong idleDelta = idle - _prevIdle;
                        ulong kernelDelta = kernel - _prevKernel;
                        ulong userDelta = user - _prevUser;
                        ulong total = kernelDelta + userDelta;
                        if (total > 0)
                        {
                            double busy = total - idleDelta;
                            snap.CpuPercent = Math.Clamp(busy / total * 100.0, 0, 100);
                        }
                    }

                    _prevIdle = idle;
                    _prevKernel = kernel;
                    _prevUser = user;
                    _hasPrevCpuSample = true;
                }
            }
            catch { }

            // 2. RAM Breakdown (In Use / Standby Cache / Free)
            try
            {
                EnsureProfilePrivilege();
                var memStatus = new MEMORYSTATUSEX();
                GlobalMemoryStatusEx(memStatus);
                long totalBytes = (long)memStatus.ullTotalPhys;
                long availBytes = (long)memStatus.ullAvailPhys;
                snap.TotalRamBytes = totalBytes;

                bool gotDetailed = false;

                // Try NtQuerySystemInformation(80 = SystemMemoryListInformation)
                if (GetPerformanceInfo(out var perf, Marshal.SizeOf<PERFORMANCE_INFORMATION>()))
                {
                    long pageSize = (long)perf.PageSize;
                    int structSize = Marshal.SizeOf<SYSTEM_MEMORY_LIST_INFORMATION>();
                    IntPtr ptr = Marshal.AllocHGlobal(structSize);
                    try
                    {
                        int status = NtQuerySystemInformation(80, ptr, structSize, out _);
                        if (status == 0)
                        {
                            var listInfo = Marshal.PtrToStructure<SYSTEM_MEMORY_LIST_INFORMATION>(ptr);
                            long standbyPages = 0;
                            if (listInfo.PageCountByPriority != null)
                            {
                                for (int i = 0; i < listInfo.PageCountByPriority.Length; i++)
                                    standbyPages += (long)listInfo.PageCountByPriority[i];
                            }
                            long freePages = (long)listInfo.ZeroPageCount + (long)listInfo.FreePageCount;

                            long standbyBytes = standbyPages * pageSize;
                            long freeBytes = freePages * pageSize;
                            long usedBytes = Math.Max(0, totalBytes - standbyBytes - freeBytes);

                            snap.StandbyCacheBytes = standbyBytes;
                            snap.FreeBytes = freeBytes;
                            snap.UsedByAppsBytes = usedBytes;
                            gotDetailed = true;
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(ptr);
                    }

                    if (!gotDetailed)
                    {
                        // Fallback using GetPerformanceInfo
                        long cacheBytes = Math.Min(availBytes, (long)perf.SystemCache * pageSize);
                        long freeFallback = Math.Max(0, availBytes - cacheBytes);
                        snap.StandbyCacheBytes = cacheBytes;
                        snap.FreeBytes = freeFallback;
                        snap.UsedByAppsBytes = Math.Max(0, totalBytes - availBytes);
                        gotDetailed = true;
                    }
                }

                if (!gotDetailed)
                {
                    snap.UsedByAppsBytes = Math.Max(0, totalBytes - availBytes);
                    snap.StandbyCacheBytes = 0;
                    snap.FreeBytes = availBytes;
                }
            }
            catch { }

            return snap;
        }
    }
}
