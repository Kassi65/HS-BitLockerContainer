using System.Linq;
using Xunit;

namespace HubeSoft.BitLockerContainer.Tests
{
    public class PasswordsTests
    {
        [Fact]
        public void Erzeugter_Code_hat_vier_Gruppen_aus_erlaubten_Zeichen()
        {
            string code = Passwords.Generate();
            string[] groups = code.Split('-');
            Assert.Equal(4, groups.Length);
            Assert.All(groups, g => Assert.Equal(5, g.Length));
            Assert.All(code.Replace("-", ""), c => Assert.Contains(c, Passwords.Alphabet));
            Assert.Null(Passwords.Validate(code, code));
        }

        [Fact]
        public void Erzeugte_Codes_sind_verschieden()
        {
            var codes = Enumerable.Range(0, 200).Select(_ => Passwords.Generate()).ToList();
            Assert.Equal(codes.Count, codes.Distinct().Count());
        }

        [Fact]
        public void Alphabet_ohne_verwechselbare_und_vertauschte_Zeichen()
        {
            foreach (char c in "0O1lIyYzZ") Assert.DoesNotContain(c, Passwords.Alphabet);
            Assert.Equal(Passwords.Alphabet.Length, Passwords.Alphabet.Distinct().Count());
        }

        [Theory]
        [InlineData("", "", "Pruefung_CodeLeer")]
        [InlineData("kurz", "kurz", "Pruefung_CodeKurz")]
        [InlineData("langgenug1", "langgenug2", "Pruefung_CodeUngleich")]
        [InlineData("mit\tTabulator", "mit\tTabulator", "Pruefung_CodeZeichen")]
        [InlineData("langgenug1", "langgenug1", null)]
        public void Eigener_Code_wird_geprueft(string code, string repeat, string expected)
        {
            Assert.Equal(expected, Passwords.Validate(code, repeat));
        }

        [Fact]
        public void Zu_langer_Code_wird_abgelehnt()
        {
            string code = new string('a', Passwords.MaxLength + 1);
            Assert.Equal("Pruefung_CodeLang", Passwords.Validate(code, code));
        }

        [Theory]
        [InlineData("111111-222222-333333-444444-555555-666666-077770-088880", "111111-222222-333333-444444-555555-666666-077770-088880")]
        [InlineData("111111 222222 333333 444444 555555 666666 077770 088880", "111111-222222-333333-444444-555555-666666-077770-088880")]
        [InlineData("111111222222333333444444555555666666077770088880", "111111-222222-333333-444444-555555-666666-077770-088880")]
        public void Gueltiger_Wiederherstellungsschluessel_wird_normalisiert(string input, string expected)
        {
            Assert.Equal(expected, Passwords.NormalizeRecoveryKey(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("111111-222222-333333-444444-555555-666666-077770")]              // zu kurz
        [InlineData("111112-222222-333333-444444-555555-666666-077770-088880")]       // nicht durch 11 teilbar
        [InlineData("720896-222222-333333-444444-555555-666666-077770-088880")]       // zu groß (65536 × 11)
        [InlineData("111111-222222-333333-444444-555555-666666-077770-08888a")]       // Buchstabe
        public void Ungueltiger_Wiederherstellungsschluessel_wird_abgelehnt(string input)
        {
            Assert.Null(Passwords.NormalizeRecoveryKey(input));
        }
    }
}
