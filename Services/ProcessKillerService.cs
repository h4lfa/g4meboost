using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

namespace G4meBoost.Services
{
    public static class ProcessKillerService
    {
        // Critical Windows, security, and anti-cheat processes that can NEVER be killed
        private static readonly HashSet<string> ProtectedProcesses = new(StringComparer.OrdinalIgnoreCase)
        {
            "system", "idle", "registry", "memory compression",
            "smss", "csrss", "wininit", "services", "lsass", "lsaiso", "svchost",
            "winlogon", "dwm", "explorer", "fontdrvhost", "sihost", "ctfmon",
            "taskhostw", "runtimebroker", "dashost", "dllhost", "conhost", "wmiprvse",
            "spoolsv", "audiodg", "searchhost", "searchindexer",
            "startmenuexperiencehost", "shellexperiencehost", "textinputhost", "lockapp",
            "securityhealthservice", "securityhealthsystray", "msmpeng", "nissrv", "smartscreen",
            "vgc", "vgtray", "easyanticheat", "easyanticheat_eos", "beservice", "bedaisy",
            "faceit", "faceitclient", "g4meboost", "devenv", "applicationframehost", "systemsettings"
        };

        public static bool IsProtected(string processName)
        {
            if (string.IsNullOrWhiteSpace(processName)) return true;
            string clean = NormalizeName(processName);
            return ProtectedProcesses.Contains(clean);
        }

        public static string NormalizeName(string name)
        {
            string s = name.Trim();
            if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                s = s[..^4];
            return s;
        }

        // ── Lightweight Win32 Toolhelp32 Snapshot for fast zero-bloat process scanning ──
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PROCESSENTRY32W
        {
            public uint dwSize;
            public uint cntUsage;
            public uint th32ProcessID;
            public IntPtr th32DefaultHeapID;
            public uint th32ModuleID;
            public uint cntThreads;
            public uint th32ParentProcessID;
            public int pcPriClassBase;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szExeFile;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool Process32FirstW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool Process32NextW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private const uint TH32CS_SNAPPROCESS = 0x00000002;

        public static HashSet<string> GetRunningProcessNames()
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            IntPtr snap = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
            if (snap == IntPtr.Zero || snap == new IntPtr(-1))
                return names;

            try
            {
                var entry = new PROCESSENTRY32W { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32W>() };
                if (Process32FirstW(snap, ref entry))
                {
                    do
                    {
                        if (!string.IsNullOrEmpty(entry.szExeFile))
                            names.Add(NormalizeName(entry.szExeFile));
                    }
                    while (Process32NextW(snap, ref entry));
                }
            }
            finally
            {
                CloseHandle(snap);
            }

            return names;
        }

        public static int KillProcesses(IEnumerable<string> targetNames)
        {
            var targets = new HashSet<string>(
                targetNames.Select(NormalizeName).Where(n => !IsProtected(n)),
                StringComparer.OrdinalIgnoreCase);

            if (targets.Count == 0) return 0;

            int killed = 0;
            foreach (var proc in Process.GetProcesses())
            {
                try
                {
                    string name = NormalizeName(proc.ProcessName);
                    if (targets.Contains(name) && !IsProtected(name))
                    {
                        proc.Kill(entireProcessTree: true);
                        killed++;
                    }
                }
                catch { }
                finally
                {
                    proc.Dispose();
                }
            }

            return killed;
        }
    }
}
