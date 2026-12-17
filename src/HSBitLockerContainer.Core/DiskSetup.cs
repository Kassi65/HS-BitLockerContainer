using System;
using System.Linq;
using System.Management;
using System.Threading;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>Datenpartition eines angehängten Containers.</summary>
    public sealed class DataVolume
    {
        public int DiskNumber { get; set; }
        public int PartitionNumber { get; set; }

        /// <summary>Volume-Pfad „\\?\Volume{GUID}\“ – bleibt gleich, auch ohne Laufwerksbuchstaben.</summary>
        public string VolumePath { get; set; }

        /// <summary>Laufwerksbuchstabe ohne Doppelpunkt, '\0' = keiner.</summary>
        public char DriveLetter { get; set; }

        public string Drive => DriveLetter == '\0' ? null : DriveLetter + ":";

    }

    /// <summary>
    /// Initialisieren, Partitionieren und Formatieren über die Windows-Speicherverwaltung
    /// (WMI-Namensraum root\Microsoft\Windows\Storage, Klassen MSFT_Disk, MSFT_Partition, MSFT_Volume).
    /// </summary>
    public static class DiskSetup
    {
        private const string Namespace = @"\\.\root\Microsoft\Windows\Storage";
        private const ushort PartitionStyleGpt = 2;
        private const string GptBasicData = "{ebd0a0a2-b9e5-4433-87c0-68b6b72699c7}";

        /// <summary>
        /// Richtet den frisch angehängten, leeren Datenträger ein: GPT, eine Partition über den ganzen Platz,
        /// formatiert mit <paramref name="fileSystem"/> („NTFS“ oder „exFAT“) und erst danach mit
        /// Laufwerksbuchstaben (sonst bietet der Explorer an, das noch rohe Laufwerk zu formatieren).
        /// </summary>
        public static DataVolume PrepareNewDisk(int diskNumber, string fileSystem, string label, CancellationToken token, char? driveLetter = null)
        {
            using (ManagementObject disk = WaitForDisk(diskNumber))
            {
                if (Convert.ToBoolean(disk["IsOffline"])) Check(disk.InvokeMethod("Online", null, null), "Fehler_Online");
                if (Convert.ToBoolean(disk["IsReadOnly"]))
                {
                    ManagementBaseObject attr = disk.GetMethodParameters("SetAttributes");
                    attr["IsReadOnly"] = false;
                    Check(disk.InvokeMethod("SetAttributes", attr, null), "Fehler_Online");
                }
                // Hinweis: Dynamische VHDX auf manchen NAS (FRITZ!Box/Samba) scheitern hier bzw. beim Formatieren
                // mit Code 40004 – auch mit MBR. Feste Größe funktioniert dort (ContainerService meldet das).
                if (Convert.ToUInt16(disk["PartitionStyle"]) == 0)   // RAW = noch nicht initialisiert
                {
                    ManagementBaseObject init = disk.GetMethodParameters("Initialize");
                    init["PartitionStyle"] = PartitionStyleGpt;
                    Check(disk.InvokeMethod("Initialize", init, null), "Fehler_Initialisieren");
                }
                token.ThrowIfCancellationRequested();

                ManagementBaseObject create = disk.GetMethodParameters("CreatePartition");
                create["UseMaximumSize"] = true;
                create["AssignDriveLetter"] = false;
                create["GptType"] = GptBasicData;
                ManagementBaseObject result = Check(disk.InvokeMethod("CreatePartition", create, null), "Fehler_Partition");
                var created = (ManagementBaseObject)result["CreatedPartition"];
                int partitionNumber = Convert.ToInt32(created["PartitionNumber"]);
                token.ThrowIfCancellationRequested();

                DataVolume volume = WaitForVolume(diskNumber, partitionNumber);
                using (ManagementObject v = FindVolume(volume.VolumePath))
                {
                    ManagementBaseObject format = v.GetMethodParameters("Format");
                    format["FileSystem"] = fileSystem;
                    format["FileSystemLabel"] = label;
                    format["Full"] = false;
                    format["Force"] = true;
                    Check(v.InvokeMethod("Format", format, null), "Fehler_Formatieren");
                }
                volume.DriveLetter = AssignDriveLetter(diskNumber, partitionNumber, driveLetter);
                return volume;
            }
        }

        /// <summary>Datenpartition (die größte mit Volume) eines angehängten Containers; null, wenn keine gefunden wird.</summary>
        public static DataVolume FindDataVolume(int diskNumber, int waitSeconds = 10)
        {
            DateTime end = DateTime.UtcNow.AddSeconds(waitSeconds);
            while (true)
            {
                using (var search = new ManagementObjectSearcher(new ManagementScope(Namespace),
                    new ObjectQuery($"SELECT * FROM MSFT_Partition WHERE DiskNumber = {diskNumber}")))
                {
                    var best = search.Get().Cast<ManagementObject>()
                        .Where(p => ((string[])p["AccessPaths"] ?? new string[0]).Any(a => a.StartsWith(@"\\?\Volume", StringComparison.OrdinalIgnoreCase)))
                        .OrderByDescending(p => Convert.ToUInt64(p["Size"]))
                        .FirstOrDefault();
                    if (best != null) return ToVolume(best);
                }
                if (DateTime.UtcNow > end) return null;
                Thread.Sleep(500);
            }
        }

        /// <summary>
        /// Vergibt einen Laufwerksbuchstaben, falls die Partition noch keinen hat: <paramref name="wanted"/>, wenn
        /// angegeben und möglich, sonst den nächsten freien (Windows wählt). Liefert den tatsächlichen Buchstaben –
        /// weicht er von <paramref name="wanted"/> ab, war der Wunschbuchstabe nicht zu vergeben.
        /// </summary>
        public static char AssignDriveLetter(int diskNumber, int partitionNumber, char? wanted = null)
        {
            using (ManagementObject partition = FindPartition(diskNumber, partitionNumber))
            {
                char letter = Letter(partition["DriveLetter"]);
                if (letter != '\0') return letter;
                bool done = false;
                if (wanted.HasValue)
                {
                    try
                    {
                        ManagementBaseObject path = partition.GetMethodParameters("AddAccessPath");
                        path["AccessPath"] = char.ToUpperInvariant(wanted.Value) + ":\\";
                        Check(partition.InvokeMethod("AddAccessPath", path, null), "Fehler_Laufwerksbuchstabe");
                        done = true;
                    }
                    catch (Exception ex) when (ex is ContainerException || ex is ManagementException)
                    { /* belegt oder reserviert → automatisch */ }
                }
                if (!done)
                {
                    ManagementBaseObject add = partition.GetMethodParameters("AddAccessPath");
                    add["AssignDriveLetter"] = true;
                    Check(partition.InvokeMethod("AddAccessPath", add, null), "Fehler_Laufwerksbuchstabe");
                }
            }
            for (int i = 0; i < 20; i++)
            {
                using (ManagementObject partition = FindPartition(diskNumber, partitionNumber))
                {
                    char letter = Letter(partition["DriveLetter"]);
                    if (letter != '\0') return letter;
                }
                Thread.Sleep(250);
            }
            throw new ContainerException("Fehler_Laufwerksbuchstabe", "", "");
        }

        // ------------------------------------------------------------------ Hilfen

        private static ManagementObject WaitForDisk(int number)
        {
            for (int i = 0; i < 40; i++)
            {
                using (var search = new ManagementObjectSearcher(new ManagementScope(Namespace),
                    new ObjectQuery($"SELECT * FROM MSFT_Disk WHERE Number = {number}")))
                {
                    ManagementObject disk = search.Get().Cast<ManagementObject>().FirstOrDefault();
                    if (disk != null) return disk;
                }
                Thread.Sleep(250);
            }
            throw new ContainerException("Fehler_KeineDatentraegernummer");
        }

        private static DataVolume WaitForVolume(int diskNumber, int partitionNumber)
        {
            for (int i = 0; i < 40; i++)
            {
                using (ManagementObject partition = FindPartition(diskNumber, partitionNumber))
                {
                    DataVolume v = ToVolume(partition);
                    if (v.VolumePath != null) return v;
                }
                Thread.Sleep(250);
            }
            throw new ContainerException("Fehler_KeinVolume");
        }

        private static ManagementObject FindPartition(int diskNumber, int partitionNumber)
        {
            using (var search = new ManagementObjectSearcher(new ManagementScope(Namespace),
                new ObjectQuery($"SELECT * FROM MSFT_Partition WHERE DiskNumber = {diskNumber} AND PartitionNumber = {partitionNumber}")))
                return search.Get().Cast<ManagementObject>().FirstOrDefault() ?? throw new ContainerException("Fehler_KeinVolume");
        }

        private static ManagementObject FindVolume(string volumePath)
        {
            using (var search = new ManagementObjectSearcher(new ManagementScope(Namespace), new ObjectQuery("SELECT * FROM MSFT_Volume")))
                return search.Get().Cast<ManagementObject>()
                    .FirstOrDefault(v => string.Equals((string)v["Path"], volumePath, StringComparison.OrdinalIgnoreCase))
                    ?? throw new ContainerException("Fehler_KeinVolume");
        }

        private static DataVolume ToVolume(ManagementBaseObject partition) => new DataVolume
        {
            DiskNumber = Convert.ToInt32(partition["DiskNumber"]),
            PartitionNumber = Convert.ToInt32(partition["PartitionNumber"]),
            VolumePath = ((string[])partition["AccessPaths"] ?? new string[0])
                .FirstOrDefault(a => a.StartsWith(@"\\?\Volume", StringComparison.OrdinalIgnoreCase)),
            DriveLetter = Letter(partition["DriveLetter"]),
        };

        private static char Letter(object value)
        {
            if (value == null) return '\0';
            char c = value is char ch ? ch : (char)Convert.ToUInt16(value);
            return char.IsLetter(c) ? char.ToUpperInvariant(c) : '\0';
        }

        /// <summary>Prüft den Rückgabewert einer Speicherverwaltungs-Methode (0 = erfolgreich).</summary>
        private static ManagementBaseObject Check(ManagementBaseObject result, string key)
        {
            uint rc = Convert.ToUInt32(result["ReturnValue"]);
            if (rc == 0) return result;
            string detail = "";
            try
            {
                if (result.Properties.Cast<PropertyData>().Any(p => p.Name == "ExtendedStatus"))
                {
                    object ext = result["ExtendedStatus"];
                    if (ext is ManagementBaseObject o) detail = Convert.ToString(o["Message"]);
                    else if (ext is string s)   // eingebettete Instanz als MOF-Text: … Message = "…"; …
                    {
                        var m = System.Text.RegularExpressions.Regex.Match(s, "Message\\s*=\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                        if (m.Success) detail = m.Groups[1].Value.Replace("\\\"", "\"");
                    }
                }
            }
            catch (ManagementException) { }
            throw new ContainerException(key, string.IsNullOrEmpty(detail) ? "–" : detail, rc.ToString());
        }
    }
}
