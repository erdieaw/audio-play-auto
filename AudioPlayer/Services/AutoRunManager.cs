using System;
using Microsoft.Win32;

namespace AudioPlayer.Services
{
    public class AutoRunManager : IAutoRunManager
    {
        private const string RunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "AudioAutoPlayer";

        public bool IsAutoRunEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
                var value = key?.GetValue(AppName);
                return value != null;
            }
            catch
            {
                return false;
            }
        }

        public void EnableAutoRun()
        {
            try
            {
                var exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
                if (!string.IsNullOrEmpty(exePath))
                {
                    using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
                    key?.SetValue(AppName, exePath);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to enable auto-run: {ex.Message}");
            }
        }

        public void DisableAutoRun()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
                key?.DeleteValue(AppName, false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to disable auto-run: {ex.Message}");
            }
        }
    }
}