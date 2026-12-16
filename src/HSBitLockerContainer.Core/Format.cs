using System;
using HubeSoft.Design;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>Zahlen, Größen und Dauer im Format der aktiven Sprache.</summary>
    public static class Format
    {
        public static string N(long value) => value.ToString("N0", Sprache.Kultur);

        /// <summary>z. B. „46,9 KB“, „20,0 GB“ (Basis 1024, wie im Explorer).</summary>
        public static string Bytes(long bytes)
        {
            string[] units = { "Bytes", "KB", "MB", "GB", "TB" };
            double v = bytes;
            int u = 0;
            while (v >= 1024 && u < units.Length - 1) { v /= 1024; u++; }
            return u == 0 ? string.Format(Sprache.Kultur, "{0:N0} Bytes", bytes)
                          : string.Format(Sprache.Kultur, "{0:N1} {1}", v, units[u]);
        }

        /// <summary>Dauer als „m:ss“ bzw. „h:mm:ss“.</summary>
        public static string Duration(TimeSpan t) =>
            t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";
    }
}
