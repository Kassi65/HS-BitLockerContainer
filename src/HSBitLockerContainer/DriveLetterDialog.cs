using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using HubeSoft.Design;
using static HubeSoft.BitLockerContainer.Texte;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>Auswahlliste „automatisch“ + freie Laufwerksbuchstaben (Erstellen und „Laufwerksbuchstabe …“).</summary>
    internal static class LetterChoices
    {
        private sealed class Choice
        {
            public char? Letter;
            public string Text;
            public override string ToString() => Text;
        }

        /// <summary>
        /// Füllt <paramref name="box"/> mit „automatisch“ und den freien Buchstaben D: bis Z:. Ein belegter
        /// <paramref name="current"/> bleibt mit dem Zusatz „(belegt)“ wählbar, damit die Auswahl nicht still wechselt.
        /// </summary>
        public static void Fill(ComboBox box, char? current)
        {
            HashSet<char> used = DriveLetters.Used();
            box.BeginUpdate();
            box.Items.Clear();
            box.Items.Add(new Choice { Letter = null, Text = T("Buchstabe_Automatisch") });
            foreach (char c in DriveLetters.All)
            {
                bool free = !used.Contains(c);
                if (free || c == current)
                    box.Items.Add(new Choice { Letter = c, Text = free ? DriveLetters.Display(c) : F("Buchstabe_BelegtKurz", DriveLetters.Display(c)) });
            }
            box.SelectedIndex = Math.Max(0, box.Items.Cast<Choice>().ToList().FindIndex(x => x.Letter == current));
            box.EndUpdate();
        }

        public static char? Selected(ComboBox box) => (box.SelectedItem as Choice)?.Letter;
    }

    /// <summary>Gemerkten Laufwerksbuchstaben eines (geschlossenen) Containers ändern.</summary>
    internal sealed class DriveLetterDialog : ThemedForm
    {
        // Tastenkürzel (je Sprache eindeutig):
        //   de: L H B · en: I A P · es: A L P · fr: L N P

        private readonly string containerPath;
        private readonly Label lblIntro = new Label { AutoSize = true, UseMnemonic = false };
        private readonly Label lblLetter = new Label();
        private readonly ComboBox cmbLetter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Button btnCancel = new Button { DialogResult = DialogResult.Cancel };
        private readonly Button btnApply = new Button { DialogResult = DialogResult.OK };

        public DriveLetterDialog(ThemeMode mode, string containerPath, char? current)
        {
            this.containerPath = containerPath;
            InitThemeMode(mode);
            BuildUi();
            ApplyTexts();
            LetterChoices.Fill(cmbLetter, current);
            btnApply.Click += (s, e) => Letter = LetterChoices.Selected(cmbLetter);
        }

        /// <summary>Gewählter Buchstabe nach „Übernehmen“; null = automatisch.</summary>
        public char? Letter { get; private set; }

        protected override void ApplyTexts()
        {
            base.ApplyTexts();
            Text = T("Buchstabe_Titel");
            lblIntro.Text = F("Buchstabe_Text", Path.GetFileName(containerPath));
            lblLetter.Text = T("Neu_Buchstabe");
            cmbLetter.AccessibleName = T("Neu_Buchstabe_Name");
            cmbLetter.AccessibleDescription = lblIntro.Text;
            if (cmbLetter.Items.Count > 0) LetterChoices.Fill(cmbLetter, LetterChoices.Selected(cmbLetter));
            btnCancel.Text = T("Knopf_AbbrechenDialog");
            btnApply.Text = T("Knopf_Uebernehmen");
            AlignLabels(lblLetter, new Label());
        }

        private void BuildUi()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AcceptButton = btnApply;
            CancelButton = btnCancel;

            lblIntro.MaximumSize = new Size(S(560), 0);
            cmbLetter.Width = S(200);

            CardTable card = NewSettingsCard(SettingsRow(1, lblLetter, cmbLetter));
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

            ClientSize = new Size(S(600), S(240));
            ActiveControl = cmbLetter;
            Shown += (s, e) =>
            {
                ClientSize = new Size(Math.Max(ClientSize.Width, root.PreferredSize.Width), root.PreferredSize.Height);
                cmbLetter.Select();
            };
        }
    }
}
