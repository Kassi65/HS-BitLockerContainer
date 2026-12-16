using System;
using System.IO;
using HubeSoft.Design;
using Xunit;

namespace HubeSoft.BitLockerContainer.Tests
{
    public class LogAndKeyTests
    {
        private const string Key = "111111-222222-333333-444444-555555-666666-077770-088880";
        private const string Code = "h7Kqa-3mRtw-PbX9e-uN4cf";

        private static CreateResult Result() => new CreateResult
        {
            Path = @"D:\Demo\Tresor.vhdx",
            Created = new DateTime(2026, 12, 16, 18, 30, 0),
            Drive = "T:",
            RecoveryKey = Key,
            RecoveryKeyId = "3F2A9C1E-7B40-4D6E-9A15-C2E8B07D4F61",
            Passphrase = Code,
            PassphraseGenerated = true,
            Encrypted = true,
        };

        [Theory]
        [InlineData("de")]
        [InlineData("en")]
        [InlineData("es")]
        [InlineData("fr")]
        public void Schluesseldokument_enthaelt_den_Code_nur_auf_Wunsch(string language)
        {
            Sprache.Setzen(language);
            string without = KeyDocument.Text(Result(), includePassphrase: false);
            string with = KeyDocument.Text(Result(), includePassphrase: true);
            Assert.Contains(Key, without);
            Assert.Contains("3F2A9C1E-7B40-4D6E-9A15-C2E8B07D4F61", without);
            Assert.DoesNotContain(Code, without);
            Assert.Contains(Code, with);
            Assert.DoesNotContain("\n", without.Replace("\r\n", ""));   // nur CRLF
        }

        [Fact]
        public void Protokoll_enthaelt_nie_Geheimnisse()
        {
            Sprache.Setzen("de");
            CreateResult r = Result();
            var log = new OperationLog(Operation.Erstellen, r.Path);
            log.Detail("Log_Groesse", "10 GB");
            log.Step("Schritt_Anlegen");
            log.Step("Log_Schluesselkennung", r.RecoveryKeyId);
            log.Finish(Outcome.Erfolgreich);
            string text = ContainerLog.Text(log);
            Assert.Contains(r.RecoveryKeyId, text);
            Assert.DoesNotContain(Key, text);
            Assert.DoesNotContain(Code, text);
            Assert.Contains("erfolgreich", text);
        }

        [Fact]
        public void Protokolle_werden_geschrieben_und_auf_200_begrenzt()
        {
            string folder = Path.Combine(Path.GetTempPath(), "hsblc_log_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(folder);
                for (int i = 0; i < ContainerLog.Keep + 5; i++)
                {
                    string f = Path.Combine(folder, $"alt_{i:000}.txt");
                    File.WriteAllText(f, "x");
                    File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddDays(-1).AddMinutes(i));
                }
                var log = new OperationLog(Operation.Oeffnen, @"D:\Demo\Tresor.vhdx");
                log.Finish(Outcome.Erfolgreich);
                string written = ContainerLog.Write(log, folder);
                Assert.True(File.Exists(written));
                Assert.Equal(ContainerLog.Keep, Directory.GetFiles(folder, "*.txt").Length);
                Assert.Equal(written, ContainerLog.Latest(folder));
                Assert.False(File.Exists(Path.Combine(folder, "alt_000.txt")));   // die ältesten fallen weg
            }
            finally { Directory.Delete(folder, true); }
        }

        [Fact]
        public void Edition_Home_wird_erkannt()
        {
            Assert.True(BitLocker.IsHomeEdition("Core"));
            Assert.True(BitLocker.IsHomeEdition("CoreSingleLanguage"));
            Assert.False(BitLocker.IsHomeEdition("Professional"));
            Assert.False(BitLocker.IsHomeEdition("Enterprise"));
        }
    }
}
