using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using HubeSoft.Design;
using static HubeSoft.BitLockerContainer.Texte;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>Füllt eine Auswahlliste mit den Smartcard-Zertifikaten des Benutzers (auch im <see cref="CreateDialog"/>).</summary>
    internal static class SmartCardChoices
    {
        private sealed class Item
        {
            public Item(SmartCardCertificate c) { Certificate = c; }
            public SmartCardCertificate Certificate { get; }
            public override string ToString()
            {
                string text = F("Smartcard_Eintrag", Certificate.Name, Certificate.Issuer, Certificate.NotAfter.ToString("d", Sprache.Kultur));
                return Certificate.Expired ? text + " " + T("Smartcard_Abgelaufen")
                     : Certificate.ExpiresSoon ? text + " " + T("Smartcard_LaeuftAb") : text;
            }
        }

        /// <summary>Liefert die Zahl der gefundenen Zertifikate; wählt <paramref name="thumbprint"/> wieder aus.</summary>
        public static int Fill(ComboBox box, string thumbprint)
        {
            box.Items.Clear();
            try
            {
                foreach (SmartCardCertificate c in SmartCards.List()) box.Items.Add(new Item(c));
            }
            catch (System.Security.Cryptography.CryptographicException) { }
            int index = box.Items.Cast<Item>().ToList().FindIndex(i => i.Certificate.Thumbprint == thumbprint);
            box.SelectedIndex = index >= 0 ? index : box.Items.Count > 0 ? 0 : -1;
            // Liste so breit wie der längste Eintrag, damit nichts abgeschnitten wird
            box.DropDownWidth = Math.Max(box.Width, box.Items.Cast<object>()
                .Select(i => TextRenderer.MeasureText(i.ToString(), box.Font).Width + SystemInformation.VerticalScrollBarWidth + 8)
                .DefaultIfEmpty(0).Max());
            return box.Items.Count;
        }

        public static string Selected(ComboBox box) => (box.SelectedItem as Item)?.Certificate.Thumbprint;
    }

    /// <summary>
    /// „Schutz ändern“ für einen geöffneten Container: Zugangscode setzen, ändern oder entfernen; Smartcard
    /// hinzufügen, ersetzen oder entfernen. Mindestens Zugangscode oder Smartcard bleibt immer.
    /// </summary>
    internal sealed class ProtectionDialog : ThemedForm
    {
        // Tastenkürzel (je Sprache eindeutig):
        //   de: Z C W A S K H B · en: O N R H S T A P · es: O N R M T F L P · fr: O V R H T F N P

        private enum CodeAction { Keep, Generate, Own, Remove }
        private enum CardAction { Keep, Add, Replace, Remove }

        private sealed class Choice<TAction>
        {
            public Choice(TAction action, string key) { Action = action; Key = key; }
            public TAction Action { get; }
            public string Key { get; }
            public override string ToString() => T(Key);
        }

        private readonly string containerPath;
        private readonly ProtectionInfo info;
        private readonly Label lblIntro = new Label { AutoSize = true, UseMnemonic = false };
        private readonly Label lblCodeAction = new Label();
        private readonly ComboBox cmbCodeAction = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Label lblCode = new Label();
        private readonly TextBox txtCode = new TextBox { BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true, MaxLength = Passwords.MaxLength };
        private readonly CheckBox chkShow = new CheckBox { AutoSize = true };
        private readonly Label lblRepeat = new Label();
        private readonly TextBox txtRepeat = new TextBox { BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true, MaxLength = Passwords.MaxLength };
        private readonly HintLabel lblCodeHint = new HintLabel { AutoSize = true, UseMnemonic = false };
        private readonly Label lblCardAction = new Label();
        private readonly ComboBox cmbCardAction = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Label lblCard = new Label();
        private readonly ComboBox cmbCard = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly HintLabel lblCardHint = new HintLabel { AutoSize = true, UseMnemonic = false };
        private readonly HintLabel lblNote = new HintLabel { AutoSize = true, UseMnemonic = false };
        private readonly Button btnCancel = new Button { DialogResult = DialogResult.Cancel };
        private readonly Button btnApply = new Button();
        private int cardCount;

        public ProtectionDialog(ThemeMode mode, string containerPath, ProtectionInfo info)
        {
            this.containerPath = containerPath;
            this.info = info;
            InitThemeMode(mode);
            BuildUi();
            ApplyTexts();
            cmbCodeAction.SelectedIndexChanged += (s, e) => UpdateUi();
            cmbCardAction.SelectedIndexChanged += (s, e) => UpdateUi();
            chkShow.CheckedChanged += (s, e) => txtCode.UseSystemPasswordChar = txtRepeat.UseSystemPasswordChar = !chkShow.Checked;
            btnApply.Click += (s, e) => Confirm();
        }

        /// <summary>Gewünschte Änderung nach „Übernehmen“ (DialogResult.OK).</summary>
        public ProtectionChange Change { get; private set; }

        private bool HasCode => info.Types.HasFlag(ProtectorTypes.Password);
        private bool HasCard => info.Types.HasFlag(ProtectorTypes.Certificate);

        protected override void ApplyTexts()
        {
            base.ApplyTexts();
            Text = T("Schutz_Titel");
            lblIntro.Text = F("Schutz_Text", Path.GetFileName(containerPath), ContainerService.Describe(info.Types));
            lblCodeAction.Text = T("Schutz_Zugangscode");
            cmbCodeAction.AccessibleName = T("Schutz_Zugangscode_Name");
            Fill(cmbCodeAction, HasCode
                ? new[] { new Choice<CodeAction>(CodeAction.Keep, "Schutz_Behalten"), new Choice<CodeAction>(CodeAction.Generate, "Schutz_CodeNeuErzeugen"),
                          new Choice<CodeAction>(CodeAction.Own, "Schutz_CodeSelbst"), new Choice<CodeAction>(CodeAction.Remove, "Schutz_Entfernen") }
                : new[] { new Choice<CodeAction>(CodeAction.Keep, "Schutz_KeinCode"), new Choice<CodeAction>(CodeAction.Generate, "Schutz_CodeErzeugen"),
                          new Choice<CodeAction>(CodeAction.Own, "Schutz_CodeSelbst") });
            lblCode.Text = T("Schutz_NeuerCode");
            txtCode.AccessibleName = T("Neu_EigenerCode_Name");
            chkShow.Text = T("Code_AnzeigenKurz");
            lblRepeat.Text = T("Schutz_Wiederholen");
            txtRepeat.AccessibleName = T("Neu_Wiederholen_Name");
            lblCodeHint.Text = F("Hinweis_Code", Passwords.MinLength);
            txtCode.AccessibleDescription = lblCodeHint.Text;
            lblCardAction.Text = T("Schutz_Karte");
            cmbCardAction.AccessibleName = T("Schutz_Karte_Name");
            Fill(cmbCardAction, HasCard
                ? new[] { new Choice<CardAction>(CardAction.Keep, "Schutz_Behalten"), new Choice<CardAction>(CardAction.Add, "Schutz_KarteWeitere"),
                          new Choice<CardAction>(CardAction.Replace, "Schutz_KarteErsetzen"), new Choice<CardAction>(CardAction.Remove, "Schutz_Entfernen") }
                : new[] { new Choice<CardAction>(CardAction.Keep, "Schutz_KeineKarte"), new Choice<CardAction>(CardAction.Add, "Schutz_KarteHinzufuegen") });
            lblCard.Text = T("Schutz_Zertifikat");
            cmbCard.AccessibleName = T("Smartcard_Zertifikat_Name");
            cardCount = SmartCardChoices.Fill(cmbCard, SmartCardChoices.Selected(cmbCard));
            lblCardHint.Text = T(cardCount == 0 ? "Hinweis_KeineSmartcard" : "Hinweis_Smartcard");
            cmbCard.AccessibleDescription = lblCardHint.Text;
            btnCancel.Text = T("Knopf_AbbrechenDialog");
            btnApply.Text = T("Knopf_Uebernehmen");
            AlignLabels(lblCodeAction, lblCode, lblRepeat, lblCardAction, lblCard);
            UpdateUi();
        }

        /// <summary>Füllt eine Auswahl neu und behält die bisherige Wahl (Sprachwechsel).</summary>
        private static void Fill<TAction>(ComboBox box, Choice<TAction>[] choices)
        {
            int index = Math.Max(0, box.SelectedIndex);
            box.Items.Clear();
            box.Items.AddRange(choices.Cast<object>().ToArray());
            box.SelectedIndex = Math.Min(index, choices.Length - 1);
        }

        private CodeAction SelectedCode => (cmbCodeAction.SelectedItem as Choice<CodeAction>)?.Action ?? CodeAction.Keep;
        private CardAction SelectedCard => (cmbCardAction.SelectedItem as Choice<CardAction>)?.Action ?? CardAction.Keep;

        private void BuildUi()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AcceptButton = btnApply;
            CancelButton = btnCancel;

            lblIntro.MaximumSize = new Size(S(720), 0);
            lblNote.MaximumSize = new Size(S(600), 0);
            lblCardHint.MaximumSize = new Size(S(600), 0);
            cmbCodeAction.Width = S(300);
            cmbCardAction.Width = S(300);
            cmbCard.Width = S(480);
            txtCode.Width = S(300);
            txtRepeat.Width = S(300);

            CardTable card = NewSettingsCard(
                SettingsRow(1, lblCodeAction, cmbCodeAction),
                SettingsRow(2, lblCode, txtCode, chkShow),
                SettingsRow(2, lblRepeat, txtRepeat, lblCodeHint),
                SettingsRow(1, lblCardAction, cmbCardAction),
                SettingsRow(1, lblCard, cmbCard),
                SettingsRow(1, new Label(), lblCardHint),
                SettingsRow(1, new Label(), lblNote));
            card.Margin = new Padding(0, S(12), 0, S(14));

            PrepareButton(btnCancel);
            btnCancel.Anchor = AnchorStyles.Right;
            btnCancel.Margin = new Padding(0, 0, S(10), 0);
            PrepareButton(btnApply, primary: true);
            btnApply.Anchor = AnchorStyles.Right;
            btnApply.Margin = Padding.Empty;
            TableLayoutPanel buttons = NewRow(3, 0);
            buttons.Controls.Add(new Label { AutoSize = true, Margin = Padding.Empty }, 0, 0);
            buttons.Controls.Add(btnCancel, 1, 0);
            buttons.Controls.Add(btnApply, 2, 0);

            var root = new TableLayoutPanel
            {
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 3,
                Padding = new Padding(S(20), S(16), S(20), S(16)), Dock = DockStyle.Fill,
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.Controls.Add(lblIntro, 0, 0);
            root.Controls.Add(card, 0, 1);
            root.Controls.Add(buttons, 0, 2);
            card.TabIndex = 0;
            buttons.TabIndex = 1;
            Controls.Add(root);

            ClientSize = new Size(S(820), S(480));
            ActiveControl = cmbCodeAction;
            Shown += (s, e) => ClientSize = new Size(Math.Max(ClientSize.Width, root.PreferredSize.Width), root.PreferredSize.Height);
        }

        private void UpdateUi()
        {
            bool own = SelectedCode == CodeAction.Own;
            lblCode.Enabled = txtCode.Enabled = chkShow.Enabled = lblRepeat.Enabled = txtRepeat.Enabled = own;
            bool needCard = SelectedCard == CardAction.Add || SelectedCard == CardAction.Replace;
            lblCard.Enabled = cmbCard.Enabled = needCard && cardCount > 0;

            bool codeAfter = SelectedCode == CodeAction.Generate || SelectedCode == CodeAction.Own || (HasCode && SelectedCode != CodeAction.Remove);
            bool cardAfter = needCard || (HasCard && SelectedCard != CardAction.Remove);
            string note = !codeAfter && !cardAfter ? T("Fehler_SchutzLeer")
                        : codeAfter && cardAfter ? T("Hinweis_SchutzBeides")
                        : cardAfter ? T("Hinweis_SchutzNurKarte") : "";
            if (needCard && !BitLocker.SelfSignedCertificatesAllowed) note = (note + " " + T("Hinweis_Richtlinie")).Trim();
            lblNote.Text = note;
            lblNote.Visible = note.Length > 0;
            btnApply.Enabled = codeAfter || cardAfter;
        }

        private void Confirm()
        {
            CodeAction code = SelectedCode;
            CardAction cardAction = SelectedCard;
            var c = new ProtectionChange
            {
                SetCode = code == CodeAction.Generate || code == CodeAction.Own,
                PassphraseGenerated = code == CodeAction.Generate,
                RemoveCode = code == CodeAction.Remove,
                RemoveCertificates = cardAction == CardAction.Remove,
                ReplaceCertificates = cardAction == CardAction.Replace,
            };
            if (cardAction == CardAction.Add || cardAction == CardAction.Replace)
            {
                c.AddCertificate = SmartCardChoices.Selected(cmbCard);
                if (c.AddCertificate == null)
                {
                    MessageBox.Show(this, T(cardCount == 0 ? "Hinweis_KeineSmartcard" : "Pruefung_KeineSmartcard"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    cmbCardAction.Focus();
                    return;
                }
            }
            if (code == CodeAction.Own)
            {
                string problem = Passwords.Validate(txtCode.Text, txtRepeat.Text);
                if (problem != null)
                {
                    MessageBox.Show(this, F(problem, Passwords.MinLength, Passwords.MaxLength), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtCode.Focus();
                    return;
                }
                c.Passphrase = txtCode.Text;
            }
            if (code == CodeAction.Generate) c.Passphrase = Passwords.Generate();
            if (code == CodeAction.Keep && cardAction == CardAction.Keep) { DialogResult = DialogResult.Cancel; return; }

            // Entfernen ist nicht rückgängig zu machen: Wiederherstellungsschlüssel bereithalten
            if ((c.RemoveCode || c.RemoveCertificates || c.ReplaceCertificates) &&
                MessageBox.Show(this, T("Frage_SchutzEntfernen"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            txtCode.Text = txtRepeat.Text = "";
            Change = c;
            DialogResult = DialogResult.OK;
        }
    }
}
