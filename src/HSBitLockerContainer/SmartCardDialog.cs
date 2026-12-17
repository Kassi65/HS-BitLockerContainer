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
    /// „Smartcard hinzufügen“ für einen geöffneten Container: Zertifikat wählen, auf Wunsch den Zugangscode entfernen.
    /// </summary>
    internal sealed class SmartCardDialog : ThemedForm
    {
        // Tastenkürzel (je Sprache eindeutig):
        //   de: Z A E H F · en: C O R A D · es: C A E L D · fr: C R S N A

        private readonly string containerPath;
        private readonly Label lblIntro = new Label { AutoSize = true, UseMnemonic = false };
        private readonly Label lblCard = new Label();
        private readonly ComboBox cmbCard = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly HintLabel lblCardHint = new HintLabel { AutoSize = true, UseMnemonic = false };
        private readonly CheckBox chkRemoveOld = new CheckBox { AutoSize = true };
        private readonly HintLabel lblRemoveOldHint = new HintLabel { AutoSize = true, UseMnemonic = false };
        private readonly CheckBox chkRemove = new CheckBox { AutoSize = true };
        private readonly HintLabel lblRemoveHint = new HintLabel { AutoSize = true, UseMnemonic = false };
        private readonly Button btnCancel = new Button { DialogResult = DialogResult.Cancel };
        private readonly Button btnAdd = new Button();

        public SmartCardDialog(ThemeMode mode, string containerPath)
        {
            this.containerPath = containerPath;
            InitThemeMode(mode);
            BuildUi();
            ApplyTexts();
            btnAdd.Click += (s, e) => Confirm();
        }

        /// <summary>Gewähltes Zertifikat (Fingerabdruck).</summary>
        public string Thumbprint { get; private set; }

        /// <summary>Zugangscode danach entfernen.</summary>
        public bool RemovePassword => chkRemove.Checked;

        /// <summary>Andere (alte) Smartcard-Zertifikate danach entfernen – Erneuern eines Zertifikats.</summary>
        public bool RemoveOldCertificates => chkRemoveOld.Checked;

        protected override void ApplyTexts()
        {
            base.ApplyTexts();
            Text = T("Smartcard_Titel");
            lblIntro.Text = F("Smartcard_Text", Path.GetFileName(containerPath));
            lblCard.Text = T("Smartcard_Zertifikat");
            cmbCard.AccessibleName = T("Smartcard_Zertifikat_Name");
            int count = SmartCardChoices.Fill(cmbCard, SmartCardChoices.Selected(cmbCard));
            lblCardHint.Text = T(count == 0 ? "Hinweis_KeineSmartcard" : "Hinweis_Smartcard");
            cmbCard.AccessibleDescription = lblCardHint.Text;
            chkRemoveOld.Text = T("Smartcard_AlteEntfernen");
            lblRemoveOldHint.Text = T("Hinweis_AlteEntfernen");
            chkRemoveOld.AccessibleDescription = lblRemoveOldHint.Text;
            chkRemove.Text = T("Smartcard_CodeEntfernen");
            lblRemoveHint.Text = T("Hinweis_CodeEntfernen");
            chkRemove.AccessibleDescription = lblRemoveHint.Text;
            btnCancel.Text = T("Knopf_AbbrechenDialog");
            btnAdd.Text = T("Knopf_SmartcardHinzufuegen");
            btnAdd.Enabled = count > 0;
            AlignLabels(lblCard, new Label());
        }

        private void BuildUi()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AcceptButton = btnAdd;
            CancelButton = btnCancel;

            lblIntro.MaximumSize = new Size(S(680), 0);
            lblCardHint.MaximumSize = new Size(S(560), 0);
            lblRemoveHint.MaximumSize = new Size(S(560), 0);
            lblRemoveOldHint.MaximumSize = new Size(S(560), 0);
            cmbCard.Width = S(520);

            CardTable card = NewSettingsCard(
                SettingsRow(1, lblCard, cmbCard),
                SettingsRow(1, new Label(), lblCardHint),
                SettingsRow(1, new Label(), chkRemoveOld),
                SettingsRow(1, new Label(), lblRemoveOldHint),
                SettingsRow(1, new Label(), chkRemove),
                SettingsRow(1, new Label(), lblRemoveHint));
            card.Margin = new Padding(0, S(12), 0, S(14));

            PrepareButton(btnCancel);
            btnCancel.Anchor = AnchorStyles.Right;
            btnCancel.Margin = new Padding(0, 0, S(10), 0);
            PrepareButton(btnAdd, primary: true);
            btnAdd.Anchor = AnchorStyles.Right;
            btnAdd.Margin = Padding.Empty;
            TableLayoutPanel buttons = NewRow(3, 0);
            buttons.Controls.Add(new Label { AutoSize = true, Margin = Padding.Empty }, 0, 0);
            buttons.Controls.Add(btnCancel, 1, 0);
            buttons.Controls.Add(btnAdd, 2, 0);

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

            ClientSize = new Size(S(760), S(320));
            ActiveControl = cmbCard;
            Shown += (s, e) => ClientSize = new Size(Math.Max(ClientSize.Width, root.PreferredSize.Width), root.PreferredSize.Height);
        }

        private void Confirm()
        {
            string thumbprint = SmartCardChoices.Selected(cmbCard);
            if (thumbprint == null)
            {
                MessageBox.Show(this, T("Pruefung_KeineSmartcard"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (chkRemove.Checked &&
                MessageBox.Show(this, T("Frage_CodeEntfernen"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            Thumbprint = thumbprint;
            DialogResult = DialogResult.OK;
        }
    }
}
