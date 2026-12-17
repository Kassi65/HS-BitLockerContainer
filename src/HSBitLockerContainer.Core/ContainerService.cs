using System;
using System.IO;
using System.Linq;
using System.Threading;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>Ergebnis von „Erstellen“. Enthält Geheimnisse – nur anzeigen, nie protokollieren oder speichern.</summary>
    public sealed class CreateResult
    {
        public string Path { get; set; }
        public DateTime Created { get; set; }
        public string Drive { get; set; }
        public string RecoveryKey { get; set; }
        public string RecoveryKeyId { get; set; }
        public string Passphrase { get; set; }
        public bool PassphraseGenerated { get; set; }
        public bool Encrypted { get; set; }
        public ProtectionMode Protection { get; set; }
        /// <summary>Fingerabdruck des Smartcard-Zertifikats oder null.</summary>
        public string CertificateThumbprint { get; set; }
    }

    /// <summary>Fortschritt: aktueller Schritt (Textschlüssel) und Anteil 0–1 am ganzen Vorgang.</summary>
    public sealed class StepProgress
    {
        public StepProgress(string key, double fraction) { Key = key; Fraction = fraction; }
        public string Key { get; }
        public double Fraction { get; }
    }

    public enum ContainerState { Fehlt, Geschlossen, Geoeffnet, Gesperrt, Unbekannt }

    /// <summary>Zustand eines bekannten Containers für die Liste.</summary>
    public sealed class ContainerStatus
    {
        public ContainerState State { get; set; }
        public string Drive { get; set; }
        public long SizeBytes { get; set; }
    }

    /// <summary>Zwischenstand beim Öffnen: angehängt, aber evtl. noch gesperrt.</summary>
    public sealed class OpenState
    {
        public string Path { get; set; }
        public DataVolume Volume { get; set; }
        public bool Protected { get; set; }
        public bool Locked { get; set; }
        public bool WasAttached { get; set; }
        /// <summary>Womit sich der Container entsperren lässt (nur bei <see cref="Protected"/>).</summary>
        public ProtectorTypes Protectors { get; set; }
    }

    public enum CloseResult { Geschlossen, InBenutzung }

    /// <summary>
    /// Abläufe für Erstellen, Öffnen und Schließen. Alle Methoden laufen im Hintergrund (Task.Run) und
    /// brauchen Administratorrechte. Jeder Schritt landet im <see cref="OperationLog"/>.
    /// </summary>
    public static class ContainerService
    {
        /// <summary>
        /// Erstellt den Container: VHDX anlegen → anhängen → GPT, Partition, formatieren → BitLocker.
        /// Bei Fehler oder Abbruch wird der Datenträger abgehängt und die angefangene Datei gelöscht.
        /// Der neue Container bleibt geöffnet (entsperrt, mit Laufwerksbuchstaben).
        /// </summary>
        public static CreateResult Create(ContainerOptions o, IProgress<StepProgress> progress, CancellationToken token, OperationLog log)
        {
            string path = PathRules.NormalizeContainerPath(o.Path) ?? throw new ContainerException("Pruefung_PfadUngueltig");
            log.Detail("Log_Groesse", $"{Format.N(o.SizeGb)} GB ({Texte.T(o.FixedSize ? "Art_Fest" : "Art_Dynamisch")})");
            log.Detail("Log_Dateisystem", o.FileSystemName);
            log.Detail("Log_Verfahren", o.SkipEncryption ? Texte.T("Log_OhneBitLocker") : ContainerOptions.MethodName(o.Method));
            log.Detail("Log_Schutz", Texte.T(ContainerOptions.ProtectionKey(o.Protection)));
            if (o.UsesCode) log.Detail("Log_Codeherkunft", Texte.T(o.PassphraseGenerated ? "Log_CodeErzeugt" : "Log_CodeEigen"));
            string thumbprint = o.UsesSmartCard ? SmartCards.NormalizeThumbprint(o.CertificateThumbprint) : null;
            if (o.UsesSmartCard && string.IsNullOrEmpty(thumbprint)) throw new ContainerException("Pruefung_KeineSmartcard");
            if (thumbprint != null) log.Detail("Log_Zertifikat", thumbprint);
            log.Detail("Log_Buchstabe", o.DriveLetter.HasValue ? DriveLetters.Display(o.DriveLetter.Value) : Texte.T("Buchstabe_Automatisch"));
            if (PathRules.IsNetworkPath(path)) log.Detail("Log_Speicherort", Texte.T("Log_Netzwerk"));

            double createShare = o.FixedSize ? 0.5 : 0.05;   // Anteil des Anlegens am Gesamtfortschritt
            bool created = false;
            try
            {
                log.Step("Schritt_Anlegen");
                progress?.Report(new StepProgress("Schritt_Anlegen", 0));
                VirtualDisk.Create(path, o.SizeBytes, o.FixedSize,
                    f => progress?.Report(new StepProgress("Schritt_Anlegen", (f ?? 0) * createShare)), token);
                created = true;
                token.ThrowIfCancellationRequested();

                log.Step("Schritt_Anhaengen");
                progress?.Report(new StepProgress("Schritt_Anhaengen", createShare));
                int disk = VirtualDisk.Attach(path, noDriveLetter: true);
                log.Step("Log_Datentraeger", disk);
                token.ThrowIfCancellationRequested();

                log.Step("Schritt_Formatieren");
                progress?.Report(new StepProgress("Schritt_Formatieren", createShare + 0.05));
                DataVolume volume = DiskSetup.PrepareNewDisk(disk, o.FileSystemName, PathRules.VolumeLabel(path, o.FileSystem), token, o.DriveLetter);
                log.Step("Log_Laufwerk", volume.Drive ?? "–");
                if (o.DriveLetter.HasValue && volume.DriveLetter != char.ToUpperInvariant(o.DriveLetter.Value))
                    log.Step("Log_BuchstabeAnders", DriveLetters.Display(o.DriveLetter.Value), volume.Drive ?? "–");
                token.ThrowIfCancellationRequested();

                var result = new CreateResult
                {
                    Path = path,
                    Created = DateTime.Now,
                    Drive = volume.Drive,
                    Passphrase = o.UsesCode ? o.Passphrase : null,
                    PassphraseGenerated = o.UsesCode && o.PassphraseGenerated,
                    Protection = o.Protection,
                    CertificateThumbprint = thumbprint,
                };
                if (!o.SkipEncryption)
                {
                    log.Step("Schritt_Verschluesseln");
                    if (thumbprint != null && BitLocker.AllowSelfSignedCertificates()) log.Step("Log_RichtlinieGesetzt");
                    double start = createShare + 0.1;
                    progress?.Report(new StepProgress("Schritt_Verschluesseln", start));
                    var (key, keyId) = BitLocker.Encrypt(volume.VolumePath, o.UsesCode ? o.Passphrase : null, o.Method,
                        f => progress?.Report(new StepProgress("Schritt_Verschluesseln", start + f * (1 - start))), thumbprint);
                    if (thumbprint != null) log.Step("Log_ZertifikatHinzugefuegt", thumbprint);
                    result.RecoveryKey = key;
                    result.RecoveryKeyId = keyId;
                    result.Encrypted = true;
                    log.Step("Log_Schluesselkennung", keyId);   // nur die Kennung, nie den Schlüssel
                }
                progress?.Report(new StepProgress("Schritt_Fertig", 1));
                log.Finish(Outcome.Erfolgreich);
                return result;
            }
            catch (Exception ex)
            {
                bool canceled = ex is OperationCanceledException;
                // Dynamische VHDX lassen sich auf manchen NAS (FRITZ!Box/Samba) anlegen und anhängen, aber nicht
                // einrichten (Code 40004); mit fester Größe klappt es dort.
                Exception report = ex;
                if (!canceled && !o.FixedSize && PathRules.IsNetworkPath(path) && ex is ContainerException ce &&
                    (ce.Key == "Fehler_Initialisieren" || ce.Key == "Fehler_Partition" || ce.Key == "Fehler_Formatieren"))
                    report = new ContainerException(ex, "Fehler_NetzDynamisch", ex.Message);
                log.Finish(canceled ? Outcome.Abgebrochen : Outcome.Fehler, canceled ? null : report.Message);
                if (created) Cleanup(path, log);
                if (report != ex) throw report;
                throw;
            }
        }

        /// <summary>Hängt ab und löscht die angefangene Datei; Fehler dabei landen nur im Protokoll.</summary>
        private static void Cleanup(string path, OperationLog log)
        {
            try
            {
                if (VirtualDisk.IsAttached(path)) VirtualDisk.Detach(path);
                if (File.Exists(path)) File.Delete(path);
                log.Step("Log_Aufgeraeumt");
            }
            catch (Exception ex)
            {
                log.Step("Log_AufraeumenFehler", ex.Message);
            }
        }

        /// <summary>Öffnen, Teil 1: anhängen und feststellen, ob ein Zugangscode nötig ist.</summary>
        public static OpenState Attach(string path, OperationLog log)
        {
            if (!File.Exists(path)) throw new ContainerException("Fehler_DateiFehlt");
            var state = new OpenState { Path = path, WasAttached = VirtualDisk.IsAttached(path) };
            log.Step("Schritt_Anhaengen");
            // ohne automatischen Laufwerksbuchstaben: sonst meldet Windows das gesperrte Laufwerk selbst und
            // nimmt dem Entsperren-Dialog den Vordergrund; den Buchstaben vergibt Finish nach dem Entsperren
            int disk = VirtualDisk.Attach(path, noDriveLetter: true);
            log.Step("Log_Datentraeger", disk);
            state.Volume = DiskSetup.FindDataVolume(disk);
            if (state.Volume == null)
            {
                if (!state.WasAttached) TryDetach(path);
                throw new ContainerException("Fehler_KeinVolume");
            }
            using (var v = TryFindBitLockerVolume(state.Volume.VolumePath))
            {
                state.Protected = v != null && BitLocker.IsProtected(v);
                state.Locked = state.Protected && BitLocker.IsLocked(state.Volume.VolumePath);
            }
            if (state.Protected)
            {
                try { state.Protectors = BitLocker.GetProtectorTypes(state.Volume.VolumePath); }
                catch (Exception ex) when (!(ex is OutOfMemoryException))
                {
                    // nicht lesbar: alle Wege anbieten, Grund ins Protokoll
                    state.Protectors = ProtectorTypes.Password | ProtectorTypes.RecoveryKey | ProtectorTypes.Certificate;
                    log.Step("Log_SchutzUnbekannt", ContainerLog.Describe(ex));
                }
            }
            log.Step(state.Locked ? "Log_Gesperrt" : state.Protected ? "Log_Entsperrt" : "Log_OhneBitLocker");
            return state;
        }

        /// <summary>Öffnen, Teil 2: entsperren. false = Code bzw. Schlüssel falsch.</summary>
        public static bool Unlock(OpenState state, string secret, bool isRecoveryKey, OperationLog log) =>
            Unlock(state, secret, isRecoveryKey ? UnlockMethod.RecoveryKey : UnlockMethod.Code, log);

        /// <summary>Öffnen, Teil 2: entsperren mit Code, Wiederherstellungsschlüssel oder Smartcard-PIN. false = falsch.</summary>
        public static bool Unlock(OpenState state, string secret, UnlockMethod how, OperationLog log)
        {
            log.Step(how == UnlockMethod.RecoveryKey ? "Log_EntsperrenSchluessel"
                   : how == UnlockMethod.SmartCard ? "Log_EntsperrenSmartcard" : "Log_EntsperrenCode");
            bool ok = BitLocker.Unlock(state.Volume.VolumePath, secret, how);
            log.Step(ok ? "Log_Entsperrt" : how == UnlockMethod.SmartCard ? "Log_FalschePin" : "Log_FalscherCode");
            if (ok) state.Locked = false;
            return ok;
        }

        /// <summary>
        /// Fügt einem geöffneten (entsperrten) Container ein Smartcard-Zertifikat hinzu und entfernt auf Wunsch
        /// den Zugangscode. Setzt dafür nötigenfalls die Richtlinie für selbstsignierte Zertifikate.
        /// Liefert die Schutzelemente danach.
        /// </summary>
        public static ProtectorTypes AddSmartCard(string path, string thumbprint, bool removePassword, OperationLog log) =>
            AddSmartCard(path, thumbprint, removePassword, false, log);

        /// <summary>Wie oben; <paramref name="removeOldCertificates"/> entfernt danach alle anderen Smartcard-Zertifikate (Erneuern).</summary>
        public static ProtectorTypes AddSmartCard(string path, string thumbprint, bool removePassword, bool removeOldCertificates, OperationLog log)
        {
            try
            {
                thumbprint = SmartCards.NormalizeThumbprint(thumbprint);
                if (thumbprint.Length == 0) throw new ContainerException("Pruefung_KeineSmartcard");
                int disk = VirtualDisk.AttachedDiskNumber(path) ?? throw new ContainerException("Fehler_NichtGeoeffnet");
                DataVolume volume = DiskSetup.FindDataVolume(disk, 2) ?? throw new ContainerException("Fehler_KeinVolume");
                if (BitLocker.IsLocked(volume.VolumePath)) throw new ContainerException("Fehler_NichtGeoeffnet");
                if (BitLocker.AllowSelfSignedCertificates()) log.Step("Log_RichtlinieGesetzt");
                BitLocker.AddCertificateProtector(volume.VolumePath, thumbprint);
                log.Step("Log_ZertifikatHinzugefuegt", thumbprint);
                if (removeOldCertificates)
                {
                    int removed = BitLocker.RemoveCertificateProtectors(volume.VolumePath, thumbprint);
                    log.Step("Log_AlteZertifikateEntfernt", removed);
                }
                if (removePassword)
                {
                    BitLocker.RemovePasswordProtectors(volume.VolumePath);
                    log.Step("Log_KennwortEntfernt");
                }
                ProtectorTypes types = BitLocker.GetProtectorTypes(volume.VolumePath);
                log.Finish(Outcome.Erfolgreich);
                return types;
            }
            catch (Exception ex)
            {
                log.Finish(Outcome.Fehler, ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Smartcard-Zertifikat des Containers, das abgelaufen ist oder bald abläuft – unter denen, die im Speicher
        /// des Benutzers liegen (gesteckte Karte). null = alles in Ordnung oder unbekannt.
        /// </summary>
        public static SmartCardCertificate ExpiringCertificate(OpenState state)
        {
            try
            {
                var own = BitLocker.GetCertificateThumbprints(state.Volume.VolumePath);
                var present = SmartCards.List().Where(c => own.Contains(c.Thumbprint)).ToList();
                // ist ein Zertifikat noch länger gültig, reicht das (z. B. schon erneuert)
                if (present.Count == 0 || present.Any(c => !c.Expired && !c.ExpiresSoon)) return null;
                return present.OrderBy(c => c.NotAfter).First();
            }
            catch (Exception ex) when (ex is ContainerException || ex is System.Management.ManagementException
                                     || ex is System.Security.Cryptography.CryptographicException) { return null; }
        }

        /// <summary>
        /// Öffnen, Teil 3: Laufwerksbuchstabe sicherstellen – <paramref name="wanted"/>, wenn angegeben und frei,
        /// sonst automatisch; hatte der Container schon einen Buchstaben, bleibt dieser. Liefert z. B. „E:“.
        /// </summary>
        public static string Finish(OpenState state, OperationLog log, char? wanted = null)
        {
            char letter = DiskSetup.AssignDriveLetter(state.Volume.DiskNumber, state.Volume.PartitionNumber, wanted);
            log.Step("Log_Laufwerk", letter + ":");
            if (wanted.HasValue && letter != char.ToUpperInvariant(wanted.Value))
                log.Step("Log_BuchstabeAnders", DriveLetters.Display(wanted.Value), letter + ":");
            log.Finish(Outcome.Erfolgreich);
            return letter + ":";
        }

        /// <summary>Öffnen abgebrochen (z. B. Code nicht eingegeben): wieder abhängen, wenn wir angehängt haben.</summary>
        public static void Abort(OpenState state, OperationLog log)
        {
            if (state != null && !state.WasAttached) TryDetach(state.Path);
            log.Step("Log_Abgehaengt");
            log.Finish(Outcome.Abgebrochen);
        }

        /// <summary>
        /// Schließen: sperren und abhängen. Ohne <paramref name="force"/> wird nichts getan, solange Dateien im
        /// Container geöffnet sind (Ergebnis <see cref="CloseResult.InBenutzung"/>).
        /// </summary>
        public static CloseResult Close(string path, bool force, OperationLog log)
        {
            int? disk = VirtualDisk.AttachedDiskNumber(path);
            if (disk == null)
            {
                log.Step("Log_NichtAngehaengt");
                log.Finish(Outcome.Erfolgreich);
                return CloseResult.Geschlossen;
            }
            DataVolume volume = DiskSetup.FindDataVolume(disk.Value, 2);
            if (volume != null)
            {
                using (var v = TryFindBitLockerVolume(volume.VolumePath))
                {
                    if (v != null && BitLocker.IsProtected(v))
                    {
                        log.Step(force ? "Log_SperrenErzwungen" : "Log_Sperren");
                        if (!BitLocker.Lock(volume.VolumePath, force))
                        {
                            log.Step("Log_InBenutzung");
                            return CloseResult.InBenutzung;
                        }
                    }
                }
            }
            log.Step("Schritt_Abhaengen");
            VirtualDisk.Detach(path);
            log.Finish(Outcome.Erfolgreich);
            return CloseResult.Geschlossen;
        }

        /// <summary>Zustand für die Liste (schnell genug für den Hintergrund, ohne Rückfragen).</summary>
        public static ContainerStatus GetStatus(string path)
        {
            var s = new ContainerStatus();
            try
            {
                if (!File.Exists(path)) { s.State = ContainerState.Fehlt; return s; }
                s.SizeBytes = new FileInfo(path).Length;
                int? disk = VirtualDisk.AttachedDiskNumber(path);
                if (disk == null) { s.State = ContainerState.Geschlossen; return s; }
                DataVolume volume = DiskSetup.FindDataVolume(disk.Value, 1);
                s.Drive = volume?.Drive;
                bool locked = false;
                if (volume?.VolumePath != null)
                    using (var v = TryFindBitLockerVolume(volume.VolumePath))
                        locked = v != null && BitLocker.IsProtected(v) && BitLocker.IsLocked(volume.VolumePath);
                s.State = locked ? ContainerState.Gesperrt : ContainerState.Geoeffnet;
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                s.State = ContainerState.Unbekannt;
            }
            return s;
        }

        private static System.Management.ManagementObject TryFindBitLockerVolume(string volumePath)
        {
            try { return BitLocker.FindVolume(volumePath, 3); }
            catch (ContainerException) { return null; }
            catch (System.Management.ManagementException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        private static void TryDetach(string path)
        {
            try { VirtualDisk.Detach(path); }
            catch (ContainerException) { }
        }
    }
}
