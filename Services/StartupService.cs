using System;
using System.IO;
using Microsoft.Win32;

namespace WellPaper.Services
{
    public static class StartupService
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "WellPaper";

        public static bool IsEnabled()
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
                object? value = key?.GetValue(ValueName);
                return value is string text && !string.IsNullOrWhiteSpace(text);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsDebugBuildOrPath()
        {
#if DEBUG
            return true;
#else
            string? exePath = Environment.ProcessPath;
            return !string.IsNullOrWhiteSpace(exePath)
                && exePath.Contains(@"\bin\Debug\", StringComparison.OrdinalIgnoreCase);
#endif
        }

        public static bool SetEnabled(bool enabled)
        {
            if (IsDebugBuildOrPath())
            {
                return false;
            }

            try
            {
                using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
                if (!enabled)
                {
                    key.DeleteValue(ValueName, throwOnMissingValue: false);
                    return true;
                }

                string? exePath = Environment.ProcessPath;
                if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
                {
                    return false;
                }

                key.SetValue(ValueName, $"\"{exePath}\" --minimized", RegistryValueKind.String);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
