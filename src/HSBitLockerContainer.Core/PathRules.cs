using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>Eine Meldung der Prüfung: Fehler verhindern den Vorgang, Warnungen nur nach Rückfrage.</summary>
    public sealed class Finding
    {
        public Finding(bool isError, string key, params object[] values) { IsError = isError; Key = key; Values = values; }
        public bool IsError { get; }
        public string Key { get; }
        public object[] Values { get; }
        public string Text => Values.Length == 0 ? Texte.T(Key) : Texte.F(Key, Values);
    }

    /// <summary>Prüfungen rund um Pfade: Containerdatei, Netzlaufwerke, Speicherort der Schlüsseldatei.</summary>
    public static class PathRules
    {
        public const string Extension = ".vhdx";
        public const int MinSizeGb = 1;
        public const int MaxSizeGb = 64 * 1024;   // VHDX: höchstens 64 TB

        /// <summary>Vollständiger Pfad mit Endung .vhdx (wird ergänzt, wenn sie fehlt); null bei ungültiger Eingabe.</summary>
        public static string NormalizeContainerPath(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            string path = input.Trim().Trim('"');
            if (!path.EndsWith(Extension, StringComparison.OrdinalIgnoreCase)) path += Extension;
            try
            {
                if (!Path.IsPathRooted(path)) return null;
                return Path.GetFullPath(path);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                return null;
            }
        }

        /// <summary>UNC-Pfad (\\Server\Freigabe\…) oder verbundenes Netzlaufwerk.</summary>
        public static bool IsNetworkPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) return true;
            if (path.StartsWith(@"\\?\", StringComparison.Ordinal) || path.StartsWith(@"\\.\", StringComparison.Ordinal)) return false;
            if (path.StartsWith(@"\\", StringComparison.Ordinal)) return true;
            try { return new DriveInfo(Path.GetPathRoot(path)).DriveType == DriveType.Network; }
            catch (ArgumentException) { return false; }
        }

        /// <summary>Verbundenes Netzlaufwerk (Buchstabe). Programme mit Adminrechten sehen diese oft nicht.</summary>
        public static bool IsMappedDrive(string path) =>
            !string.IsNullOrEmpty(path) && !path.StartsWith(@"\\", StringComparison.Ordinal) && IsNetworkPath(path);

        /// <summary>Freier Platz im Ordner (auch für UNC-Pfade); null, wenn er nicht ermittelt werden kann.</summary>
        public static long? FreeBytes(string folder)
        {
            if (string.IsNullOrEmpty(folder)) return null;
            if (!folder.EndsWith("\\")) folder += "\\";
            return GetDiskFreeSpaceEx(folder, out ulong free, out _, out _) ? (long)free : (long?)null;
        }

        /// <summary>Dateisystem am Speicherort (z. B. „NTFS“, „FAT32“); null bei Netzpfaden oder unbekannt.</summary>
        public static string FileSystemAt(string folder)
        {
            try
            {
                if (IsNetworkPath(folder)) return null;
                var d = new DriveInfo(Path.GetPathRoot(folder));
                return d.IsReady ? d.DriveFormat : null;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is UnauthorizedAccessException) { return null; }
        }

        /// <summary>Prüft die Angaben für einen neuen Container.</summary>
        public static List<Finding> CheckCreate(ContainerOptions o) => CheckCreate(o, FreeBytes, FileSystemAt);

        internal static List<Finding> CheckCreate(ContainerOptions o, Func<string, long?> freeBytes, Func<string, string> fileSystemAt)
        {
            var list = new List<Finding>();
            string path = NormalizeContainerPath(o.Path);
            if (path == null) { list.Add(new Finding(true, "Pruefung_PfadUngueltig")); return list; }
            string folder = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) { list.Add(new Finding(true, "Pruefung_OrdnerFehlt", folder)); return list; }
            if (File.Exists(path)) list.Add(new Finding(true, "Pruefung_DateiVorhanden", Path.GetFileName(path)));
            if (o.SizeGb < MinSizeGb || o.SizeGb > MaxSizeGb) list.Add(new Finding(true, "Pruefung_Groesse", MinSizeGb, Format.N(MaxSizeGb)));

            long? free = freeBytes(folder);
            if (free.HasValue && (ulong)free.Value < o.SizeBytes)
                list.Add(o.FixedSize
                    ? new Finding(true, "Pruefung_PlatzFest", Format.Bytes(free.Value))
                    : new Finding(false, "Pruefung_PlatzDynamisch", Format.Bytes(free.Value)));

            string fs = fileSystemAt(folder);
            if (fs != null && fs.StartsWith("FAT", StringComparison.OrdinalIgnoreCase) && !fs.Equals("exFAT", StringComparison.OrdinalIgnoreCase)
                && o.SizeGb >= 4)
                list.Add(new Finding(true, "Pruefung_Fat32"));

            if (IsMappedDrive(path)) list.Add(new Finding(false, "Pruefung_Laufwerksbuchstabe"));
            if (IsNetworkPath(path)) list.Add(new Finding(false, "Pruefung_Netzwerk"));

            // bei „nur Smartcard“ gibt es keinen Zugangscode
            if (o.UsesCode && !o.PassphraseGenerated)
            {
                string pw = Passwords.Validate(o.Passphrase, o.Passphrase);
                if (pw != null) list.Add(new Finding(true, pw, Passwords.MinLength, Passwords.MaxLength));
            }
            return list;
        }

        /// <summary>
        /// Volumebezeichnung aus dem Dateinamen: ohne unzulässige Zeichen, höchstens 32 Zeichen (NTFS)
        /// bzw. 11 Zeichen (exFAT).
        /// </summary>
        public static string VolumeLabel(string containerPath, ContainerFileSystem fs)
        {
            string name = Path.GetFileNameWithoutExtension(containerPath ?? "") ?? "";
            var sb = new StringBuilder();
            foreach (char c in name)
                if (!"*?/\\|.,;:+=[]<>\"".Contains(c) && !char.IsControl(c)) sb.Append(c);
            string label = sb.ToString().Trim();
            if (label.Length == 0) label = "Container";
            int max = fs == ContainerFileSystem.ExFat ? 11 : 32;
            return label.Length > max ? label.Substring(0, max).Trim() : label;
        }

        /// <summary>
        /// Prüft den Speicherort der Schlüsseldatei: im geöffneten Container ist er sinnlos (Fehler), auf dem
        /// Laufwerk der Containerdatei unsicher (Warnung) – wer das Laufwerk hat, hätte dann beides.
        /// </summary>
        public static Finding CheckKeyFile(string keyPath, string containerPath, string containerDrive) =>
            CheckKeyFile(keyPath, containerPath, containerDrive, VolumeRoot);

        internal static Finding CheckKeyFile(string keyPath, string containerPath, string containerDrive, Func<string, string> volumeRoot)
        {
            if (string.IsNullOrEmpty(keyPath)) return null;
            if (!string.IsNullOrEmpty(containerDrive) &&
                keyPath.StartsWith(containerDrive.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
                return new Finding(true, "Pruefung_SchluesselImContainer");
            string a = volumeRoot(keyPath), b = volumeRoot(containerPath);
            if (a != null && b != null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
                return new Finding(false, "Pruefung_SchluesselGleichesLaufwerk");
            return null;
        }

        /// <summary>Wurzel des Volumes (z. B. „D:\“, „C:\Mount\USB\“ oder „\\server\freigabe\“).</summary>
        internal static string VolumeRoot(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (path.StartsWith(@"\\", StringComparison.Ordinal))
            {
                string[] parts = path.Substring(2).Split('\\');
                return parts.Length >= 2 ? @"\\" + parts[0] + "\\" + parts[1] + "\\" : null;
            }
            var sb = new StringBuilder(300);
            string probe = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
            while (!string.IsNullOrEmpty(probe) && !Directory.Exists(probe)) probe = Path.GetDirectoryName(probe);
            if (string.IsNullOrEmpty(probe)) return Path.GetPathRoot(path);
            return GetVolumePathName(probe, sb, sb.Capacity) ? sb.ToString() : Path.GetPathRoot(path);
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool GetDiskFreeSpaceEx(string folder, out ulong freeForCaller, out ulong total, out ulong totalFree);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool GetVolumePathName(string fileName, StringBuilder volumePath, int length);
    }
}
