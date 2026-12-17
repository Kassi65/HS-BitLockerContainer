using System;
using System.Text;
using HubeSoft.Design;
using static HubeSoft.BitLockerContainer.Texte;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>Text für Schlüsseldatei, Ausdruck und Zwischenablage – in der aktiven Sprache.</summary>
    public static class KeyDocument
    {
        /// <param name="includePassphrase">Zugangscode mit aufnehmen (Standard: nein – getrennt aufbewahren ist sicherer).</param>
        public static string Text(CreateResult r, bool includePassphrase)
        {
            var sb = new StringBuilder();
            string title = T("Schluessel_Titel");
            sb.Append(title).Append("\r\n").Append(new string('=', title.Length)).Append("\r\n\r\n");
            Line(sb, T("Schluessel_Container"), r.Path);
            Line(sb, T("Schluessel_Erstellt"), r.Created.ToString("G", Sprache.Kultur));
            Line(sb, T("Schluessel_Kennung"), r.RecoveryKeyId ?? "–");
            if (r.Protection != ProtectionMode.Code) Line(sb, T("Log_Schutz"), T(ContainerOptions.ProtectionKey(r.Protection)));
            if (!string.IsNullOrEmpty(r.CertificateThumbprint)) Line(sb, T("Log_Zertifikat"), r.CertificateThumbprint);
            sb.Append("\r\n").Append(T("Schluessel_Schluessel")).Append(":\r\n    ").Append(r.RecoveryKey ?? "–").Append("\r\n");
            if (includePassphrase && !string.IsNullOrEmpty(r.Passphrase))
                sb.Append("\r\n").Append(T("Schluessel_Code")).Append(":\r\n    ").Append(r.Passphrase).Append("\r\n");
            sb.Append("\r\n").Append(T("Schluessel_Hinweis").Replace("\n", "\r\n").Replace("\r\r", "\r")).Append("\r\n");
            sb.Append("\r\n").Append(F("Schluessel_Fuss", AppInfo.Name, AppInfo.Version, AppInfo.Website)).Append("\r\n");
            return sb.ToString();
        }

        /// <summary>Vorschlag für den Dateinamen, z. B. „Tresor – Wiederherstellungsschlüssel.txt“.</summary>
        public static string SuggestedFileName(string containerPath) =>
            F("Schluessel_Dateiname", System.IO.Path.GetFileNameWithoutExtension(containerPath ?? "Container"));

        private static void Line(StringBuilder sb, string label, string value) =>
            sb.Append((label + ":").PadRight(30)).Append(value).Append("\r\n");
    }
}
