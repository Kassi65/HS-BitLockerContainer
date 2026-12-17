using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using HubeSoft.Design;
using static HubeSoft.BitLockerContainer.Texte;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>Fragt Zugangscode oder Wiederherstellungsschlüssel zum Entsperren ab.</summary>
    internal sealed class UnlockDialog : ThemedForm
    {
        // Tastenkürzel (je Sprache eindeutig):
        //   de: Z W E A H S · en: A R I H E U · es: C R E M L D · fr: C R S H N D

        private readonly string containerPath;
        private readonly string message;
        private readonly Label lblIntro = new Label { AutoSize = true, UseMnemonic = false };
        private readonly Label lblError = new Label { AutoSize = true, UseMnemonic = false };
        private readonly Label lblWith = new Label { UseMnemonic = false };
        private readonly RadioButton rbCode = new RadioButton { AutoSize = true, Checked = true };
        private readonly RadioButton rbKey = new RadioButton { AutoSize = true };
        private readonly Label lblInput = new Label();
        private readonly TextBox txtInput = new TextBox { BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true, MaxLength = Passwords.MaxLength };
        private readonly CheckBox chkShow = new CheckBox { AutoSize = true };
        private readonly HintLabel lblHint = new HintLabel { AutoSize = true };
        private readonly Button btnCancel = new Button { DialogResult = DialogResult.Cancel };
        private readonly Button btnUnlock = new Button();

        public UnlockDialog(ThemeMode mode, string containerPath, string message)
        {
            this.containerPath = containerPath;
            this.message = message;
            InitThemeMode(mode);
            BuildUi();
            ApplyTexts();
            rbKey.CheckedChanged += (s, e) => { ApplyTexts(); txtInput.Focus(); };
            chkShow.CheckedChanged += (s, e) => txtInput.UseSystemPasswordChar = !chkShow.Checked;
            btnUnlock.Click += (s, e) => Confirm();
        }

        /// <summary>Eingabe: Zugangscode bzw. normalisierter Wiederherstellungsschlüssel.</summary>
        public string Secret { get; private set; }

        public bool IsRecoveryKey => rbKey.Checked;

        protected override void ApplyTexts()
        {
            base.ApplyTexts();
            Text = T("Entsperren_Titel");
            lblIntro.Text = F("Entsperren_Text", Path.GetFileName(containerPath));
            lblError.Text = message ?? "";
            lblError.Visible = !string.IsNullOrEmpty(message);
            lblWith.Text = T("Entsperren_Mit");
            rbCode.Text = T("Entsperren_Code");
            rbKey.Text = T("Entsperren_Schluessel");
            lblInput.Text = T("Entsperren_Eingabe");
            txtInput.AccessibleName = T(rbKey.Checked ? "Entsperren_Schluessel_Name" : "Entsperren_Code_Name");
            lblHint.Text = T(rbKey.Checked ? "Hinweis_Schluesselformat" : "Hinweis_CodeEingabe");
            txtInput.AccessibleDescription = lblHint.Text;
            chkShow.Text = T("Code_AnzeigenKurz");
            btnCancel.Text = T("Knopf_AbbrechenDialog");
            btnUnlock.Text = T("Knopf_Entsperren");
            AlignLabels(lblWith, lblInput, new Label());
        }

        protected override void OnApplyTheme(Palette p)
        {
            lblError.ForeColor = p.StatusColor(StatusKind.Error);
        }

        private void BuildUi()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AcceptButton = btnUnlock;
            CancelButton = btnCancel;

            lblIntro.MaximumSize = new Size(S(620), 0);
            lblError.MaximumSize = new Size(S(620), 0);
            lblError.Margin = new Padding(0, S(8), 0, 0);
            txtInput.Width = S(460);

            CardTable card = NewSettingsCard(
                SettingsRow(3, lblWith, rbCode, rbKey),
                SettingsRow(2, lblInput, txtInput, chkShow),
                SettingsRow(1, new Label(), lblHint));
            card.Margin = new Padding(0, S(12), 0, S(14));

            PrepareButton(btnCancel);
            btnCancel.Anchor = AnchorStyles.Right;
            btnCancel.Margin = new Padding(0, 0, S(10), 0);
            PrepareButton(btnUnlock, primary: true);
            btnUnlock.Anchor = AnchorStyles.Right;
            btnUnlock.Margin = Padding.Empty;
            TableLayoutPanel buttons = NewRow(3, 0);
            buttons.Controls.Add(new Label { AutoSize = true, Margin = Padding.Empty }, 0, 0);
            buttons.Controls.Add(btnCancel, 1, 0);
            buttons.Controls.Add(btnUnlock, 2, 0);

            var root = new TableLayoutPanel
            {
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 4,
                Padding = new Padding(S(20), S(16), S(20), S(16)), Dock = DockStyle.Fill,
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.Controls.Add(lblIntro, 0, 0);
            root.Controls.Add(lblError, 0, 1);
            root.Controls.Add(card, 0, 2);
            root.Controls.Add(buttons, 0, 3);
            card.TabIndex = 0;
            buttons.TabIndex = 1;
            Controls.Add(root);

            ClientSize = new Size(S(760), S(320));
            // Eingabefeld als aktives Element: bekommt den Fokus auch dann, wenn der Dialog erst später aktiv wird
            // (beim Anhängen meldet sich Windows teils mit einem eigenen BitLocker-Hinweis und nimmt den Vordergrund)
            ActiveControl = txtInput;
            Shown += (s, e) =>
            {
                ClientSize = new Size(Math.Max(ClientSize.Width, root.PreferredSize.Width), root.PreferredSize.Height);
                Activate();
                ActiveControl = txtInput;
                txtInput.Select();
                if (lblError.Visible) Ui.Announce(lblError, lblError.Text);
            };
        }

        private void Confirm()
        {
            string input = txtInput.Text;
            if (rbKey.Checked)
            {
                string key = Passwords.NormalizeRecoveryKey(input);
                if (key == null)
                {
                    MessageBox.Show(this, T("Pruefung_SchluesselFormat"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtInput.Focus();
                    return;
                }
                Secret = key;
            }
            else
            {
                if (string.IsNullOrEmpty(input))
                {
                    MessageBox.Show(this, T("Pruefung_CodeLeerEingabe"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtInput.Focus();
                    return;
                }
                Secret = input;
            }
            txtInput.Text = "";
            DialogResult = DialogResult.OK;
        }
    }
}
