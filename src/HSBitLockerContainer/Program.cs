using System;
using System.Linq;
using System.Windows.Forms;
using HubeSoft.Design;
using static HubeSoft.BitLockerContainer.Texte;

namespace HubeSoft.BitLockerContainer
{
    internal static class Program
    {
        /// <summary>Startoptionen, die nur der Debug-Build kennt (Screenshots, Tests unter Windows Home).</summary>
#if DEBUG
        internal static bool Demo, NoBitLocker;
#else
        internal static readonly bool Demo = false, NoBitLocker = false;
#endif

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            args = Sprache.Start(args, Settings.LoadLanguage());   // /lang:… hat Vorrang vor der gespeicherten Wahl
#if DEBUG
            Demo = args.Any(a => a.StartsWith("/demo", StringComparison.OrdinalIgnoreCase));
            NoBitLocker = args.Any(a => a.Equals("/nobitlocker", StringComparison.OrdinalIgnoreCase));
            // /demo:create, /demo:key, /demo:keycard, /demo:unlock, /demo:unlockcard, /demo:protection, /demo:letter zeigen einen Dialog allein mit Beispielinhalten (Screenshots, Prüfung)
            string dialog = args.FirstOrDefault(a => a.StartsWith("/demo:", StringComparison.OrdinalIgnoreCase))?.Substring(6).ToLowerInvariant();
            if (dialog != null)
            {
                ThemeMode mode = Settings.LoadTheme();
                var sample = new CreateResult
                {
                    Path = @"D:\Demo\Tresor.vhdx", Created = DateTime.Now, Drive = "T:", Encrypted = true, PassphraseGenerated = true,
                    Passphrase = "h7Kqa-3mRtw-PbX9e-uN4cf", RecoveryKeyId = "3F2A9C1E-7B40-4D6E-9A15-C2E8B07D4F61",
                    RecoveryKey = "111111-222222-333333-444444-555555-666666-077770-088880",
                };
                var card = new CreateResult
                {
                    Path = sample.Path, Created = sample.Created, Drive = "T:", Encrypted = true, RecoveryKeyId = sample.RecoveryKeyId,
                    RecoveryKey = sample.RecoveryKey, Protection = ProtectionMode.SmartCardOnly,
                    CertificateThumbprint = "0123456789ABCDEF0123456789ABCDEF01234567",
                };
                Form form = dialog == "key" ? new KeyResultDialog(mode, sample)
                          : dialog == "keycard" ? new KeyResultDialog(mode, card)
                          : dialog == "unlock" ? new UnlockDialog(mode, sample.Path, null)
                          : dialog == "unlockcard" ? new UnlockDialog(mode, sample.Path, null,
                                ProtectorTypes.Certificate | ProtectorTypes.Password | ProtectorTypes.RecoveryKey)
                          : dialog == "protection" ? new ProtectionDialog(mode, sample.Path, new ProtectionInfo { Types = ProtectorTypes.Password | ProtectorTypes.RecoveryKey, Thumbprints = new string[0] })
                          : dialog == "letter" ? new DriveLetterDialog(mode, sample.Path, 'T')
                          : (Form)new CreateDialog(mode, null, @"D:\Demo\Tresor.vhdx");
                Application.Run(form);
                return 0;
            }
#endif
            // Das Manifest verlangt Administratorrechte; fehlen sie trotzdem (z. B. Start über einen Dienst), klar melden
            if (!AppInfo.IsAdministrator && !Demo)
            {
                MessageBox.Show(T("Fehler_KeinAdmin"), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
#if !DEBUG
                return 1;
#endif
            }
            // .vhdx-Dateien als Parameter werden gleich in die Liste übernommen
            string[] files = args.Where(a => !a.StartsWith("/", StringComparison.Ordinal)).ToArray();
            using (var form = new MainForm(files))
            {
                Application.Run(form);
                return 0;
            }
        }
    }
}
