using System;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using HubeSoft.Design;
using static HubeSoft.BitLockerContainer.Texte;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>
    /// Zeigt nach dem Erstellen Wiederherstellungsschlüssel und (erzeugten) Zugangscode. Kopieren, Speichern
    /// und Drucken; geschlossen wird erst nach der Bestätigung, dass der Schlüssel gesichert ist.
    /// </summary>
    internal sealed class KeyResultDialog : ThemedForm
    {
        // Tastenkürzel (je Sprache eindeutig):
        //   de: W Z A K S D I F · en: R C I Y S P K D · es: R C I O G P H L · fr: R C I O E P M T

        private readonly CreateResult result;
        private readonly Label lblIntro = new Label { AutoSize = true, UseMnemonic = false };
        private readonly Label lblContainer = new Label { UseMnemonic = false };
        private readonly HintLabel lblContainerValue = new HintLabel { AutoSize = true, UseMnemonic = false };
        private readonly Label lblKey = new Label();
        private readonly TextBox txtKey = new TextBox { ReadOnly = true, BorderStyle = BorderStyle.FixedSingle };
        private readonly Label lblKeyId = new Label { UseMnemonic = false };
        private readonly HintLabel lblKeyIdValue = new HintLabel { AutoSize = true, UseMnemonic = false };
        private readonly Label lblCode = new Label();
        private readonly TextBox txtCode = new TextBox { ReadOnly = true, BorderStyle = BorderStyle.FixedSingle };
        private readonly HintLabel lblCodeHint = new HintLabel { AutoSize = true };
        private readonly CheckBox chkInclude = new CheckBox { AutoSize = true };
        private readonly Button btnCopy = new Button();
        private readonly Button btnSave = new Button();
        private readonly Button btnPrint = new Button();
        private readonly CheckBox chkSaved = new CheckBox { AutoSize = true };
        private readonly Button btnDone = new Button();

        public KeyResultDialog(ThemeMode mode, CreateResult result)
        {
            this.result = result;
            InitThemeMode(mode);
            BuildUi();
            ApplyTexts();
            btnCopy.Click += (s, e) => Copy();
            btnSave.Click += (s, e) => Save();
            btnPrint.Click += (s, e) => Print();
            chkSaved.CheckedChanged += (s, e) => btnDone.Enabled = chkSaved.Checked;
            btnDone.Click += (s, e) => { DialogResult = DialogResult.OK; };
            FormClosing += (s, e) =>
            {
                if (chkSaved.Checked || e.CloseReason != CloseReason.UserClosing) return;
                if (MessageBox.Show(this, T("Frage_SchluesselNichtGesichert"), Text, MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    e.Cancel = true;
            };
        }

        protected override void ApplyTexts()
        {
            base.ApplyTexts();
            Text = T(result.Changed ? "Ergebnis_TitelGeaendert" : "Ergebnis_Titel");
            lblIntro.Text = result.Changed ? F("Ergebnis_TextGeaendert", result.Drive ?? "–") : result.Encrypted ? F(string.IsNullOrEmpty(result.Passphrase) ? "Ergebnis_TextKarte" : "Ergebnis_Text", result.Drive ?? "–") : F("Ergebnis_TextOhne", result.Drive ?? "–");
            lblContainer.Text = T("Ergebnis_Container");
            lblContainerValue.Text = result.Path;
            lblKey.Text = T("Ergebnis_Schluessel");
            txtKey.AccessibleName = T("Ergebnis_Schluessel_Name");
            lblKeyId.Text = T("Ergebnis_Kennung");
            lblKeyIdValue.Text = result.RecoveryKeyId ?? "–";
            lblCode.Text = T("Ergebnis_Code");
            txtCode.AccessibleName = T("Ergebnis_Code_Name");
            lblCodeHint.Text = T(string.IsNullOrEmpty(result.Passphrase) ? "Ergebnis_KeinCode"
                : result.PassphraseGenerated ? "Ergebnis_CodeErzeugt" : "Ergebnis_CodeEigen");
            txtCode.AccessibleDescription = lblCodeHint.Text;
            chkInclude.Text = T("Ergebnis_CodeAufnehmen");
            chkInclude.AccessibleDescription = T("Ergebnis_CodeAufnehmen_Info");
            btnCopy.Text = T("Knopf_KopierenSchluessel");
            btnSave.Text = T("Knopf_Speichern");
            btnPrint.Text = T("Knopf_Drucken");
            chkSaved.Text = T("Ergebnis_Gesichert");
            btnDone.Text = T("Knopf_Fertig");
            AlignLabels(lblContainer, lblKey, lblKeyId, lblCode, new Label());
        }

        private void BuildUi()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            var mono = new Font("Consolas", Font.SizeInPoints + 2f, FontStyle.Regular);   // eindeutige Ziffern und Zeichen (0/O, 1/l)
            txtKey.Font = mono;
            txtCode.Font = mono;
            txtKey.Text = result.RecoveryKey ?? "–";
            // Der selbst gewählte Code wird nicht noch einmal angezeigt
            // ohne Zugangscode (nur Smartcard) bleibt das Feld leer
            txtCode.Text = string.IsNullOrEmpty(result.Passphrase) ? "–" : result.PassphraseGenerated ? result.Passphrase : new string('•', 12);
            txtKey.Width = TextRenderer.MeasureText(new string('0', 58), mono).Width;
            txtCode.Width = TextRenderer.MeasureText(new string('W', 26), mono).Width;
            lblIntro.MaximumSize = new Size(S(760), 0);
            lblContainerValue.MaximumSize = new Size(S(600), 0);

            foreach (Button b in new[] { btnCopy, btnSave, btnPrint }) { PrepareButton(b); b.Margin = new Padding(0, 0, S(8), 0); }
            var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            actions.Controls.AddRange(new Control[] { btnCopy, btnSave, btnPrint });

            CardTable card = NewSettingsCard(
                SettingsRow(1, lblContainer, lblContainerValue),
                SettingsRow(1, lblKey, txtKey),
                SettingsRow(1, lblKeyId, lblKeyIdValue),
                SettingsRow(2, lblCode, txtCode, lblCodeHint),
                SettingsRow(1, new Label(), chkInclude),
                SettingsRow(1, new Label(), actions));
            card.Margin = new Padding(0, S(12), 0, S(14));
            chkInclude.Enabled = !string.IsNullOrEmpty(result.Passphrase);
            btnCopy.Enabled = btnSave.Enabled = btnPrint.Enabled = result.Encrypted || !string.IsNullOrEmpty(result.Passphrase);

            PrepareButton(btnDone, primary: true);
            btnDone.Enabled = false;
            btnDone.Anchor = AnchorStyles.Right;
            btnDone.Margin = Padding.Empty;
            chkSaved.Anchor = AnchorStyles.Left;
            TableLayoutPanel bottom = NewRow(2, 0);
            bottom.Controls.Add(chkSaved, 0, 0);
            bottom.Controls.Add(btnDone, 1, 0);

            var root = new TableLayoutPanel
            {
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 3,
                Padding = new Padding(S(20), S(16), S(20), S(16)), Dock = DockStyle.Fill,
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.Controls.Add(lblIntro, 0, 0);
            root.Controls.Add(card, 0, 1);
            root.Controls.Add(bottom, 0, 2);
            card.TabIndex = 0;
            bottom.TabIndex = 1;
            Controls.Add(root);

            ClientSize = new Size(S(880), S(520));
            Shown += (s, e) =>
            {
                ClientSize = new Size(Math.Max(ClientSize.Width, root.PreferredSize.Width), root.PreferredSize.Height);
                txtKey.Focus();
                txtKey.SelectAll();
                Ui.Announce(lblIntro, lblIntro.Text);
            };
        }

        private string Document() => KeyDocument.Text(result, chkInclude.Checked);

        private void Copy()
        {
            try
            {
                Clipboard.SetText(Document());
                MessageBox.Show(this, T("Meldung_Kopiert"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException || ex is ThreadStateException)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void Save()
        {
            using (var dlg = new SaveFileDialog
            {
                Title = T("Dialog_SchluesselSpeichern"),
                Filter = T("Filter_Text") + "|*.txt",
                DefaultExt = "txt",
                AddExtension = true,
                FileName = KeyDocument.SuggestedFileName(result.Path),
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            })
            {
                while (true)
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    Finding f = PathRules.CheckKeyFile(dlg.FileName, result.Path, result.Drive);
                    if (f == null) break;
                    if (f.IsError)
                    {
                        MessageBox.Show(this, f.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        continue;
                    }
                    if (MessageBox.Show(this, f.Text + "\n\n" + T("Frage_TrotzdemSpeichern"), Text, MessageBoxButtons.YesNo,
                            MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                        break;
                }
                try
                {
                    File.WriteAllText(dlg.FileName, Document(), new UTF8Encoding(true));
                    MessageBox.Show(this, F("Meldung_Gespeichert", dlg.FileName), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    MessageBox.Show(this, F("Fehler_Speichern", ex.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void Print()
        {
            string[] lines = Document().Replace("\r\n", "\n").Split('\n');
            int next = 0;
            using (var doc = new PrintDocument { DocumentName = T("Schluessel_Titel") })
            using (var dlg = new PrintDialog { Document = doc, UseEXDialog = true, AllowSomePages = false })
            using (var font = new Font("Consolas", 10f))
            {
                doc.BeginPrint += (s, e) => next = 0;
                doc.PrintPage += (s, e) =>
                {
                    float y = e.MarginBounds.Top;
                    float h = font.GetHeight(e.Graphics);
                    var layout = new RectangleF(e.MarginBounds.Left, 0, e.MarginBounds.Width, 0);
                    while (next < lines.Length)
                    {
                        SizeF size = e.Graphics.MeasureString(lines[next].Length == 0 ? " " : lines[next], font, (int)layout.Width);
                        if (y + size.Height > e.MarginBounds.Bottom && y > e.MarginBounds.Top) break;
                        e.Graphics.DrawString(lines[next], font, Brushes.Black, new RectangleF(layout.X, y, layout.Width, size.Height + h));
                        y += Math.Max(size.Height, h);
                        next++;
                    }
                    e.HasMorePages = next < lines.Length;
                };
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { doc.Print(); }
                catch (Exception ex) when (ex is InvalidPrinterException || ex is System.ComponentModel.Win32Exception)
                {
                    MessageBox.Show(this, F("Fehler_Drucken", ex.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
