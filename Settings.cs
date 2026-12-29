using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace MultiSteam
{
    public class Settings
    {
        public string SteamExe { get; set; } = DetectInstalledSteamExe();
        public string AppId { get; set; } = "*";
        public string User2 { get; set; } = "";               // second Windows user
        public string Pass2Protected { get; set; } = "";      // DPAPI, this Windows user only
        public int DelaySeconds { get; set; } = 25;
        public bool UseVpnForSteamB { get; set; } = false;
        public string VpnAdapterName { get; set; } = "ProtonVPN";
        public string SteamBDir { get; set; } = "";

        private static string PathFile =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MultiSteam", "settings.json");

        public static Settings Load()
        {
            Settings loaded = null;
            try
            {
                if (File.Exists(PathFile))
                {
                    loaded = JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathFile));
                }
            }
            catch { }

            Settings result = loaded ?? new Settings();
            if (string.IsNullOrWhiteSpace(result.SteamExe) || !File.Exists(result.SteamExe))
            {
                string detected = DetectInstalledSteamExe();
                if (File.Exists(detected))
                {
                    result.SteamExe = detected;
                }
            }
            return result;
        }

        public static string DetectInstalledSteamExe()
        {
            try
            {
                using (RegistryKey hkcu = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (hkcu != null)
                    {
                        string regExe = (hkcu.GetValue("SteamExe") as string ?? "").Trim();
                        if (regExe.Length > 0)
                        {
                            string normalized = Path.GetFullPath(regExe.Replace('/', '\\'));
                            if (File.Exists(normalized)) return normalized;
                        }

                        string regDir = (hkcu.GetValue("SteamPath") as string ?? "").Trim();
                        if (regDir.Length > 0)
                        {
                            string candidate = Path.Combine(Path.GetFullPath(regDir.Replace('/', '\\')), "steam.exe");
                            if (File.Exists(candidate)) return candidate;
                        }
                    }
                }
            }
            catch { }

            string[] hklmKeys = new[]
            {
                @"SOFTWARE\WOW6432Node\Valve\Steam",
                @"SOFTWARE\Valve\Steam"
            };
            foreach (string keyPath in hklmKeys)
            {
                try
                {
                    using (RegistryKey hklm = Registry.LocalMachine.OpenSubKey(keyPath))
                    {
                        string installDir = (hklm?.GetValue("InstallPath") as string ?? "").Trim();
                        if (installDir.Length > 0)
                        {
                            string candidate = Path.Combine(Path.GetFullPath(installDir.Replace('/', '\\')), "steam.exe");
                            if (File.Exists(candidate)) return candidate;
                        }
                    }
                }
                catch { }
            }

            string[] fallbacks = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steam.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam", "steam.exe")
            };
            foreach (string path in fallbacks)
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    return path;
                }
            }

            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steam.exe");
        }

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathFile));
            File.WriteAllText(PathFile, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }

        public static string Protect(string plain)
        {
            byte[] b = ProtectedData.Protect(Encoding.UTF8.GetBytes(plain), null, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(b);
        }

        public static string Unprotect(string protectedText)
        {
            byte[] b = ProtectedData.Unprotect(Convert.FromBase64String(protectedText), null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(b);
        }
    }
}
