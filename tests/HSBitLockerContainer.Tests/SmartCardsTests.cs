using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using HubeSoft.Design;
using Xunit;

namespace HubeSoft.BitLockerContainer.Tests
{
    public class SmartCardsTests
    {
        [Theory]
        [InlineData("Microsoft Smart Card Key Storage Provider", true)]
        [InlineData("Microsoft Base Smart Card Crypto Provider", true)]
        [InlineData("Vendor SmartCard KSP", true)]
        [InlineData("Microsoft Software Key Storage Provider", false)]
        [InlineData("Microsoft Platform Crypto Provider", false)]
        [InlineData("Microsoft Enhanced RSA and AES Cryptographic Provider", false)]
        [InlineData(null, false)]
        public void Smartcard_Anbieter_werden_erkannt(string provider, bool expected) =>
            Assert.Equal(expected, SmartCards.IsSmartCardProvider(provider));

        [Theory]
        [InlineData("46 4f 72:15", "464F7215")]
        [InlineData("\u200e464F7215F2C7B7F9CFDEFE4DF8D3600B81550E45", "464F7215F2C7B7F9CFDEFE4DF8D3600B81550E45")]
        [InlineData(null, "")]
        public void Fingerabdruck_wird_vereinheitlicht(string input, string expected) =>
            Assert.Equal(expected, SmartCards.NormalizeThumbprint(input));

        [Theory]
        [InlineData("1.2.840.113549.1.1.1", true)]   // RSA
        [InlineData("1.2.840.10045.2.1", true)]      // ECC
        [InlineData("1.2.840.10040.4.1", false)]     // DSA
        public void Nur_RSA_und_ECC_Schluessel(string oid, bool expected) =>
            Assert.Equal(expected, SmartCards.IsSuitableKey(oid));

        [Fact]
        public void Zertifikat_mit_Softwareschluessel_ist_keine_Smartcard()
        {
            using (RSA rsa = RSA.Create(2048))
            {
                var request = new CertificateRequest("CN=HS-Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                using (X509Certificate2 cert = request.CreateSelfSigned(DateTimeOffset.Now, DateTimeOffset.Now.AddDays(1)))
                    Assert.False(SmartCards.IsSmartCardProvider(SmartCards.ProviderName(cert)));
            }
        }

        [Fact]
        public void Liste_enthaelt_nur_Smartcard_Zertifikate()
        {
            foreach (SmartCardCertificate c in SmartCards.List())
            {
                Assert.True(SmartCards.IsSmartCardProvider(c.Provider));
                Assert.Equal(SmartCards.NormalizeThumbprint(c.Thumbprint), c.Thumbprint);
            }
        }

        [Theory]
        [InlineData(-1, true, false)]
        [InlineData(10, false, true)]
        [InlineData(SmartCards.WarnDays - 1, false, true)]
        [InlineData(SmartCards.WarnDays + 1, false, false)]
        [InlineData(365, false, false)]
        public void Ablauf_wird_erkannt(int days, bool expired, bool soon)
        {
            var c = new SmartCardCertificate { NotAfter = DateTime.Now.AddDays(days) };
            Assert.Equal(expired, c.Expired);
            Assert.Equal(soon, c.ExpiresSoon);
        }

        [Fact]
        public void Schutzelemente_werden_zugeordnet()
        {
            Assert.Equal(ProtectorTypes.RecoveryKey | ProtectorTypes.Password, BitLocker.ToProtectorTypes(new uint[] { 3, 8 }));
            Assert.Equal(ProtectorTypes.RecoveryKey | ProtectorTypes.Certificate, BitLocker.ToProtectorTypes(new uint[] { 7, 3 }));
            Assert.Equal(ProtectorTypes.Other, BitLocker.ToProtectorTypes(new uint[] { 1 }));
            Assert.Equal(ProtectorTypes.None, BitLocker.ToProtectorTypes(new uint[0]));
        }

        [Fact]
        public void Schutzart_bestimmt_Code_und_Smartcard()
        {
            var o = new ContainerOptions { Protection = ProtectionMode.SmartCardOnly };
            Assert.False(o.UsesCode);
            Assert.True(o.UsesSmartCard);
            o.Protection = ProtectionMode.SmartCardAndCode;
            Assert.True(o.UsesCode && o.UsesSmartCard);
            o.Protection = ProtectionMode.Code;
            Assert.True(o.UsesCode);
            Assert.False(o.UsesSmartCard);
        }

        [Theory]
        [InlineData("de")]
        [InlineData("en")]
        [InlineData("es")]
        [InlineData("fr")]
        public void Protokoll_mit_Smartcard_enthaelt_Fingerabdruck_aber_nie_die_PIN(string language)
        {
            Sprache.Setzen(language);
            const string pin = "471108";
            const string thumbprint = "464F7215F2C7B7F9CFDEFE4DF8D3600B81550E45";
            var log = new OperationLog(Operation.Schuetzen, @"D:\Demo\Tresor.vhdx");
            log.Detail("Log_Schutz", Texte.T(ContainerOptions.ProtectionKey(ProtectionMode.SmartCardOnly)));
            log.Step("Log_RichtlinieGesetzt");
            log.Step("Log_ZertifikatHinzugefuegt", thumbprint);
            log.Step("Log_EntsperrenSmartcard");
            log.Step("Log_FalschePin");
            log.Step("Log_KennwortEntfernt");
            log.Finish(Outcome.Erfolgreich);
            string text = ContainerLog.Text(log);
            Assert.Contains(thumbprint, text);
            Assert.DoesNotContain(pin, text);
            Assert.DoesNotContain("Log_", text);   // alle Texte vorhanden
        }

        [Theory]
        [InlineData("de", "Smartcard, Zugangscode, Wiederherstellungsschlüssel")]
        [InlineData("en", "smart card, access code, recovery key")]
        public void Schutzarten_werden_beschrieben(string language, string expected)
        {
            Sprache.Setzen(language);
            Assert.Equal(expected, ContainerService.Describe(ProtectorTypes.Password | ProtectorTypes.RecoveryKey | ProtectorTypes.Certificate));
            Assert.Equal("", ContainerService.Describe(ProtectorTypes.None));
            foreach (string l in new[] { "es", "fr" })
            {
                Sprache.Setzen(l);
                Assert.DoesNotContain("Schutzart_", ContainerService.Describe(ProtectorTypes.Password | ProtectorTypes.RecoveryKey | ProtectorTypes.Certificate));
            }
        }
    }
}
