using System;
using System.IO;
using System.Reflection;
using System.Security.Principal;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>Programmangaben aus den Assembly-Attributen (gepflegt in src\Directory.Build.props) und Datenordner.</summary>
    public static class AppInfo
    {
        /// <summary>Muss zu &lt;AssemblyName&gt; der Oberfläche passen.</summary>
        public const string Name = "HS-BitLockerContainer";

        /// <summary>Kurzbeschreibung für Kopfbereich und Über-Dialog.</summary>
        public static string Description => Texte.T("App_Beschreibung");

        /// <summary>Webseite des Herstellers (auch im Installer als AppPublisherURL eingetragen).</summary>
        public const string Website = "https://hubesoft.de";

        /// <summary>Programmbeschreibung (README) im öffentlichen GitHub-Repository, in der aktiven Sprache.</summary>
        public static string ReadmeUrl
        {
            get
            {
                const string repo = "https://github.com/Kassi65/HS-BitLockerContainer";
                string code = HubeSoft.Design.Sprache.Aktiv;
                return code == "en" ? repo + "#readme" : repo + "/blob/main/README." + code + ".md";
            }
        }

        private static readonly Assembly Self = typeof(AppInfo).Assembly;

        public static string Version =>
            Self.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? Self.GetName().Version.ToString(3);

        public static string Copyright =>
            Self.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? "";

        /// <summary>%APPDATA%\HubeSoft\&lt;Name&gt; – Einstellungen.</summary>
        public static string DataFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HubeSoft", Name);

        /// <summary>%LOCALAPPDATA%\HubeSoft\&lt;Name&gt;\Protokolle – ein Protokoll je Vorgang.</summary>
        public static string LogFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HubeSoft", Name, "Protokolle");

        /// <summary>Läuft das Programm mit Administratorrechten (nötig für virtuelle Datenträger und BitLocker)?</summary>
        public static bool IsAdministrator
        {
            get
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
        }
    }
}
