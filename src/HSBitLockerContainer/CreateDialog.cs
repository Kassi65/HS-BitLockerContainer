using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using HubeSoft.Design;
using static HubeSoft.BitLockerContainer.Texte;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>Dialog „Neuer Container“: Speicherort, Größe, Art, Dateisystem, Verschlüsselung, Zugangscode.</summary>
    internal sealed class CreateDialog : ThemedForm
    {
        // Tastenkürzel (je Sprache eindeutig):
        //   de: S U G M F Y V L E W C O A H R T K
        //   en: L R S D X Y N I G W C P H A E T M
        //   es: U X T N J S F A G P C R M L E O I
        //   fr: A P T D X S C L G O R M H N E I U

        private readonly Label lblPath = new Label();
        private readonly TextBox txtPath = new TextBox { BorderStyle = BorderStyle.FixedSingle };
        private readonly Button btnBrowse = new Button();
        private readonly Label lblSize = new Label();
        private readonly NumericUpDown numSize = new NumericUpDown
        {
            Minimum = PathRules.MinSizeGb, Maximum = PathRules.MaxSizeGb, Value = 10, ThousandsSeparator = true,
        };
        private readonly HintLabel lblSizeHint = new HintLabel { UseMnemonic = false };
        private readonly Label lblKind = new Label();
        private readonly RadioButton rbDynamic = new RadioButton { AutoSize = true, Checked = true };
        private readonly RadioButton rbFixed = new RadioButton { AutoSize = true };
        private readonly Label lblFs = new Label();
        private readonly ComboBox cmbFs = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly HintLabel lblFsHint = new HintLabel();
        private readonly Label lblMethod = new Label();
        private readonly ComboBox cmbMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly HintLabel lblMethodHint = new HintLabel();
        private readonly Label lblLetter = new Label();
        private readonly ComboBox cmbLetter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly HintLabel lblLetterHint = new HintLabel();
        private readonly Label lblProtect = new Label();
        private readonly ComboBox cmbProtect = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Label lblCard = new Label();
        private readonly ComboBox cmbCard = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly HintLabel lblCardHint = new HintLabel { UseMnemonic = false };
        private readonly Label lblCodeMode = new Label();
        private readonly RadioButton rbGenerate = new RadioButton { AutoSize = true, Checked = true };
        private readonly RadioButton rbOwn = new RadioButton { AutoSize = true };
        private readonly Label lblCode = new Label();
        private readonly TextBox txtCode = new TextBox { BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true, MaxLength = Passwords.MaxLength };
        private readonly CheckBox chkShow = new CheckBox { AutoSize = true };
        private readonly Label lblRepeat = new Label();
        private readonly TextBox txtRepeat = new TextBox { BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true, MaxLength = Passwords.MaxLength };
        private readonly HintLabel lblCodeHint = new HintLabel();
        private readonly HintLabel lblNote = new HintLabel { AutoSize = true, UseMnemonic = false };
        private readonly Button btnCancel = new Button { DialogResult = DialogResult.Cancel };
        private readonly Button btnCreate = new Button();

        private int cardCount;

        private static readonly EncryptionMethod[] Methods =
            { EncryptionMethod.XtsAes256, EncryptionMethod.XtsAes128, EncryptionMethod.AesCbc256, EncryptionMethod.AesCbc128 };

        public CreateDialog(ThemeMode mode, string lastFolder, string initialPath = null)
        {
            InitThemeMode(mode);
            BuildUi();
            LetterChoices.Fill(cmbLetter, null);
            ApplyTexts();
            txtPath.Text = initialPath ?? SuggestPath(lastFolder);
            WireEvents();
            UpdateUi();
        }

        /// <summary>Angaben nach „Erstellen“ (DialogResult.OK).</summary>
        public ContainerOptions Options { get; private set; }

        protected override void ApplyTexts()
        {
            base.ApplyTexts();
            Text = T("Neu_Titel");
            lblPath.Text = T("Neu_Speicherort");
            txtPath.AccessibleName = T("Neu_Speicherort_Name");
            btnBrowse.Text = T("Knopf_Durchsuchen");
            btnBrowse.AccessibleName = T("Neu_Durchsuchen_Name");
            lblSize.Text = T("Neu_Groesse");
            numSize.AccessibleName = T("Neu_Groesse_Name");
            if (numSize.Controls.Count > 0) numSize.Controls[0].AccessibleName = T("Name_Zahlpfeile");
            lblKind.Text = T("Neu_Art");
            rbDynamic.Text = T("Art_DynamischLang");
            rbFixed.Text = T("Art_FestLang");
            lblFs.Text = T("Neu_Dateisystem");
            cmbFs.AccessibleName = T("Neu_Dateisystem_Name");
            int fs = Math.Max(0, cmbFs.SelectedIndex);
            cmbFs.Items.Clear();
            cmbFs.Items.AddRange(new object[] { "NTFS", "exFAT" });
            cmbFs.SelectedIndex = fs;
            lblFsHint.Text = T("Hinweis_Dateisystem");
            cmbFs.AccessibleDescription = lblFsHint.Text;
            lblMethod.Text = T("Neu_Verschluesselung");
            cmbMethod.AccessibleName = T("Neu_Verschluesselung_Name");
            int m = Math.Max(0, cmbMethod.SelectedIndex);
            cmbMethod.Items.Clear();
            cmbMethod.Items.AddRange(Methods.Select(x => (object)ContainerOptions.MethodName(x)).ToArray());
            cmbMethod.SelectedIndex = m;
            lblMethodHint.Text = T("Hinweis_Verschluesselung");
            cmbMethod.AccessibleDescription = lblMethodHint.Text;
            lblLetter.Text = T("Neu_Buchstabe");
            cmbLetter.AccessibleName = T("Neu_Buchstabe_Name");
            LetterChoices.Fill(cmbLetter, LetterChoices.Selected(cmbLetter));
            lblLetterHint.Text = T("Hinweis_Buchstabe");
            cmbLetter.AccessibleDescription = lblLetterHint.Text;
            lblProtect.Text = T("Neu_Schutz");
            cmbProtect.AccessibleName = T("Neu_Schutz_Name");
            int pm = Math.Max(0, cmbProtect.SelectedIndex);
            cmbProtect.Items.Clear();
            cmbProtect.Items.AddRange(new object[] { T("Schutz_Code"), T("Schutz_SmartcardCode"), T("Schutz_Smartcard") });
            cmbProtect.SelectedIndex = pm;
            lblCard.Text = T("Neu_Smartcard");
            cmbCard.AccessibleName = T("Smartcard_Zertifikat_Name");
            cardCount = SmartCardChoices.Fill(cmbCard, SmartCardChoices.Selected(cmbCard));
            lblCardHint.Text = T(cardCount == 0 ? "Hinweis_KeineSmartcard" : "Hinweis_Smartcard");
            cmbCard.AccessibleDescription = lblCardHint.Text;
            lblCodeMode.Text = T("Neu_Zugangscode");
            rbGenerate.Text = T("Code_Erzeugen");
            rbOwn.Text = T("Code_Eigen");
            lblCode.Text = T("Neu_EigenerCode");
            txtCode.AccessibleName = T("Neu_EigenerCode_Name");
            chkShow.Text = T("Code_Anzeigen");
            lblRepeat.Text = T("Neu_Wiederholen");
            txtRepeat.AccessibleName = T("Neu_Wiederholen_Name");
            lblCodeHint.Text = F("Hinweis_Code", Passwords.MinLength);
            txtCode.AccessibleDescription = lblCodeHint.Text;
            btnCancel.Text = T("Knopf_AbbrechenDialog");
            btnCreate.Text = T("Knopf_Erstellen");
            AlignLabels(lblPath, lblSize, lblKind, lblFs, lblMethod, lblLetter, lblProtect, lblCard, lblCodeMode, lblCode, lblRepeat);
            UpdateUi();
        }

        private void BuildUi()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AcceptButton = btnCreate;
            CancelButton = btnCancel;

            PrepareButton(btnBrowse);
            txtPath.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            numSize.Width = S(120);
            numSize.TextAlign = HorizontalAlignment.Right;
            cmbFs.Width = S(160);
            cmbMethod.Width = S(160);
            cmbLetter.Width = S(160);
            cmbProtect.Width = S(300);
            cmbCard.Width = S(420);
            lblCardHint.MaximumSize = new Size(S(260), 0);
            txtCode.Width = S(300);
            txtRepeat.Width = S(300);
            lblNote.MaximumSize = new Size(S(680), 0);

            CardTable card = NewSettingsCard(
                SettingsRow(1, lblPath, txtPath, btnBrowse),
                SettingsRow(3, lblSize, numSize, lblSizeHint),
                SettingsRow(3, lblKind, rbDynamic, rbFixed),
                SettingsRow(3, lblFs, cmbFs, lblFsHint),
                SettingsRow(3, lblMethod, cmbMethod, lblMethodHint),
                SettingsRow(3, lblLetter, cmbLetter, lblLetterHint),
                SettingsRow(1, lblProtect, cmbProtect),
                SettingsRow(3, lblCard, cmbCard, lblCardHint),
                SettingsRow(3, lblCodeMode, rbGenerate, rbOwn),
                SettingsRow(3, lblCode, txtCode, chkShow),
                SettingsRow(3, lblRepeat, txtRepeat, lblCodeHint),
                SettingsRow(1, new Label(), lblNote));
            card.Margin = new Padding(0, 0, 0, S(14));

            PrepareButton(btnCancel);
            btnCancel.Anchor = AnchorStyles.Right;
            btnCancel.Margin = new Padding(0, 0, S(10), 0);
            PrepareButton(btnCreate, primary: true);
            btnCreate.Anchor = AnchorStyles.Right;
            btnCreate.Margin = Padding.Empty;
            TableLayoutPanel buttons = NewRow(3, 0);
            buttons.Controls.Add(new Label { AutoSize = true, Margin = Padding.Empty }, 0, 0);
            buttons.Controls.Add(btnCancel, 1, 0);
            buttons.Controls.Add(btnCreate, 2, 0);

            var root = new TableLayoutPanel
            {
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2,
                Padding = new Padding(S(20), S(16), S(20), S(16)), Dock = DockStyle.Fill,
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.Controls.Add(card, 0, 0);
            root.Controls.Add(buttons, 0, 1);
            card.TabIndex = 0;
            buttons.TabIndex = 1;
            Controls.Add(root);

            ClientSize = new Size(S(920), S(600));
            Shown += (s, e) =>
            {
                // Höhe an den Inhalt anpassen (Texte sind je Sprache unterschiedlich lang)
                ClientSize = new Size(ClientSize.Width, root.PreferredSize.Height);
                txtPath.Focus();
                txtPath.SelectionStart = txtPath.Text.Length;
            };
        }

        private void WireEvents()
        {
            btnBrowse.Click += (s, e) => Browse();
            txtPath.TextChanged += (s, e) => UpdateUi();
            numSize.ValueChanged += (s, e) => UpdateUi();
            rbFixed.CheckedChanged += (s, e) => UpdateUi();
            rbOwn.CheckedChanged += (s, e) => UpdateUi();
            cmbFs.SelectedIndexChanged += (s, e) => UpdateUi();
            cmbProtect.SelectedIndexChanged += (s, e) => UpdateUi();
            chkShow.CheckedChanged += (s, e) =>
            {
                txtCode.UseSystemPasswordChar = txtRepeat.UseSystemPasswordChar = !chkShow.Checked;
            };
            btnCreate.Click += (s, e) => Confirm();
        }

        private static string SuggestPath(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string name = T("Vorgabe_Dateiname");
            string path = Path.Combine(folder, name + PathRules.Extension);
            for (int i = 2; File.Exists(path); i++) path = Path.Combine(folder, $"{name} {i}{PathRules.Extension}");
            return path;
        }

        private void Browse()
        {
            using (var dlg = new SaveFileDialog
            {
                Title = T("Dialog_Speicherort"),
                Filter = T("Filter_Vhdx") + "|*.vhdx",
                DefaultExt = "vhdx",
                AddExtension = true,
                OverwritePrompt = false,
            })
            {
                string current = PathRules.NormalizeContainerPath(txtPath.Text);
                if (current != null)
                {
                    string dir = Path.GetDirectoryName(current);
                    if (Directory.Exists(dir)) dlg.InitialDirectory = dir;
                    dlg.FileName = Path.GetFileName(current);
                }
                if (dlg.ShowDialog(this) == DialogResult.OK) txtPath.Text = dlg.FileName;
            }
        }

        private void UpdateUi()
        {
            var protection = (ProtectionMode)Math.Max(0, cmbProtect.SelectedIndex);
            bool withCode = protection != ProtectionMode.SmartCardOnly;
            bool withCard = protection != ProtectionMode.Code;
            lblCard.Enabled = cmbCard.Enabled = withCard && cardCount > 0;
            lblCodeMode.Enabled = rbGenerate.Enabled = rbOwn.Enabled = withCode;
            bool own = withCode && rbOwn.Checked;
            lblCode.Enabled = lblRepeat.Enabled = txtCode.Enabled = txtRepeat.Enabled = chkShow.Enabled = own;

            string path = PathRules.NormalizeContainerPath(txtPath.Text);
            string folder = path == null ? null : Path.GetDirectoryName(path);
            long? free = folder != null && Directory.Exists(folder) ? PathRules.FreeBytes(folder) : null;
            lblSizeHint.Text = free.HasValue ? F("Hinweis_GroesseFrei", Format.Bytes(free.Value)) : T("Hinweis_Groesse");
            numSize.AccessibleDescription = lblSizeHint.Text;

            bool network = path != null && PathRules.IsNetworkPath(path);
            string note = network ? T("Hinweis_NetzwerkDialog") : "";
            if (network && PathRules.IsMappedDrive(path)) note += " " + T("Hinweis_Laufwerksbuchstabe");
            if (rbFixed.Checked) note = (note + " " + T("Hinweis_Fest")).Trim();
            if (withCard)
            {
                note = (note + " " + T(withCode ? "Hinweis_SchutzBeides" : "Hinweis_SchutzNurKarte")).Trim();
                if (!BitLocker.SelfSignedCertificatesAllowed) note += " " + T("Hinweis_Richtlinie");
            }
            lblNote.Text = note;
            lblNote.Visible = note.Length > 0;
        }

        private void Confirm()
        {
            var o = new ContainerOptions
            {
                Path = PathRules.NormalizeContainerPath(txtPath.Text) ?? txtPath.Text,
                SizeGb = (int)numSize.Value,
                FixedSize = rbFixed.Checked,
                FileSystem = cmbFs.SelectedIndex == 1 ? ContainerFileSystem.ExFat : ContainerFileSystem.Ntfs,
                Method = Methods[Math.Max(0, cmbMethod.SelectedIndex)],
                DriveLetter = LetterChoices.Selected(cmbLetter),
                PassphraseGenerated = rbGenerate.Checked,
                Passphrase = rbGenerate.Checked ? null : txtCode.Text,
                Protection = (ProtectionMode)Math.Max(0, cmbProtect.SelectedIndex),
                CertificateThumbprint = SmartCardChoices.Selected(cmbCard),
            };

            if (o.UsesSmartCard && o.CertificateThumbprint == null)
            {
                MessageBox.Show(this, T(cardCount == 0 ? "Hinweis_KeineSmartcard" : "Pruefung_KeineSmartcard"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbProtect.Focus();
                return;
            }
            if (!o.UsesSmartCard) o.CertificateThumbprint = null;
            if (!o.UsesCode) { o.Passphrase = null; o.PassphraseGenerated = false; }

            if (o.UsesCode && rbOwn.Checked)
            {
                string problem = Passwords.Validate(txtCode.Text, txtRepeat.Text);
                if (problem != null)
                {
                    MessageBox.Show(this, F(problem, Passwords.MinLength, Passwords.MaxLength), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtCode.Focus();
                    return;
                }
            }

            var findings = PathRules.CheckCreate(o);
            var errors = findings.Where(f => f.IsError).ToList();
            if (errors.Count > 0)
            {
                MessageBox.Show(this, string.Join("\n\n", errors.Select(f => f.Text)), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPath.Focus();
                return;
            }
            var warnings = findings.Where(f => !f.IsError).ToList();
            if (warnings.Count > 0 &&
                MessageBox.Show(this, string.Join("\n\n", warnings.Select(f => f.Text)) + "\n\n" + T("Frage_TrotzdemErstellen"), Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            if (o.UsesCode && o.PassphraseGenerated) o.Passphrase = Passwords.Generate();
            txtCode.Text = txtRepeat.Text = "";
            Options = o;
            DialogResult = DialogResult.OK;
        }
    }
}
