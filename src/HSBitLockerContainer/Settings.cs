using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HubeSoft.Design;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>
    /// Benutzereinstellungen in %APPDATA%\HubeSoft\&lt;Name&gt;\einstellungen.ini
    /// (nicht neben der exe, da dort evtl. keine Schreibrechte bestehen). Je Zeile „Schlüssel=Wert“.
    /// Hier stehen nie Zugangscodes oder Schlüssel – nur Darstellung, Sprache und die Pfade der Container.
    /// </summary>
    internal static class Settings
    {
        private static readonly string FilePath = Path.Combine(AppInfo.DataFolder, "einstellungen.ini");

        private const string ThemeKey = "Darstellung";

        public static ThemeMode LoadTheme() =>
            Enum.TryParse(Get(ThemeKey), true, out ThemeMode mode) ? mode : ThemeMode.System;

        public static void SaveTheme(ThemeMode mode) => Set(ThemeKey, mode.ToString());

        private const string LanguageKey = "Sprache";

        /// <summary>„system“, „de“, „en“, „es“ oder „fr“.</summary>
        public static string LoadLanguage() => Get(LanguageKey) ?? Sprache.System;

        public static void SaveLanguage(string wahl) => Set(LanguageKey, wahl);

        private const string ContainersKey = "Container";

        /// <summary>Bekannte Container (Pfade, durch „|“ getrennt – das Zeichen ist in Pfaden nicht erlaubt).</summary>
        public static List<string> LoadContainers() =>
            (Get(ContainersKey) ?? "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim()).Where(p => p.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        public static void SaveContainers(IEnumerable<string> paths) => Set(ContainersKey, string.Join("|", paths));

        private const string FolderKey = "LetzterOrdner";

        public static string LoadLastFolder() => Get(FolderKey);

        public static void SaveLastFolder(string folder) => Set(FolderKey, folder ?? "");

        // ------------------------------------------------------------------ ini lesen/schreiben

        private static List<KeyValuePair<string, string>> ReadAll()
        {
            var list = new List<KeyValuePair<string, string>>();
            try
            {
                if (!File.Exists(FilePath)) return list;
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0) list.Add(new KeyValuePair<string, string>(line.Substring(0, eq).Trim(), line.Substring(eq + 1).Trim()));
                }
            }
            catch { /* unlesbar → Standardwerte */ }
            return list;
        }

        public static string Get(string key) =>
            ReadAll().FirstOrDefault(kv => string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)).Value;

        public static void Set(string key, string value)
        {
            try
            {
                var list = ReadAll().Where(kv => !string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)).ToList();
                list.Add(new KeyValuePair<string, string>(key, value));
                Directory.CreateDirectory(AppInfo.DataFolder);
                File.WriteAllLines(FilePath, list.Select(kv => kv.Key + "=" + kv.Value));
            }
            catch { /* Einstellungen sind nicht kritisch */ }
        }
    }
}
