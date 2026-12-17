using System;
using System.IO;
using System.Linq;
using Xunit;

namespace HubeSoft.BitLockerContainer.Tests
{
    public class PathRulesTests : IDisposable
    {
        private readonly string folder = Path.Combine(Path.GetTempPath(), "hsblc_test_" + Guid.NewGuid().ToString("N"));

        public PathRulesTests() => Directory.CreateDirectory(folder);

        public void Dispose() => Directory.Delete(folder, true);

        private ContainerOptions Options(string name = "Tresor", int sizeGb = 10, bool fixedSize = false) => new ContainerOptions
        {
            Path = Path.Combine(folder, name),
            SizeGb = sizeGb,
            FixedSize = fixedSize,
            PassphraseGenerated = true,
        };

        private static string[] Keys(ContainerOptions o, long? free = null, string fs = "NTFS") =>
            PathRules.CheckCreate(o, _ => free, _ => fs).Select(f => (f.IsError ? "E:" : "W:") + f.Key).ToArray();

        [Fact]
        public void Endung_vhdx_wird_ergaenzt()
        {
            Assert.Equal(@"D:\Demo\Tresor.vhdx", PathRules.NormalizeContainerPath(@"D:\Demo\Tresor"));
            Assert.Equal(@"D:\Demo\Tresor.vhdx", PathRules.NormalizeContainerPath("\"D:\\Demo\\Tresor.VHDX\"").Replace(".VHDX", ".vhdx"));
            Assert.Null(PathRules.NormalizeContainerPath("Tresor"));   // relativ
            Assert.Null(PathRules.NormalizeContainerPath("  "));
        }

        [Fact]
        public void Gueltige_Angaben_ohne_Meldung()
        {
            Assert.Empty(Keys(Options(), free: 100L << 30));
        }

        [Fact]
        public void Nur_Smartcard_braucht_keinen_Zugangscode()
        {
            ContainerOptions o = Options();
            o.PassphraseGenerated = false;
            o.Passphrase = null;
            o.Protection = ProtectionMode.SmartCardOnly;
            Assert.Empty(Keys(o, free: 100L << 30));
            o.Protection = ProtectionMode.SmartCardAndCode;
            Assert.Contains("E:Pruefung_CodeLeer", Keys(o, free: 100L << 30));
        }

        [Fact]
        public void Vorhandene_Datei_wird_nie_ueberschrieben()
        {
            File.WriteAllText(Path.Combine(folder, "Tresor.vhdx"), "x");
            Assert.Contains("E:Pruefung_DateiVorhanden", Keys(Options()));
        }

        [Fact]
        public void Fehlender_Ordner_ist_ein_Fehler()
        {
            var o = Options();
            o.Path = Path.Combine(folder, "gibtsnicht", "Tresor.vhdx");
            Assert.Equal(new[] { "E:Pruefung_OrdnerFehlt" }, Keys(o));
        }

        [Fact]
        public void Wenig_Platz_ist_bei_fester_Groesse_ein_Fehler_sonst_eine_Warnung()
        {
            Assert.Contains("E:Pruefung_PlatzFest", Keys(Options(fixedSize: true), free: 1L << 30));
            Assert.Contains("W:Pruefung_PlatzDynamisch", Keys(Options(fixedSize: false), free: 1L << 30));
        }

        [Fact]
        public void Fat32_erlaubt_keine_Dateien_ab_4_GB()
        {
            Assert.Contains("E:Pruefung_Fat32", Keys(Options(sizeGb: 4), fs: "FAT32"));
            Assert.DoesNotContain("E:Pruefung_Fat32", Keys(Options(sizeGb: 3), fs: "FAT32"));
            Assert.DoesNotContain("E:Pruefung_Fat32", Keys(Options(sizeGb: 100), fs: "exFAT"));
        }

        [Fact]
        public void Groesse_ausserhalb_der_Grenzen()
        {
            Assert.Contains("E:Pruefung_Groesse", Keys(Options(sizeGb: 0)));
            Assert.Contains("E:Pruefung_Groesse", Keys(Options(sizeGb: PathRules.MaxSizeGb + 1)));
        }

        [Fact]
        public void Eigener_Code_wird_geprueft()
        {
            var o = Options();
            o.PassphraseGenerated = false;
            o.Passphrase = "kurz";
            Assert.Contains("E:Pruefung_CodeKurz", Keys(o));
        }

        [Theory]
        [InlineData(@"\\server\freigabe\Tresor.vhdx", true)]
        [InlineData(@"\\?\UNC\server\freigabe\Tresor.vhdx", true)]
        [InlineData(@"\\?\C:\Tresor.vhdx", false)]
        public void Netzpfade_werden_erkannt(string path, bool expected)
        {
            Assert.Equal(expected, PathRules.IsNetworkPath(path));
        }

        [Theory]
        [InlineData(@"D:\Demo\Mein Tresor.vhdx", ContainerFileSystem.Ntfs, "Mein Tresor")]
        [InlineData(@"D:\Demo\Projekte;2026.vhdx", ContainerFileSystem.Ntfs, "Projekte2026")]
        [InlineData(@"D:\Demo\Ein sehr langer Containername.vhdx", ContainerFileSystem.ExFat, "Ein sehr la")]
        [InlineData(@"D:\Demo\....vhdx", ContainerFileSystem.Ntfs, "Container")]
        public void Volumebezeichnung_aus_dem_Dateinamen(string path, ContainerFileSystem fs, string expected)
        {
            Assert.Equal(expected, PathRules.VolumeLabel(path, fs));
        }

        [Fact]
        public void Schluesseldatei_im_Container_ist_ein_Fehler()
        {
            Finding f = PathRules.CheckKeyFile(@"T:\Schluessel.txt", @"D:\Demo\Tresor.vhdx", "T:", p => Path.GetPathRoot(p));
            Assert.True(f.IsError);
            Assert.Equal("Pruefung_SchluesselImContainer", f.Key);
        }

        [Fact]
        public void Schluesseldatei_auf_dem_Laufwerk_des_Containers_ist_eine_Warnung()
        {
            Finding f = PathRules.CheckKeyFile(@"D:\Schluessel.txt", @"D:\Demo\Tresor.vhdx", "T:", p => Path.GetPathRoot(p));
            Assert.False(f.IsError);
            Assert.Equal("Pruefung_SchluesselGleichesLaufwerk", f.Key);
            Assert.Null(PathRules.CheckKeyFile(@"E:\Schluessel.txt", @"D:\Demo\Tresor.vhdx", "T:", p => Path.GetPathRoot(p)));
        }

        [Fact]
        public void Volumewurzel_bei_UNC_ist_die_Freigabe()
        {
            Assert.Equal(@"\\nas\daten\", PathRules.VolumeRoot(@"\\nas\daten\ordner\Tresor.vhdx"));
        }
    }
}
