using System;
using System.ComponentModel;
using System.Linq;
using System.Management;
using System.Threading;
using Microsoft.Win32;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>Verschlüsselungsverfahren; die Zahlen sind die Werte von Win32_EncryptableVolume.Encrypt.</summary>
    public enum EncryptionMethod
    {
        XtsAes256 = 7,
        XtsAes128 = 6,
        AesCbc256 = 4,
        AesCbc128 = 3,
    }

    /// <summary>
    /// BitLocker über WMI (root\CIMV2\Security\MicrosoftVolumeEncryption, Klasse Win32_EncryptableVolume).
    /// Braucht Administratorrechte. Verschlüsseln geht nur unter Windows Pro, Enterprise und Education;
    /// Entsperren auch unter Home.
    /// </summary>
    public static class BitLocker
    {
        private const string Namespace = @"\\.\root\CIMV2\Security\MicrosoftVolumeEncryption";

        // HRESULT-Werte von BitLocker (FVE_E_…)
        internal const uint FVE_E_FAILED_AUTHENTICATION = 0x80310027;
        /// <summary>„Diese Windows-Version unterstützt das Feature nicht“ – z. B. Kennwortschutz unter Home.</summary>
        internal const uint FVE_E_NOT_SUPPORTED_ON_THIS_EDITION = 0x8031005A;

        /// <summary>Windows-Edition laut Registrierung, z. B. „Professional“ oder „Core“ (= Home).</summary>
        public static string EditionId
        {
            get
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                    return key?.GetValue("EditionID") as string ?? "";
            }
        }

        /// <summary>Anzeigename der Windows-Version, z. B. „Windows 11 Pro“.</summary>
        public static string ProductName
        {
            get
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    string name = key?.GetValue("ProductName") as string ?? "Windows";
                    // ProductName nennt aus Kompatibilitätsgründen auch unter Windows 11 „Windows 10“
                    if (int.TryParse(key?.GetValue("CurrentBuildNumber") as string, out int build) && build >= 22000)
                        name = name.Replace("Windows 10", "Windows 11");
                    return name;
                }
            }
        }

        /// <summary>Home-Editionen (Core, CoreN, CoreSingleLanguage, CoreCountrySpecific) können nicht selbst verschlüsseln.</summary>
        public static bool IsHomeEdition(string editionId) =>
            editionId != null && editionId.StartsWith("Core", StringComparison.OrdinalIgnoreCase);

        /// <summary>Kann dieses Windows BitLocker-Container erstellen?</summary>
        public static bool CanEncrypt => !IsHomeEdition(EditionId) && IsAvailable();

        /// <summary>Ist die BitLocker-Schnittstelle erreichbar (braucht Administratorrechte)?</summary>
        public static bool IsAvailable()
        {
            try
            {
                using (var cls = new ManagementClass(Scope(), new ManagementPath("Win32_EncryptableVolume"), null))
                {
                    cls.Get();
                    return true;
                }
            }
            catch (ManagementException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (System.Runtime.InteropServices.COMException) { return false; }
        }

        /// <summary>Volume als BitLocker-Objekt; wartet kurz, weil neue Volumes erst nach einem Moment erscheinen.</summary>
        public static ManagementObject FindVolume(string volumePath, int waitSeconds = 10)
        {
            DateTime end = DateTime.UtcNow.AddSeconds(waitSeconds);
            while (true)
            {
                using (var search = new ManagementObjectSearcher(Scope(), new ObjectQuery("SELECT * FROM Win32_EncryptableVolume")))
                {
                    ManagementObject v = search.Get().Cast<ManagementObject>()
                        .FirstOrDefault(o => string.Equals((string)o["DeviceID"], volumePath, StringComparison.OrdinalIgnoreCase));
                    if (v != null) return v;
                }
                if (DateTime.UtcNow > end) throw new ContainerException("Fehler_BitLockerVolume");
                Thread.Sleep(500);
            }
        }

        /// <summary>
        /// Schützt das Volume mit Wiederherstellungsschlüssel und Zugangscode und verschlüsselt es
        /// (nur belegten Speicher – das neue Volume ist leer, deshalb geht das in Sekunden).
        /// Liefert Wiederherstellungsschlüssel und dessen Kennung.
        /// </summary>
        public static (string RecoveryKey, string RecoveryKeyId) Encrypt(string volumePath, string passphrase, EncryptionMethod method,
            Action<double> progress)
        {
            using (ManagementObject v = FindVolume(volumePath))
            {
                // 1. Wiederherstellungsschlüssel (48 Ziffern, von Windows erzeugt)
                ManagementBaseObject rp = v.GetMethodParameters("ProtectKeyWithNumericalPassword");
                rp["FriendlyName"] = AppInfo.Name;
                string keyId = (string)Check(v.InvokeMethod("ProtectKeyWithNumericalPassword", rp, null), "Fehler_Wiederherstellungsschluessel")["VolumeKeyProtectorID"];
                ManagementBaseObject get = v.GetMethodParameters("GetKeyProtectorNumericalPassword");
                get["VolumeKeyProtectorID"] = keyId;
                string recoveryKey = (string)Check(v.InvokeMethod("GetKeyProtectorNumericalPassword", get, null), "Fehler_Wiederherstellungsschluessel")["NumericalPassword"];

                // 2. Zugangscode (Kennwort)
                ManagementBaseObject pw = v.GetMethodParameters("ProtectKeyWithPassphrase");
                pw["FriendlyName"] = AppInfo.Name;
                pw["PassPhrase"] = passphrase;
                Check(v.InvokeMethod("ProtectKeyWithPassphrase", pw, null), "Fehler_Zugangscode");

                // 3. Verschlüsseln: nur belegter Speicher (EncryptionFlags = 1)
                ManagementBaseObject enc = v.GetMethodParameters("Encrypt");
                enc["EncryptionMethod"] = (uint)method;
                enc["EncryptionFlags"] = 1u;
                Check(v.InvokeMethod("Encrypt", enc, null), "Fehler_Verschluesseln");

                WaitUntilEncrypted(v, progress);
                return (recoveryKey, keyId.Trim('{', '}'));
            }
        }

        private static void WaitUntilEncrypted(ManagementObject v, Action<double> progress)
        {
            DateTime start = DateTime.UtcNow;
            while (true)
            {
                ManagementBaseObject status = Check(v.InvokeMethod("GetConversionStatus", null, null), "Fehler_Verschluesseln");
                uint conversion = Convert.ToUInt32(status["ConversionStatus"]);
                progress?.Invoke(Convert.ToUInt32(status["EncryptionPercentage"]) / 100.0);
                if (conversion == 1) return;   // FullyEncrypted
                // 0 = noch nicht begonnen, 2 = läuft; ein Stillstand von mehr als einer Minute gilt als Fehler
                if (conversion == 0 && DateTime.UtcNow - start > TimeSpan.FromMinutes(1))
                    throw new ContainerException("Fehler_Verschluesseln", T("Fehler_KeinFortschritt"), "–");
                Thread.Sleep(500);
            }
        }

        /// <summary>Ist das Volume mit BitLocker geschützt (verschlüsselt oder gesperrt)?</summary>
        public static bool IsProtected(ManagementObject v)
        {
            ManagementBaseObject r = v.InvokeMethod("GetLockStatus", null, null);
            if (Convert.ToUInt32(r["ReturnValue"]) == 0 && Convert.ToUInt32(r["LockStatus"]) == 1) return true;
            ManagementBaseObject s = v.InvokeMethod("GetConversionStatus", null, null);
            return Convert.ToUInt32(s["ReturnValue"]) == 0 && Convert.ToUInt32(s["ConversionStatus"]) != 0;
        }

        /// <summary>Ist das Volume gesperrt?</summary>
        public static bool IsLocked(string volumePath)
        {
            using (ManagementObject v = FindVolume(volumePath))
                return IsLocked(v);
        }

        private static bool IsLocked(ManagementObject v)
        {
            ManagementBaseObject r = Check(v.InvokeMethod("GetLockStatus", null, null), "Fehler_Status");
            return Convert.ToUInt32(r["LockStatus"]) == 1;
        }

        /// <summary>
        /// Entsperrt mit Zugangscode oder Wiederherstellungsschlüssel. Liefert false bei falschem Code
        /// bzw. Schlüssel, wirft bei anderen Fehlern.
        /// </summary>
        public static bool Unlock(string volumePath, string secret, bool isRecoveryKey)
        {
            using (ManagementObject v = FindVolume(volumePath))
            {
                if (!IsLocked(v)) return true;
                string method = isRecoveryKey ? "UnlockWithNumericalPassword" : "UnlockWithPassphrase";
                ManagementBaseObject p = v.GetMethodParameters(method);
                p[isRecoveryKey ? "NumericalPassword" : "PassPhrase"] = secret;
                ManagementBaseObject r = v.InvokeMethod(method, p, null);
                uint rc = Convert.ToUInt32(r["ReturnValue"]);
                if (rc == 0) return true;
                // falscher Code: je nach Windows-Version FVE_E_FAILED_AUTHENTICATION oder „Zugriff verweigert“
                if (rc == FVE_E_FAILED_AUTHENTICATION || rc == 0x80070005) return false;
                throw Fail("Fehler_Entsperren", rc);
            }
        }

        /// <summary>
        /// Sperrt das Volume. Ohne <paramref name="force"/> scheitert das, solange Dateien darauf geöffnet sind –
        /// dann liefert die Methode false.
        /// </summary>
        public static bool Lock(string volumePath, bool force)
        {
            using (ManagementObject v = FindVolume(volumePath))
            {
                if (IsLocked(v)) return true;
                ManagementBaseObject p = v.GetMethodParameters("Lock");
                p["ForceDismount"] = force;
                uint rc = Convert.ToUInt32(v.InvokeMethod("Lock", p, null)["ReturnValue"]);
                if (rc == 0) return true;
                if (!force) return false;
                throw Fail("Fehler_Sperren", rc);
            }
        }

        // ------------------------------------------------------------------ Hilfen

        private static string T(string key) => Texte.T(key);

        private static ManagementScope Scope() => new ManagementScope(Namespace, new ConnectionOptions
        {
            Impersonation = ImpersonationLevel.Impersonate,
            Authentication = AuthenticationLevel.PacketPrivacy,
            EnablePrivileges = true,
        });

        private static ManagementBaseObject Check(ManagementBaseObject result, string key)
        {
            uint rc = Convert.ToUInt32(result["ReturnValue"]);
            if (rc == 0) return result;
            throw Fail(key, rc);
        }

        /// <summary>Fehler mit dem Text von Windows (falls vorhanden) und dem HRESULT.</summary>
        internal static ContainerException Fail(string key, uint hresult)
        {
            if (hresult == FVE_E_NOT_SUPPORTED_ON_THIS_EDITION) return new ContainerException("Fehler_Edition", ProductName);
            string text = new Win32Exception(unchecked((int)hresult)).Message;
            return new ContainerException(key, text, "0x" + hresult.ToString("X8"));
        }
    }
}
