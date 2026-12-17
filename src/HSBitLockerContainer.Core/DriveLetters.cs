using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>
    /// Laufwerksbuchstaben für Container: belegte und freie Buchstaben, nächster freier Buchstabe,
    /// Speicherform „Pfad*E“ in der Containerliste der Einstellungen.
    /// Container bekommen nur D: bis Z: (A:, B: und C: sind Windows vorbehalten).
    /// </summary>
    public static class DriveLetters
    {
        public const char First = 'D', Last = 'Z';

        /// <summary>Alle Buchstaben, die Container bekommen können.</summary>
        public static IEnumerable<char> All => Enumerable.Range(First, Last - First + 1).Select(i => (char)i);

        /// <summary>
        /// Belegte Buchstaben: vorhandene Laufwerke und die dauerhaft verbundenen Netzlaufwerke des Benutzers.
        /// Letztere sieht ein Programm mit Administratorrechten nicht als Laufwerk (eigene Anmeldesitzung) –
        /// ein Container mit demselben Buchstaben wäre im Explorer aber verdeckt. Daher zusätzlich HKCU\Network.
        /// </summary>
        public static HashSet<char> Used()
        {
            var used = new HashSet<char>();
            foreach (string d in Environment.GetLogicalDrives())
                if (d.Length > 0) used.Add(char.ToUpperInvariant(d[0]));
            try
            {
                using (RegistryKey network = Registry.CurrentUser.OpenSubKey("Network"))
                    if (network != null)
                        foreach (string name in network.GetSubKeyNames())
                            if (name.Length == 1) used.Add(char.ToUpperInvariant(name[0]));
            }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException) { }
            return used;
        }

        /// <summary>Freie Buchstaben D: bis Z:.</summary>
        public static List<char> Free(ISet<char> used) => All.Where(c => !used.Contains(c)).ToList();

        /// <summary>
        /// Nächster freier Buchstabe nach <paramref name="wanted"/> (aufwärts bis Z:, danach ab D:);
        /// null, wenn alle belegt sind.
        /// </summary>
        public static char? NextFree(char wanted, ISet<char> used)
        {
            wanted = char.ToUpperInvariant(wanted);
            if (wanted < First || wanted > Last) wanted = First;
            int count = Last - First + 1;
            for (int i = 1; i <= count; i++)
            {
                char c = (char)(First + (wanted - First + i) % count);
                if (!used.Contains(c)) return c;
            }
            return null;
        }

        /// <summary>„E“, „e:“ oder „E:\“ → 'E'; sonst null (auch für A:–C:).</summary>
        public static char? Parse(string text)
        {
            text = (text ?? "").Trim().TrimEnd('\\').TrimEnd(':');
            if (text.Length != 1) return null;
            char c = char.ToUpperInvariant(text[0]);
            return c >= First && c <= Last ? c : (char?)null;
        }

        /// <summary>'E' → „E:“.</summary>
        public static string Display(char letter) => char.ToUpperInvariant(letter) + ":";

        // Containerliste: Pfad, optional „*“ und Buchstabe („*“ kommt in Windows-Pfaden nicht vor)
        private const char Separator = '*';

        /// <summary>„D:\Tresor.vhdx*E“ → Pfad und gewünschter Buchstabe (null = automatisch).</summary>
        public static (string Path, char? Letter) ParseEntry(string entry)
        {
            entry = (entry ?? "").Trim();
            int star = entry.LastIndexOf(Separator);
            if (star < 0) return (entry, null);
            return (entry.Substring(0, star).Trim(), Parse(entry.Substring(star + 1)));
        }

        public static string FormatEntry(string path, char? letter) =>
            letter.HasValue ? path + Separator + char.ToUpperInvariant(letter.Value) : path;
    }
}
