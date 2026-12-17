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

    /// <summary>Womit ein Volume entsperrt werden kann (Schutzelemente).</summary>
    [Flags]
    public enum ProtectorTypes
    {
        None = 0,
        RecoveryKey = 1,
        Password = 2,
        Certificate = 4,
        Other = 8,
    }

    /// <summary>Art des Entsperrens.</summary>
    public enum UnlockMethod { Code, RecoveryKey, SmartCard }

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
        /// <summary>Gruppenrichtlinie verbietet selbstsignierte Zertifikate (Standard von Windows).</summary>
        internal const uint FVE_E_POLICY_PROHIBITS_SELFSIGNED = 0x80310086;
        /// <summary>Smartcard-PIN falsch (kostet einen PIN-Versuch auf der Karte).</summary>
        internal const uint FVE_E_PRIVATEKEY_AUTH_FAILED = 0x80310094;

        // KeyProtectorType von Win32_EncryptableVolume
        private const uint TypeRecoveryKey = 3, TypeCertificate = 7, TypePassword = 8;

        // Nicht dokumentierter, von fvecerts.dll gelesener Richtlinienwert: 1 = selbstsignierte Zertifikate erlaubt
        private const string PolicyKey = @"SOFTWARE\Policies\Microsoft\FVE";
        private const string SelfSignedValue = "SelfSignedCertificates";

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
        /// Schützt das Volume mit Wiederherstellungsschlüssel, Zugangscode und/oder Smartcard-Zertifikat und
        /// verschlüsselt es (nur belegten Speicher – das neue Volume ist leer, deshalb geht das in Sekunden).
        /// <paramref name="passphrase"/> leer = ohne Zugangscode (dann ist ein Zertifikat Pflicht).
        /// Liefert Wiederherstellungsschlüssel und dessen Kennung.
        /// </summary>
        public static (string RecoveryKey, string RecoveryKeyId) Encrypt(string volumePath, string passphrase, EncryptionMethod method,
            Action<double> progress, string certificateThumbprint = null)
        {
            bool withCode = !string.IsNullOrEmpty(passphrase);
            bool withCard = !string.IsNullOrEmpty(certificateThumbprint);
            if (!withCode && !withCard) throw new ArgumentException("Zugangscode oder Zertifikat nötig.");
            using (ManagementObject v = FindVolume(volumePath))
            {
                // 1. Wiederherstellungsschlüssel (48 Ziffern, von Windows erzeugt)
                ManagementBaseObject rp = v.GetMethodParameters("ProtectKeyWithNumericalPassword");
                rp["FriendlyName"] = AppInfo.Name;
                string keyId = (string)Check(v.InvokeMethod("ProtectKeyWithNumericalPassword", rp, null), "Fehler_Wiederherstellungsschluessel")["VolumeKeyProtectorID"];
                ManagementBaseObject get = v.GetMethodParameters("GetKeyProtectorNumericalPassword");
                get["VolumeKeyProtectorID"] = keyId;
                string recoveryKey = (string)Check(v.InvokeMethod("GetKeyProtectorNumericalPassword", get, null), "Fehler_Wiederherstellungsschluessel")["NumericalPassword"];

                // 2. Zugangscode (Kennwort) und/oder Smartcard
                if (withCode)
                {
                    ManagementBaseObject pw = v.GetMethodParameters("ProtectKeyWithPassphrase");
                    pw["FriendlyName"] = AppInfo.Name;
                    pw["PassPhrase"] = passphrase;
                    Check(v.InvokeMethod("ProtectKeyWithPassphrase", pw, null), "Fehler_Zugangscode");
                }
                if (withCard) AddCertificateProtector(v, certificateThumbprint);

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
        public static bool Unlock(string volumePath, string secret, bool isRecoveryKey) =>
            Unlock(volumePath, secret, isRecoveryKey ? UnlockMethod.RecoveryKey : UnlockMethod.Code);

        /// <summary>
        /// Entsperrt mit Zugangscode, Wiederherstellungsschlüssel oder Smartcard (<paramref name="secret"/> = PIN).
        /// Bei Smartcard wird das Zertifikat des Containers genommen, das im Zertifikatspeicher liegt (Karte gesteckt),
        /// sofern <paramref name="thumbprint"/> nicht angegeben ist. Liefert false bei falschem Code, Schlüssel oder PIN.
        /// </summary>
        public static bool Unlock(string volumePath, string secret, UnlockMethod how, string thumbprint = null)
        {
            using (ManagementObject v = FindVolume(volumePath))
            {
                if (!IsLocked(v)) return true;
                string method;
                ManagementBaseObject p;
                switch (how)
                {
                    case UnlockMethod.RecoveryKey:
                        method = "UnlockWithNumericalPassword";
                        p = v.GetMethodParameters(method);
                        p["NumericalPassword"] = secret;
                        break;
                    case UnlockMethod.SmartCard:
                        method = "UnlockWithCertificateThumbprint";
                        p = v.GetMethodParameters(method);
                        p["CertThumbprint"] = thumbprint ?? ChooseCertificate(CertificateThumbprints(v));
                        p["Pin"] = secret;
                        break;
                    default:
                        method = "UnlockWithPassphrase";
                        p = v.GetMethodParameters(method);
                        p["PassPhrase"] = secret;
                        break;
                }
                uint rc = Convert.ToUInt32(v.InvokeMethod(method, p, null)["ReturnValue"]);
                if (rc == 0) return true;
                // falscher Code: je nach Windows-Version FVE_E_FAILED_AUTHENTICATION oder „Zugriff verweigert“;
                // falsche PIN: FVE_E_PRIVATEKEY_AUTH_FAILED
                if (rc == FVE_E_FAILED_AUTHENTICATION || rc == 0x80070005 || rc == FVE_E_PRIVATEKEY_AUTH_FAILED) return false;
                throw Fail("Fehler_Entsperren", rc);
            }
        }

        /// <summary>Erstes Zertifikat des Containers, das im Speicher des Benutzers liegt (Smartcard gesteckt).</summary>
        private static string ChooseCertificate(string[] thumbprints)
        {
            string found = thumbprints.FirstOrDefault(SmartCards.IsInStore);
            if (found == null) throw new ContainerException("Fehler_KeineSmartcard");
            return found;
        }

        // ------------------------------------------------------------------ Schutzelemente

        /// <summary>Schutzelemente des Volumes – auch im gesperrten Zustand lesbar.</summary>
        public static ProtectorTypes GetProtectorTypes(string volumePath)
        {
            using (ManagementObject v = FindVolume(volumePath))
                return ToProtectorTypes(Protectors(v).Select(x => x.Type));
        }

        /// <summary>Fingerabdrücke der Zertifikate, mit denen das Volume geschützt ist.</summary>
        public static string[] GetCertificateThumbprints(string volumePath)
        {
            using (ManagementObject v = FindVolume(volumePath))
                return CertificateThumbprints(v);
        }

        internal static ProtectorTypes ToProtectorTypes(System.Collections.Generic.IEnumerable<uint> types)
        {
            ProtectorTypes result = ProtectorTypes.None;
            foreach (uint t in types)
                result |= t == TypeRecoveryKey ? ProtectorTypes.RecoveryKey
                        : t == TypePassword ? ProtectorTypes.Password
                        : t == TypeCertificate ? ProtectorTypes.Certificate
                        : ProtectorTypes.Other;
            return result;
        }

        /// <summary>
        /// Fügt ein Smartcard-Zertifikat als Schutzelement hinzu (Volume muss entsperrt sein). Ist es schon
        /// vorhanden, passiert nichts. Selbstsignierte Zertifikate brauchen vorher <see cref="AllowSelfSignedCertificates"/>.
        /// </summary>
        public static void AddCertificateProtector(string volumePath, string thumbprint)
        {
            using (ManagementObject v = FindVolume(volumePath))
                AddCertificateProtector(v, thumbprint);
        }

        private static void AddCertificateProtector(ManagementObject v, string thumbprint)
        {
            thumbprint = SmartCards.NormalizeThumbprint(thumbprint);
            if (CertificateThumbprints(v).Contains(thumbprint)) return;
            ManagementBaseObject p = v.GetMethodParameters("ProtectKeyWithCertificateThumbprint");
            p["FriendlyName"] = AppInfo.Name;
            p["CertThumbprint"] = thumbprint;
            uint rc = Convert.ToUInt32(v.InvokeMethod("ProtectKeyWithCertificateThumbprint", p, null)["ReturnValue"]);
            if (rc == FVE_E_POLICY_PROHIBITS_SELFSIGNED) throw new ContainerException("Fehler_SelbstSigniert");
            if (rc != 0) throw Fail("Fehler_Smartcard", rc);
        }

        /// <summary>
        /// Entfernt den Zugangscode, sodass nur noch Smartcard oder Wiederherstellungsschlüssel öffnen.
        /// Verweigert, wenn eines von beiden fehlt (sonst wäre der Container nicht mehr zu öffnen).
        /// </summary>
        public static void RemovePasswordProtectors(string volumePath)
        {
            using (ManagementObject v = FindVolume(volumePath))
            {
                var list = Protectors(v);
                ProtectorTypes types = ToProtectorTypes(list.Select(x => x.Type));
                if (!types.HasFlag(ProtectorTypes.Certificate) || !types.HasFlag(ProtectorTypes.RecoveryKey))
                    throw new ContainerException("Fehler_KennwortEntfernen");
                foreach (var (id, type) in list.Where(x => x.Type == TypePassword))
                {
                    ManagementBaseObject p = v.GetMethodParameters("DeleteKeyProtector");
                    p["VolumeKeyProtectorID"] = id;
                    Check(v.InvokeMethod("DeleteKeyProtector", p, null), "Fehler_KennwortEntfernenWindows");
                }
            }
        }

        /// <summary>
        /// Entfernt alle Smartcard-Zertifikate außer <paramref name="keepThumbprint"/> (z. B. nach dem Erneuern).
        /// Verweigert, wenn das zu behaltende Zertifikat oder der Wiederherstellungsschlüssel fehlt. Liefert die Anzahl.
        /// </summary>
        public static int RemoveCertificateProtectors(string volumePath, string keepThumbprint)
        {
            keepThumbprint = SmartCards.NormalizeThumbprint(keepThumbprint);
            using (ManagementObject v = FindVolume(volumePath))
            {
                var list = Protectors(v);
                var certs = list.Where(x => x.Type == TypeCertificate).Select(x => (x.Id, Thumbprint: CertificateThumbprint(v, x.Id))).ToList();
                // ohne zu behaltendes Zertifikat (alle entfernen) muss ein Zugangscode bleiben
                bool remains = keepThumbprint.Length == 0 ? list.Any(x => x.Type == TypePassword) : certs.Any(c => c.Thumbprint == keepThumbprint);
                if (!remains || !list.Any(x => x.Type == TypeRecoveryKey))
                    throw new ContainerException("Fehler_ZertifikatEntfernen");
                int removed = 0;
                foreach (var c in certs.Where(c => c.Thumbprint != keepThumbprint))
                {
                    ManagementBaseObject p = v.GetMethodParameters("DeleteKeyProtector");
                    p["VolumeKeyProtectorID"] = c.Id;
                    Check(v.InvokeMethod("DeleteKeyProtector", p, null), "Fehler_ZertifikatEntfernenWindows");
                    removed++;
                }
                return removed;
            }
        }

        /// <summary>
        /// Setzt den Zugangscode: trägt den neuen ein und entfernt danach alle bisherigen (in dieser Reihenfolge,
        /// damit der Container nie ohne Code dasteht, falls etwas schiefgeht).
        /// </summary>
        public static void SetPassword(string volumePath, string passphrase)
        {
            using (ManagementObject v = FindVolume(volumePath))
            {
                var old = Protectors(v).Where(x => x.Type == TypePassword).Select(x => x.Id).ToList();
                ManagementBaseObject pw = v.GetMethodParameters("ProtectKeyWithPassphrase");
                pw["FriendlyName"] = AppInfo.Name;
                pw["PassPhrase"] = passphrase;
                Check(v.InvokeMethod("ProtectKeyWithPassphrase", pw, null), "Fehler_Zugangscode");
                foreach (string id in old)
                {
                    ManagementBaseObject p = v.GetMethodParameters("DeleteKeyProtector");
                    p["VolumeKeyProtectorID"] = id;
                    Check(v.InvokeMethod("DeleteKeyProtector", p, null), "Fehler_KennwortEntfernenWindows");
                }
            }
        }

        /// <summary>Wiederherstellungsschlüssel und dessen Kennung (Volume muss entsperrt sein).</summary>
        public static (string RecoveryKey, string RecoveryKeyId) GetRecoveryKey(string volumePath)
        {
            using (ManagementObject v = FindVolume(volumePath))
            {
                string id = Protectors(v).Where(x => x.Type == TypeRecoveryKey).Select(x => x.Id).FirstOrDefault()
                            ?? throw new ContainerException("Fehler_KeinWiederherstellungsschluessel");
                ManagementBaseObject p = v.GetMethodParameters("GetKeyProtectorNumericalPassword");
                p["VolumeKeyProtectorID"] = id;
                string key = (string)Check(v.InvokeMethod("GetKeyProtectorNumericalPassword", p, null), "Fehler_Wiederherstellungsschluessel")["NumericalPassword"];
                return (key, id.Trim('{', '}'));
            }
        }

        /// <summary>Erlaubt BitLocker selbstsignierte Zertifikate (Richtlinie für den ganzen PC)?</summary>
        public static bool SelfSignedCertificatesAllowed
        {
            get
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(PolicyKey))
                    return key?.GetValue(SelfSignedValue) is int i && i == 1;
            }
        }

        /// <summary>Setzt die Richtlinie für selbstsignierte Zertifikate. Liefert true, wenn sie geändert wurde.</summary>
        public static bool AllowSelfSignedCertificates()
        {
            if (SelfSignedCertificatesAllowed) return false;
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(PolicyKey))
                key.SetValue(SelfSignedValue, 1, RegistryValueKind.DWord);
            return true;
        }

        private static (string Id, uint Type)[] Protectors(ManagementObject v)
        {
            // Mit null statt Parameterobjekt scheitert GetKeyProtectors mit 0x800706BE (RPC-Aufruf fehlgeschlagen);
            // ein leeres Parameterobjekt (KeyProtectorType nicht gesetzt) liefert alle Schutzelemente.
            ManagementBaseObject all = v.GetMethodParameters("GetKeyProtectors");
            ManagementBaseObject r = Check(v.InvokeMethod("GetKeyProtectors", all, null), "Fehler_Status");
            var ids = r["VolumeKeyProtectorID"] as string[] ?? new string[0];
            return ids.Select(id =>
            {
                ManagementBaseObject p = v.GetMethodParameters("GetKeyProtectorType");
                p["VolumeKeyProtectorID"] = id;
                return (id, Convert.ToUInt32(Check(v.InvokeMethod("GetKeyProtectorType", p, null), "Fehler_Status")["KeyProtectorType"]));
            }).ToArray();
        }

        private static string[] CertificateThumbprints(ManagementObject v) =>
            Protectors(v).Where(x => x.Type == TypeCertificate).Select(x => CertificateThumbprint(v, x.Id)).ToArray();

        private static string CertificateThumbprint(ManagementObject v, string protectorId)
        {
            ManagementBaseObject p = v.GetMethodParameters("GetKeyProtectorCertificate");
            p["VolumeKeyProtectorID"] = protectorId;
            return SmartCards.NormalizeThumbprint((string)Check(v.InvokeMethod("GetKeyProtectorCertificate", p, null), "Fehler_Status")["CertThumbprint"]);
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
