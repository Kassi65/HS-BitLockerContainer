using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>Zugangscodes erzeugen und prüfen, Wiederherstellungsschlüssel prüfen.</summary>
    public static class Passwords
    {
        /// <summary>BitLocker verlangt für Kennwörter 8 bis 256 Zeichen.</summary>
        public const int MinLength = 8;
        public const int MaxLength = 256;

        /// <summary>
        /// Zeichenvorrat für erzeugte Codes: ohne leicht verwechselbare Zeichen (0/O, 1/l/I) und ohne Y/Z,
        /// die auf deutscher und englischer Tastatur vertauscht liegen. 54 Zeichen ≈ 5,75 Bit je Zeichen.
        /// </summary>
        internal const string Alphabet = "abcdefghijkmnopqrstuvwxABCDEFGHJKLMNPQRSTUVWX23456789";

        /// <summary>
        /// Erzeugt einen zufälligen Zugangscode aus 4 Gruppen zu 5 Zeichen, z. B. „h7Kqa-3mRtw-…“
        /// (20 Zufallszeichen ≈ 115 Bit). Die Bindestriche gehören zum Code.
        /// </summary>
        public static string Generate(int groups = 4, int groupLength = 5)
        {
            var sb = new StringBuilder();
            using (var rng = RandomNumberGenerator.Create())
            {
                var buffer = new byte[4];
                for (int g = 0; g < groups; g++)
                {
                    if (g > 0) sb.Append('-');
                    for (int i = 0; i < groupLength; i++) sb.Append(Alphabet[Uniform(rng, buffer, Alphabet.Length)]);
                }
            }
            return sb.ToString();
        }

        /// <summary>Gleichverteilte Zufallszahl in [0, max) ohne Modulo-Verzerrung.</summary>
        private static int Uniform(RandomNumberGenerator rng, byte[] buffer, int max)
        {
            uint limit = uint.MaxValue - uint.MaxValue % (uint)max;
            uint value;
            do
            {
                rng.GetBytes(buffer);
                value = BitConverter.ToUInt32(buffer, 0);
            } while (value >= limit);
            return (int)(value % (uint)max);
        }

        /// <summary>Prüft einen selbst gewählten Zugangscode; liefert null oder den Textschlüssel des Fehlers.</summary>
        public static string Validate(string code, string confirmation)
        {
            if (string.IsNullOrEmpty(code)) return "Pruefung_CodeLeer";
            if (code.Length < MinLength) return "Pruefung_CodeKurz";
            if (code.Length > MaxLength) return "Pruefung_CodeLang";
            if (code.Any(char.IsControl)) return "Pruefung_CodeZeichen";
            if (code != confirmation) return "Pruefung_CodeUngleich";
            return null;
        }

        /// <summary>
        /// Bringt eine Eingabe des Wiederherstellungsschlüssels in die Form „111111-222222-…“ (8 Gruppen zu
        /// 6 Ziffern). Leerzeichen, Bindestriche und andere Trennzeichen sind erlaubt. Liefert null, wenn
        /// die Eingabe kein gültiger Schlüssel ist: Jede Gruppe muss durch 11 teilbar und kleiner als
        /// 720 896 (= 65 536 × 11) sein.
        /// </summary>
        public static string NormalizeRecoveryKey(string input)
        {
            if (input == null) return null;
            string digits = new string(input.Where(c => c >= '0' && c <= '9').ToArray());
            if (digits.Length != 48 || input.Any(char.IsLetter)) return null;
            var groups = Enumerable.Range(0, 8).Select(i => digits.Substring(i * 6, 6)).ToArray();
            foreach (string g in groups)
            {
                int n = int.Parse(g);
                if (n % 11 != 0 || n >= 720896) return null;
            }
            return string.Join("-", groups);
        }
    }
}
