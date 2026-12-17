using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace HubeSoft.BitLockerContainer.Tests
{
    public class DriveLettersTests
    {
        [Fact]
        public void NaechsterFreierNachDemWunsch()
        {
            var used = new HashSet<char> { 'C', 'D', 'E', 'F' };
            Assert.Equal('G', DriveLetters.NextFree('E', used));
        }

        [Fact]
        public void NachZGehtEsBeiDWeiter()
        {
            var used = new HashSet<char> { 'Y', 'Z' };
            Assert.Equal('D', DriveLetters.NextFree('Y', used));
        }

        [Fact]
        public void AlleBelegtErgibtNull()
        {
            var used = new HashSet<char>(DriveLetters.All);
            Assert.Null(DriveLetters.NextFree('E', used));
        }

        [Fact]
        public void FreieBuchstabenOhneABC()
        {
            var free = DriveLetters.Free(new HashSet<char> { 'D', 'X' });
            Assert.Equal('E', free.First());
            Assert.DoesNotContain('X', free);
            Assert.DoesNotContain('C', free);
            Assert.Equal(21, free.Count);
        }

        [Theory]
        [InlineData("E", 'E')]
        [InlineData("e:", 'E')]
        [InlineData(" t:\\ ", 'T')]
        public void BuchstabeLesen(string text, char expected) => Assert.Equal(expected, DriveLetters.Parse(text));

        [Theory]
        [InlineData("C")]
        [InlineData("A:")]
        [InlineData("EF")]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("1")]
        public void UngueltigeBuchstaben(string text) => Assert.Null(DriveLetters.Parse(text));

        [Fact]
        public void EintragMitBuchstabe()
        {
            string entry = DriveLetters.FormatEntry(@"D:\Demo\Tresor.vhdx", 't');
            Assert.Equal(@"D:\Demo\Tresor.vhdx*T", entry);
            var (path, letter) = DriveLetters.ParseEntry(entry);
            Assert.Equal(@"D:\Demo\Tresor.vhdx", path);
            Assert.Equal('T', letter);
        }

        [Fact]
        public void AlterEintragOhneBuchstabeIstAutomatisch()
        {
            var (path, letter) = DriveLetters.ParseEntry(@"\\NAS\Sicherung\Archiv.vhdx");
            Assert.Equal(@"\\NAS\Sicherung\Archiv.vhdx", path);
            Assert.Null(letter);
            Assert.Equal(@"\\NAS\Sicherung\Archiv.vhdx", DriveLetters.FormatEntry(path, null));
        }

        [Fact]
        public void BelegteEnthaltenLaufwerkC()
        {
            Assert.Contains('C', DriveLetters.Used());
        }
    }
}
