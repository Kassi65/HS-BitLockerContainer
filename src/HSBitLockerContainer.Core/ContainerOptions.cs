namespace HubeSoft.BitLockerContainer
{
    public enum ContainerFileSystem { Ntfs, ExFat }

    /// <summary>Womit der Container geöffnet wird (der Wiederherstellungsschlüssel kommt immer dazu).</summary>
    public enum ProtectionMode { Code, SmartCardAndCode, SmartCardOnly }

    /// <summary>Angaben für einen neuen Container.</summary>
    public sealed class ContainerOptions
    {
        /// <summary>Vollständiger Pfad der VHDX-Datei.</summary>
        public string Path { get; set; }

        /// <summary>Größe in GB (1 GB = 1024³ Bytes).</summary>
        public int SizeGb { get; set; } = 10;

        public ulong SizeBytes => (ulong)SizeGb * 1024UL * 1024UL * 1024UL;

        /// <summary>true = gesamten Platz sofort belegen, false = Datei wächst mit dem Inhalt.</summary>
        public bool FixedSize { get; set; }

        public ContainerFileSystem FileSystem { get; set; } = ContainerFileSystem.Ntfs;

        public EncryptionMethod Method { get; set; } = EncryptionMethod.XtsAes256;

        /// <summary>Gewünschter Laufwerksbuchstabe (D–Z); null = automatisch.</summary>
        public char? DriveLetter { get; set; }

        /// <summary>Zugangscode (Kennwort) – wird nie protokolliert oder gespeichert.</summary>
        public string Passphrase { get; set; }

        /// <summary>true = vom Programm erzeugt, false = vom Benutzer gewählt.</summary>
        public bool PassphraseGenerated { get; set; }

        public ProtectionMode Protection { get; set; } = ProtectionMode.Code;

        /// <summary>Fingerabdruck des Smartcard-Zertifikats (bei <see cref="ProtectionMode.SmartCardAndCode"/> und <see cref="ProtectionMode.SmartCardOnly"/>).</summary>
        public string CertificateThumbprint { get; set; }

        public bool UsesCode => Protection != ProtectionMode.SmartCardOnly;
        public bool UsesSmartCard => Protection != ProtectionMode.Code;

        /// <summary>Textschlüssel der Schutzart, z. B. für Protokoll und Schlüsseldokument.</summary>
        public static string ProtectionKey(ProtectionMode m) =>
            m == ProtectionMode.SmartCardOnly ? "Schutz_Smartcard" : m == ProtectionMode.SmartCardAndCode ? "Schutz_SmartcardCode" : "Schutz_Code";

        /// <summary>Nur für Tests unter Windows Home (Debug-Build, /nobitlocker): Container ohne BitLocker anlegen.</summary>
        public bool SkipEncryption { get; set; }

        public string FileSystemName => FileSystem == ContainerFileSystem.ExFat ? "exFAT" : "NTFS";

        public static string MethodName(EncryptionMethod m)
        {
            switch (m)
            {
                case EncryptionMethod.XtsAes128: return "XTS-AES 128";
                case EncryptionMethod.AesCbc256: return "AES-CBC 256";
                case EncryptionMethod.AesCbc128: return "AES-CBC 128";
                default: return "XTS-AES 256";
            }
        }
    }
}
