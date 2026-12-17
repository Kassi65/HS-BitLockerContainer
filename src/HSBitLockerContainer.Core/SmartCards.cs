using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>Zertifikat auf einer Smartcard (z. B. YubiKey PIV) zur Auswahl.</summary>
    public sealed class SmartCardCertificate
    {
        public string Thumbprint { get; set; }
        public string Name { get; set; }
        public string Issuer { get; set; }
        public DateTime NotAfter { get; set; }
        public string Provider { get; set; }
        public bool Expired => NotAfter < DateTime.Now;

        /// <summary>Läuft in weniger als <see cref="SmartCards.WarnDays"/> Tagen ab (und ist noch gültig).</summary>
        public bool ExpiresSoon => !Expired && NotAfter < DateTime.Now.AddDays(SmartCards.WarnDays);
    }

    /// <summary>
    /// Smartcard-Zertifikate im Speicher des Benutzers. Windows legt sie dort beim Einstecken der Karte ab
    /// (Zertifikatsverteilung); der private Schlüssel bleibt auf der Karte. Erkannt werden sie am Schlüsselanbieter.
    /// </summary>
    public static class SmartCards
    {
        /// <summary>So viele Tage vor dem Ablauf weist das Programm auf ein neues Zertifikat hin.</summary>
        public const int WarnDays = 30;

        private const string OidRsa = "1.2.840.113549.1.1.1";
        private const string OidEcc = "1.2.840.10045.2.1";

        /// <summary>Smartcard-Zertifikate mit RSA- oder ECC-Schlüssel, die neuesten zuerst.</summary>
        public static IReadOnlyList<SmartCardCertificate> List()
        {
            var result = new List<SmartCardCertificate>();
            using (var store = new X509Store(StoreName.My, StoreLocation.CurrentUser))
            {
                store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
                foreach (X509Certificate2 c in store.Certificates)
                {
                    string provider = ProviderName(c);
                    if (!IsSmartCardProvider(provider) || !IsSuitableKey(c.PublicKey.Oid?.Value)) continue;
                    result.Add(new SmartCardCertificate
                    {
                        Thumbprint = NormalizeThumbprint(c.Thumbprint),
                        Name = c.GetNameInfo(X509NameType.SimpleName, false),
                        Issuer = c.GetNameInfo(X509NameType.SimpleName, true),
                        NotAfter = c.NotAfter,
                        Provider = provider,
                    });
                }
            }
            return result.OrderByDescending(x => x.NotAfter).ToList();
        }

        /// <summary>Liegt das Zertifikat im Speicher des Benutzers (d. h. die Karte war bzw. ist gesteckt)?</summary>
        public static bool IsInStore(string thumbprint)
        {
            thumbprint = NormalizeThumbprint(thumbprint);
            if (thumbprint.Length == 0) return false;
            using (var store = new X509Store(StoreName.My, StoreLocation.CurrentUser))
            {
                store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
                return store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint, false).Count > 0;
            }
        }

        /// <summary>Fingerabdruck nur aus Hex-Ziffern in Großbuchstaben (Leerzeichen, Doppelpunkte usw. entfernt).</summary>
        public static string NormalizeThumbprint(string thumbprint) =>
            new string((thumbprint ?? "").Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();

        /// <summary>Anbieter einer Smartcard, z. B. „Microsoft Smart Card Key Storage Provider“.</summary>
        public static bool IsSmartCardProvider(string providerName) =>
            providerName != null &&
            (providerName.IndexOf("Smart Card", StringComparison.OrdinalIgnoreCase) >= 0 ||
             providerName.IndexOf("SmartCard", StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>BitLocker nimmt RSA- und ECC-Schlüssel an.</summary>
        public static bool IsSuitableKey(string publicKeyOid) => publicKeyOid == OidRsa || publicKeyOid == OidEcc;

        /// <summary>Schlüsselanbieter laut Zertifikatseigenschaft, ohne den privaten Schlüssel zu öffnen (keine PIN-Abfrage).</summary>
        internal static string ProviderName(X509Certificate2 c)
        {
            int size = 0;
            if (!CertGetCertificateContextProperty(c.Handle, CERT_KEY_PROV_INFO_PROP_ID, IntPtr.Zero, ref size) || size <= 0)
                return null;
            IntPtr buffer = Marshal.AllocHGlobal(size);
            try
            {
                if (!CertGetCertificateContextProperty(c.Handle, CERT_KEY_PROV_INFO_PROP_ID, buffer, ref size)) return null;
                // CRYPT_KEY_PROV_INFO: pwszContainerName, pwszProvName, …
                return Marshal.PtrToStringUni(Marshal.ReadIntPtr(buffer, IntPtr.Size));
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }

        private const int CERT_KEY_PROV_INFO_PROP_ID = 2;

        [DllImport("crypt32.dll", SetLastError = true)]
        private static extern bool CertGetCertificateContextProperty(IntPtr pCertContext, int dwPropId, IntPtr pvData, ref int pcbData);
    }
}
