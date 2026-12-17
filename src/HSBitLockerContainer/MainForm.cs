using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using HubeSoft.Design;
using static HubeSoft.BitLockerContainer.Texte;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>
    /// Hauptfenster: Liste der bekannten Container mit Zustand, Karte mit Hinweisen zu Windows-Edition und
    /// Netzlaufwerken, Aktionsleiste mit „Öffnen“ bzw. „Schließen“ als Hauptknopf.
    /// </summary>
    internal sealed class MainForm : ThemedForm
    {
        // Tastenkürzel (je Sprache eindeutig, stehen in Texte*.resx):
        //   de: D A P X H (Menü) · N Z E (Liste) · B L F/C (Aktionsleiste); Extras: A S L P
        //   en: F A G T H · N X R · L D O/C/E; Tools: R P L F
        //   es: A R I H Y · N X Q · L M B/C/E; Herramientas: A T L R
        //   fr: F A G O D · N X R · T L V/M/E; Outils: A C D J
        // Alle sichtbaren Texte setzt ApplyTexts() – nur so wirkt ein Sprachwechsel sofort.

        /// <summary>Ein Container in der Liste.</summary>
        private sealed class Entry
        {
            public Entry(string path) { Path = path; }
            public string Path { get; }
            public ContainerStatus Status { get; set; }
            public bool Checking { get; set; }

            /// <summary>Gemerkter Laufwerksbuchstabe für das Öffnen; null = automatisch.</summary>
            public char? Letter { get; set; }

            public bool IsOpen => Status?.State == ContainerState.Geoeffnet || Status?.State == ContainerState.Gesperrt;
        }

        // Menü
        private readonly MenuStrip menu = new MenuStrip();
        private readonly ToolStripMenuItem mnuFile = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuNew = new ToolStripMenuItem { ShortcutKeys = Keys.Control | Keys.N };
        private readonly ToolStripMenuItem mnuAdd = new ToolStripMenuItem { ShortcutKeys = Keys.Control | Keys.O };
        private readonly ToolStripMenuItem mnuExit = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuTools = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuRefresh = new ToolStripMenuItem { ShortcutKeys = Keys.F5 };
        private readonly ToolStripMenuItem mnuProtection = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuLastLog = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuLogs = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuHelp = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuReadme = new ToolStripMenuItem { ShortcutKeys = Keys.F1 };
        private readonly ToolStripMenuItem mnuWebsite = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuAbout = new ToolStripMenuItem();
        private ToolStripMenuItem mnuTheme;
        private SprachMenu mnuLanguage;

        // Kopf und Karten
        private readonly HeaderBanner header = new HeaderBanner();
        private readonly CardPanel listCard = new CardPanel();
        private Label lblTitle;
        private readonly Label lblCount = new HintLabel();
        private readonly Button btnNew = new Button();
        private readonly Button btnAdd = new Button();
        private readonly Button btnRemove = new Button();
        private readonly ThemedListView list = new ThemedListView();
        private readonly DropZone dropZone = new DropZone();

        // Karte „Hinweise“
        private readonly Label lblWindows = new Label { UseMnemonic = false };
        private readonly HintLabel lblWindowsValue = new HintLabel { UseMnemonic = false };
        private readonly Label lblNetwork = new Label { UseMnemonic = false };
        private readonly HintLabel lblNetworkValue = new HintLabel { UseMnemonic = false };

        // Aktionsleiste
        private readonly Label lblStatus = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false };
        private readonly HintLabel lblDetail = new HintLabel { AutoSize = false, AutoEllipsis = true, UseMnemonic = false };
        private readonly SlimProgressBar progress = new SlimProgressBar();
        private readonly Button btnLetter = new Button();
        private readonly Button btnDrive = new Button();
        private readonly Button btnMain = new Button();

        private CancellationTokenSource cts;   // != null, solange „Erstellen“ läuft (abbrechbar)
        private bool busy;                     // irgendein Vorgang läuft (Erstellen, Öffnen, Schließen)
        private bool closeWhenDone;
        private bool? canEncrypt;              // null = noch nicht geprüft
        private Func<string> windowsText = () => T("Windows_Pruefe");

        public MainForm(string[] files)
        {
            InitThemeMode(Settings.LoadTheme());
            ThemeModeChanged += (s, e) => Settings.SaveTheme(ThemeMode);
            LanguageChanged += (s, e) => Settings.SaveLanguage(Sprache.Wahl);
            BuildUi();
            WireEvents();
            SetStatus(lblStatus, () => T("Status_Bereit"), announce: false);
            ApplyTexts();

            if (Program.Demo) FillDemo();
            else
            {
                AddContainers(Settings.LoadContainers(), save: false);
                Shown += async (s, e) =>
                {
                    if (files != null && files.Length > 0) AddContainers(files, save: true);
                    await CheckWindowsAsync();
                    await RefreshAllAsync();
                };
            }
        }

        // ------------------------------------------------------------------ Texte

        protected override void ApplyTexts()
        {
            base.ApplyTexts();
            mnuFile.Text = T("Menu_Datei");
            mnuNew.Text = T("Menu_Neu");
            mnuAdd.Text = T("Menu_Hinzufuegen");
            mnuExit.Text = T("Menu_Beenden");
            mnuTheme.Text = T("Menu_Darstellung");
            mnuLanguage.Text = T("Menu_Sprache");
            mnuTools.Text = T("Menu_Extras");
            mnuRefresh.Text = T("Menu_Aktualisieren");
            mnuProtection.Text = T("Menu_Schutz");
            mnuLastLog.Text = T("Menu_LetztesProtokoll");
            mnuLogs.Text = T("Menu_Protokolle");
            mnuHelp.Text = T("Menu_Hilfe");
            mnuReadme.Text = T("Menu_Beschreibung");
            mnuWebsite.Text = T("Menu_Webseite");
            mnuAbout.Text = F("Menu_Ueber", AppInfo.Name);
            menu.AccessibleName = T("Menuezeile");

            header.Subtitle = AppInfo.Description;
            header.Invalidate();

            lblTitle.Text = T("Karte_Container");
            btnNew.Text = T("Knopf_Neu");
            btnAdd.Text = T("Knopf_Hinzufuegen");
            btnRemove.Text = T("Knopf_Entfernen");
            list.Columns[0].Text = T("Spalte_Container");
            list.Columns[1].Text = T("Spalte_Buchstabe");
            list.Columns[2].Text = T("Spalte_Groesse");
            list.Columns[3].Text = T("Spalte_Zustand");
            list.AccessibleName = T("Liste_Name");
            list.AccessibleDescription = T("Liste_Info");
            dropZone.MainText = T("Ablage_Haupt");
            dropZone.SubText = T("Ablage_Unter");
            dropZone.AccessibleName = T("Ablage_Name");
            dropZone.Invalidate();

            lblWindows.Text = T("Feld_Windows");
            lblWindowsValue.Text = windowsText();
            lblNetwork.Text = T("Feld_Netzwerk");
            lblNetworkValue.Text = T("Hinweis_Netzwerk");
            AlignLabels(lblWindows, lblNetwork);

            lblDetail.AccessibleName = T("Name_Aktuell");
            progress.AccessibleName = T("Name_Fortschritt");
            btnDrive.Text = T("Knopf_Laufwerk");
            btnLetter.Text = T("Knopf_Buchstabe");

            foreach (ListViewItem item in list.Items) ShowEntry(item);
            UpdateUi();
        }

        // ------------------------------------------------------------------ Aufbau

        private void BuildUi()
        {
            Text = AppInfo.Name;
            Size = new Size(S(1000), S(720));
            MinimumSize = new Size(S(860), S(600));
            AllowDrop = true;
            Icon appIcon = LoadAppIcon(32);
            if (appIcon != null) Icon = appIcon;

            mnuFile.DropDownItems.AddRange(new ToolStripItem[] { mnuNew, mnuAdd, new ToolStripSeparator(), mnuExit });
            mnuTools.DropDownItems.AddRange(new ToolStripItem[] { mnuRefresh, mnuProtection, new ToolStripSeparator(), mnuLastLog, mnuLogs });
            mnuHelp.DropDownItems.AddRange(new ToolStripItem[] { mnuReadme, mnuWebsite, new ToolStripSeparator(), mnuAbout });
            mnuTheme = CreateThemeMenu();
            mnuLanguage = CreateLanguageMenu();
            menu.Items.AddRange(new ToolStripItem[] { mnuFile, mnuTheme, mnuLanguage, mnuTools, mnuHelp });
            menu.Font = Font;
            menu.Padding = new Padding(S(8), S(2), 0, S(2));
            MainMenuStrip = menu;

            header.Dock = DockStyle.Top;
            header.Height = S(76);
            header.Padding = new Padding(S(20), 0, S(20), 0);
            header.Gap = S(14);
            header.Title = AppInfo.Name;
            header.TitleFont = FontOf(6f, FontStyle.Bold);
            header.SubtitleFont = Font;
            Icon big = LoadAppIcon(S(44));
            if (big != null) header.Logo = big.ToBitmap();
            header.AllowDrop = true;

            BuildListCard();
            lblWindowsValue.AutoSize = true;
            lblNetworkValue.AutoSize = true;
            CardTable infoCard = NewSettingsCard(
                SettingsRow(1, lblWindows, lblWindowsValue),
                SettingsRow(1, lblNetwork, lblNetworkValue));
            TableLayoutPanel actionBar = BuildActionBar();

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Padding = new Padding(S(20), S(16), S(20), S(16));
            listCard.Dock = DockStyle.Fill;
            listCard.Margin = new Padding(0, 0, 0, S(12));
            infoCard.Margin = new Padding(0, 0, 0, S(14));
            actionBar.Dock = DockStyle.Fill;
            actionBar.Margin = Padding.Empty;
            root.Controls.Add(listCard, 0, 0);
            root.Controls.Add(infoCard, 0, 1);
            root.Controls.Add(actionBar, 0, 2);

            Controls.Add(root);
            Controls.Add(header);
            Controls.Add(menu);

            int tab = 0;
            foreach (Control c in new Control[] { root, listCard, infoCard, actionBar })
                c.TabIndex = tab++;
        }

        private void BuildListCard()
        {
            listCard.Radius = S(8);
            listCard.Padding = new Padding(S(16), S(12), S(16), S(16));

            TableLayoutPanel toolbar = NewRow(6, 2);
            toolbar.Dock = DockStyle.Top;
            lblCount.Anchor = AnchorStyles.Left;
            lblCount.Margin = new Padding(0, S(2), 0, 0);
            foreach (Button b in new[] { btnNew, btnAdd, btnRemove })
            {
                PrepareButton(b);
                b.Margin = new Padding(S(8), 0, 0, 0);
            }
            lblTitle = NewCardTitle("");
            toolbar.Controls.Add(lblTitle, 0, 0);
            toolbar.Controls.Add(lblCount, 1, 0);
            toolbar.Controls.Add(new Label { AutoSize = true, Margin = Padding.Empty }, 2, 0);
            toolbar.Controls.Add(btnNew, 3, 0);
            toolbar.Controls.Add(btnAdd, 4, 0);
            toolbar.Controls.Add(btnRemove, 5, 0);
            btnNew.TabIndex = 0;
            btnAdd.TabIndex = 1;
            btnRemove.TabIndex = 2;

            var spacer = new Panel { Dock = DockStyle.Top, Height = S(12) };

            var host = new Panel { Dock = DockStyle.Fill };
            list.Dock = DockStyle.Fill;
            list.AllowDrop = true;
            list.MultiSelect = false;
            list.SetRowHeight(34);
            list.Columns.Add("", S(330));
            list.Columns.Add("", S(120));
            list.Columns.Add("", S(160));
            list.Columns.Add("", S(220));
            list.PathColumn = 0;
            list.SubtleColumns = new[] { 2 };
            list.StatusColumn = 3;
            list.StatusOf = item => KindOf((Entry)item.Tag);

            dropZone.Dock = DockStyle.Fill;
            dropZone.AllowDrop = true;
            dropZone.Radius = S(8);
            dropZone.MainFont = FontOf(3f);

            host.Controls.Add(list);
            host.Controls.Add(dropZone);
            host.TabIndex = 3;
            listCard.Controls.Add(host);
            listCard.Controls.Add(spacer);
            listCard.Controls.Add(toolbar);
        }

        private TableLayoutPanel BuildActionBar()
        {
            var bar = new TableLayoutPanel { AutoSize = true, ColumnCount = 4, RowCount = 3 };
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            for (int i = 0; i < 3; i++) bar.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            int lineH = TextRenderer.MeasureText("Ag", Font).Height;
            lblStatus.Height = lineH + S(2);
            lblStatus.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            lblStatus.Margin = new Padding(S(2), 0, S(24), S(2));
            lblDetail.Height = lineH + S(2);
            lblDetail.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            lblDetail.Margin = new Padding(S(2), 0, S(24), S(6));
            progress.Height = S(8);
            progress.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            progress.Margin = new Padding(S(2), 0, S(24), 0);
            progress.Maximum = 1000;

            PrepareButton(btnLetter);
            btnLetter.Anchor = AnchorStyles.Right;
            btnLetter.Margin = new Padding(0, 0, S(10), 0);
            PrepareButton(btnDrive);
            btnDrive.Anchor = AnchorStyles.Right;
            btnDrive.Margin = new Padding(0, 0, S(10), 0);
            PrepareButton(btnMain, primary: true);
            btnMain.Anchor = AnchorStyles.Right;
            btnMain.Margin = Padding.Empty;

            bar.Controls.Add(lblStatus, 0, 0);
            bar.Controls.Add(lblDetail, 0, 1);
            bar.Controls.Add(progress, 0, 2);
            bar.Controls.Add(btnLetter, 1, 0);
            bar.Controls.Add(btnDrive, 2, 0);
            bar.Controls.Add(btnMain, 3, 0);
            bar.SetRowSpan(btnLetter, 3);
            bar.SetRowSpan(btnDrive, 3);
            bar.SetRowSpan(btnMain, 3);
            return bar;
        }

        private static Icon LoadAppIcon(int size)
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                    return s == null ? null : new Icon(s, size, size);
            }
            catch { return null; }
        }

        private void WireEvents()
        {
            foreach (Control c in new Control[] { this, list, dropZone, header })
            {
                c.DragEnter += (s, e) =>
                {
                    bool ok = !busy && e.Data.GetDataPresent(DataFormats.FileDrop);
                    e.Effect = ok ? DragDropEffects.Copy : DragDropEffects.None;
                    dropZone.IsDragTarget = ok && s == dropZone;
                };
                c.DragDrop += async (s, e) =>
                {
                    dropZone.IsDragTarget = false;
                    if (busy || !(e.Data.GetData(DataFormats.FileDrop) is string[] paths)) return;
                    AddContainers(paths, save: true);
                    await RefreshAllAsync();
                };
            }
            dropZone.DragLeave += (s, e) => dropZone.IsDragTarget = false;
            dropZone.Activated += (s, e) => ChooseContainers();

            list.ItemSelectionChanged += (s, e) => UpdateUi();
            list.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete) RemoveSelected();
                else if (e.KeyCode == Keys.Enter) { e.Handled = true; MainAction(); }
            };
            list.DoubleClick += (s, e) =>
            {
                Entry entry = Selected;
                if (entry == null) return;
                if (entry.Status?.State == ContainerState.Geoeffnet && entry.Status.Drive != null) ShowDrive(entry);
                else MainAction();
            };

            btnNew.Click += (s, e) => CreateContainer();
            btnAdd.Click += (s, e) => ChooseContainers();
            btnRemove.Click += (s, e) => RemoveSelected();
            btnLetter.Click += (s, e) => ChangeLetter();
            btnDrive.Click += (s, e) => ShowDrive(Selected);
            btnMain.Click += (s, e) => MainAction();

            mnuNew.Click += (s, e) => CreateContainer();
            mnuAdd.Click += (s, e) => ChooseContainers();
            mnuExit.Click += (s, e) => Close();
            mnuRefresh.Click += async (s, e) => await RefreshAllAsync();
            mnuLastLog.Click += (s, e) => OpenLastLog();
            mnuProtection.Click += async (s, e) => await ChangeProtectionAsync();
            mnuLogs.Click += (s, e) => OpenPath(AppInfo.LogFolder, createFolder: true);
            mnuReadme.Click += (s, e) => OpenPath(AppInfo.ReadmeUrl);
            mnuWebsite.Click += (s, e) => OpenPath(AppInfo.Website);
            mnuAbout.Click += (s, e) => ShowAbout();

            FormClosing += OnFormClosing;
        }

        // ------------------------------------------------------------------ Liste

        private Entry Selected => list.SelectedItems.Count > 0 ? (Entry)list.SelectedItems[0].Tag : null;

        private ListViewItem ItemOf(string path) =>
            list.Items.Cast<ListViewItem>().FirstOrDefault(i => string.Equals(((Entry)i.Tag).Path, path, StringComparison.OrdinalIgnoreCase));

        private void ChooseContainers()
        {
            if (busy) return;
            using (var dlg = new OpenFileDialog
            {
                Title = T("Dialog_Hinzufuegen"),
                Filter = T("Filter_Vhd") + "|*.vhdx;*.vhd",
                Multiselect = true,
                InitialDirectory = Settings.LoadLastFolder() ?? "",
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                Settings.SaveLastFolder(Path.GetDirectoryName(dlg.FileNames[0]));
                AddContainers(dlg.FileNames, save: true);
            }
            _ = RefreshAllAsync();
        }

        private void AddContainers(IEnumerable<string> paths, bool save) =>
            AddContainers(paths.Select(p => (p, (char?)null)), save);

        /// <summary>Container in die Liste aufnehmen; ein angegebener Buchstabe ersetzt den gemerkten.</summary>
        private void AddContainers(IEnumerable<(string Path, char? Letter)> entries, bool save)
        {
            ListViewItem last = null;
            list.BeginUpdate();
            foreach ((string raw, char? letter) in entries)
            {
                string path;
                try { path = Path.GetFullPath(raw.Trim('"')); }
                catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException) { continue; }
                string ext = Path.GetExtension(path);
                if (!ext.Equals(".vhdx", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".vhd", StringComparison.OrdinalIgnoreCase)) continue;
                last = ItemOf(path);
                if (last != null)
                {
                    if (letter.HasValue) { ((Entry)last.Tag).Letter = letter; ShowEntry(last); }
                    continue;
                }
                last = new ListViewItem(path) { Tag = new Entry(path) { Letter = letter }, ToolTipText = path };
                last.SubItems.Add("");
                last.SubItems.Add("");
                last.SubItems.Add("");
                list.Items.Add(last);
                ShowEntry(last);
            }
            list.EndUpdate();
            if (last != null)
            {
                list.SelectedItems.Clear();
                last.Selected = true;
                last.Focused = true;
                last.EnsureVisible();
            }
            if (save) SaveList();
            UpdateUi();
        }

        private void SaveList()
        {
            if (!Program.Demo)
                Settings.SaveContainers(list.Items.Cast<ListViewItem>().Select(i => (((Entry)i.Tag).Path, ((Entry)i.Tag).Letter)));
        }

        private void RemoveSelected()
        {
            if (busy || list.SelectedItems.Count == 0) return;
            foreach (ListViewItem i in list.SelectedItems.Cast<ListViewItem>().ToList()) list.Items.Remove(i);
            SaveList();
            SetStatus(lblStatus, () => T("Status_Entfernt"), announce: true);
            UpdateUi();
        }

        /// <summary>Größe und Zustand eines Eintrags anzeigen (auch nach Sprachwechsel).</summary>
        private void ShowEntry(ListViewItem item)
        {
            var e = (Entry)item.Tag;
            item.SubItems[1].Text = e.Letter.HasValue ? DriveLetters.Display(e.Letter.Value) : T("Buchstabe_Automatisch");
            item.SubItems[2].Text = e.Status == null || e.Status.State == ContainerState.Fehlt ? "" : Format.Bytes(e.Status.SizeBytes);
            item.SubItems[3].Text = StateText(e);
        }

        private static string StateText(Entry e)
        {
            if (e.Checking || e.Status == null) return T("Zustand_Pruefe");
            switch (e.Status.State)
            {
                case ContainerState.Geoeffnet: return e.Status.Drive != null ? F("Zustand_Geoeffnet", e.Status.Drive) : T("Zustand_GeoeffnetOhne");
                case ContainerState.Gesperrt: return T("Zustand_Gesperrt");
                case ContainerState.Fehlt: return T("Zustand_Fehlt");
                case ContainerState.Unbekannt: return T("Zustand_Unbekannt");
                default: return T("Zustand_Geschlossen");
            }
        }

        private static StatusKind KindOf(Entry e)
        {
            if (e.Checking || e.Status == null) return StatusKind.Busy;
            switch (e.Status.State)
            {
                case ContainerState.Geoeffnet: return StatusKind.Ok;
                case ContainerState.Gesperrt: return StatusKind.Canceled;
                case ContainerState.Fehlt: return StatusKind.Error;
                case ContainerState.Unbekannt: return StatusKind.Skipped;
                default: return StatusKind.Ready;
            }
        }

        private async Task RefreshAllAsync()
        {
            if (Program.Demo) return;
            foreach (ListViewItem item in list.Items.Cast<ListViewItem>().ToList())
                await RefreshAsync(item);
        }

        private async Task RefreshAsync(ListViewItem item)
        {
            if (item?.ListView == null) return;
            var e = (Entry)item.Tag;
            if (e.Checking) return;
            e.Checking = true;
            ShowEntry(item);
            UpdateUi();
            try { e.Status = await Task.Run(() => ContainerService.GetStatus(e.Path)); }
            finally { e.Checking = false; }
            if (item.ListView == null) return;
            ShowEntry(item);
            list.Invalidate();
            UpdateUi();
        }

        private void UpdateUi()
        {
            bool empty = list.Items.Count == 0;
            list.Visible = !empty;
            dropZone.Visible = empty;
            lblCount.Text = empty ? "" : list.Items.Count == 1 ? T("Ein_Eintrag") : F("Eintraege", list.Items.Count);

            Entry e = Selected;
            bool usable = e != null && !e.Checking && e.Status != null && e.Status.State != ContainerState.Fehlt;
            btnRemove.Enabled = !busy && e != null;
            btnNew.Enabled = mnuNew.Enabled = !busy;
            btnAdd.Enabled = mnuAdd.Enabled = !busy;
            mnuRefresh.Enabled = !busy;
            mnuProtection.Enabled = !busy && e != null && !e.Checking && e.Status?.State == ContainerState.Geoeffnet && !Program.Demo;
            mnuLanguage.Enabled = !busy;
            btnDrive.Enabled = !busy && e?.Status?.State == ContainerState.Geoeffnet && e.Status.Drive != null;
            // Buchstabe nur bei geschlossenem Container ändern (ein geöffneter behält seinen bis zum Schließen)
            btnLetter.Enabled = !busy && e != null && !e.Checking && e.Status?.State == ContainerState.Geschlossen;

            if (cts != null)
            {
                btnMain.Text = T("Knopf_Abbrechen");
                btnMain.Enabled = !cts.IsCancellationRequested;
            }
            else
            {
                btnMain.Text = T(e != null && e.IsOpen ? "Knopf_Schliessen" : "Knopf_Oeffnen");
                btnMain.Enabled = !busy && usable;
            }
        }

        // ------------------------------------------------------------------ Windows-Edition

        private async Task CheckWindowsAsync()
        {
            string product = BitLocker.ProductName;
            canEncrypt = await Task.Run(() => BitLocker.CanEncrypt);
            if (canEncrypt == true) windowsText = () => F("Windows_Kann", product);
            else if (BitLocker.IsHomeEdition(BitLocker.EditionId)) windowsText = () => F("Windows_Home", product);
            else windowsText = () => F("Windows_KeinBitLocker", product);
            if (Program.NoBitLocker) { string text = windowsText(); windowsText = () => text + " " + T("Windows_TestModus"); }
            lblWindowsValue.Text = windowsText();
        }

        // ------------------------------------------------------------------ Erstellen

        private async void CreateContainer()
        {
            if (busy) return;
            if (canEncrypt == null && !Program.Demo) await CheckWindowsAsync();
            if (canEncrypt != true && !Program.NoBitLocker)
            {
                MessageBox.Show(this, F(BitLocker.IsHomeEdition(BitLocker.EditionId) ? "Meldung_Home" : "Meldung_KeinBitLocker", BitLocker.ProductName),
                    AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ContainerOptions options;
            using (var dlg = new CreateDialog(ThemeMode, Settings.LoadLastFolder()))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                options = dlg.Options;
            }
            options.SkipEncryption = Program.NoBitLocker;
            Settings.SaveLastFolder(Path.GetDirectoryName(options.Path));

            var log = new OperationLog(Operation.Erstellen, options.Path);
            cts = new CancellationTokenSource();
            SetBusy(true);
            progress.Value = 0;
            SetStatus(lblStatus, () => F("Status_Erstelle", Path.GetFileName(options.Path)), announce: true);
            var report = new Progress<StepProgress>(p =>
            {
                lblDetail.Text = T(p.Key);
                progress.Value = (int)Math.Round(Math.Max(0, Math.Min(1, p.Fraction)) * 1000);
                // Ab dem Verschlüsseln lässt sich nicht mehr sauber abbrechen
                if (p.Key == "Schritt_Verschluesseln" && cts != null && !cts.IsCancellationRequested) btnMain.Enabled = false;
            });

            CreateResult result = null;
            Exception error = null;
            CancellationToken token = cts.Token;
            try { result = await Task.Run(() => ContainerService.Create(options, report, token, log)); }
            catch (Exception ex) { error = ex; }
            finally
            {
                cts.Dispose();
                cts = null;
                lblDetail.Text = "";
                SetBusy(false);
            }
            string logFile = ContainerLog.Write(log);

            if (result != null)
            {
                progress.Value = 1000;
                AddContainers(new[] { (result.Path, options.DriveLetter) }, save: true);
                ListViewItem item = ItemOf(result.Path);
                ((Entry)item.Tag).Status = new ContainerStatus { State = ContainerState.Geoeffnet, Drive = result.Drive, SizeBytes = SafeLength(result.Path) };
                ShowEntry(item);
                UpdateUi();
                SetStatus(lblStatus, () => F("Status_Erstellt", Path.GetFileName(result.Path), result.Drive ?? "–"), announce: true);
                using (var dlg = new KeyResultDialog(ThemeMode, result)) dlg.ShowDialog(this);
                result.Passphrase = null;   // Geheimnisse nicht länger als nötig im Speicher halten
                result.RecoveryKey = null;
            }
            else if (error is OperationCanceledException)
            {
                progress.Value = 0;
                SetStatus(lblStatus, () => T("Status_ErstellenAbgebrochen"), announce: true);
            }
            else
            {
                progress.Value = 0;
                string message = error?.Message ?? "";
                SetStatus(lblStatus, () => T("Status_ErstellenFehler"), announce: true);
                ShowError(F("Fehler_Erstellen", message), logFile);
            }
            if (closeWhenDone) Close();
        }

        private static long SafeLength(string path)
        {
            try { return new FileInfo(path).Length; }
            catch (IOException) { return 0; }
        }

        // ------------------------------------------------------------------ Öffnen / Schließen

        private void MainAction()
        {
            if (cts != null)
            {
                cts.Cancel();
                SetStatus(lblStatus, () => T("Status_Abbruch"), announce: true);
                UpdateUi();
                return;
            }
            Entry e = Selected;
            if (busy || e == null || Program.Demo) return;
            if (e.IsOpen) _ = CloseContainerAsync(e, askForce: true);
            else _ = OpenContainerAsync(e);
        }

        private async Task OpenContainerAsync(Entry e)
        {
            if (!ChooseOpenLetter(e, out char? wanted)) return;
            var log = new OperationLog(Operation.Oeffnen, e.Path);
            SetBusy(true);
            SetStatus(lblStatus, () => F("Status_Oeffne", Path.GetFileName(e.Path)), announce: true);
            OpenState state = null;
            string drive = null;
            SmartCardCertificate expiring = null;
            Exception error = null;
            try
            {
                state = await Task.Run(() => ContainerService.Attach(e.Path, log));
                if (state.Locked)
                {
                    string message = null;
                    UnlockMethod? last = null;
                    while (true)
                    {
                        string secret;
                        UnlockMethod how;
                        using (var dlg = new UnlockDialog(ThemeMode, e.Path, message, state.Protectors, last))
                        {
                            if (dlg.ShowDialog(this) != DialogResult.OK)
                            {
                                await Task.Run(() => ContainerService.Abort(state, log));
                                state = null;
                                break;
                            }
                            secret = dlg.Secret;
                            how = dlg.Method;
                        }
                        last = how;
                        OpenState st = state;
                        try
                        {
                            if (await Task.Run(() => ContainerService.Unlock(st, secret, how, log))) break;
                            message = T(how == UnlockMethod.RecoveryKey ? "Entsperren_FalscherSchluessel"
                                      : how == UnlockMethod.SmartCard ? "Entsperren_FalschePin" : "Entsperren_FalscherCode");
                        }
                        catch (ContainerException ex) when (ex.Key == "Fehler_KeineSmartcard")
                        {
                            message = ex.Message;   // Karte nicht gesteckt: erneut fragen
                        }
                    }
                }
                if (state != null)
                {
                    drive = await Task.Run(() => ContainerService.Finish(state, log, wanted));
                    if (state.Protectors.HasFlag(ProtectorTypes.Certificate))
                    {
                        OpenState st = state;
                        expiring = await Task.Run(() => ContainerService.ExpiringCertificate(st));
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex;
                log.Finish(Outcome.Fehler, ContainerLog.Describe(ex) + "\r\n" + ex);
            }
            finally { SetBusy(false); }
            string logFile = ContainerLog.Write(log);

            ListViewItem item = ItemOf(e.Path);
            await RefreshAsync(item);
            if (drive != null)
            {
                if (expiring == null)
                    SetStatus(lblStatus, () => F("Status_Geoeffnet", Path.GetFileName(e.Path), drive), announce: true);
                else
                {
                    SmartCardCertificate c = expiring;
                    SetStatus(lblStatus, () => F(c.Expired ? "Status_ZertifikatAbgelaufen" : "Status_ZertifikatLaeuftAb",
                        Path.GetFileName(e.Path), drive, c.NotAfter.ToString("d", Sprache.Kultur)), announce: true);
                }
                try { await ExplorerWindows.ShowNewDriveAsync(drive); }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException) { OpenPath(drive + "\\"); }
            }
            else if (error != null)
            {
                SetStatus(lblStatus, () => T("Status_OeffnenFehler"), announce: true);
                ShowError(F("Fehler_Oeffnen", ContainerLog.Describe(error)), logFile);
            }
            else SetStatus(lblStatus, () => T("Status_OeffnenAbgebrochen"), announce: true);
        }

        /// <summary>Schutz eines geöffneten Containers ändern: Zugangscode und Smartcard setzen, ersetzen oder entfernen.</summary>
        private async Task ChangeProtectionAsync()
        {
            Entry e = Selected;
            if (busy || e == null || e.Status?.State != ContainerState.Geoeffnet) return;
            string name = Path.GetFileName(e.Path);
            ProtectionInfo info;
            SetBusy(true);
            try { info = await Task.Run(() => ContainerService.GetProtection(e.Path)); }
            catch (Exception ex)
            {
                SetStatus(lblStatus, () => T("Status_SchutzFehler"), announce: true);
                ShowError(ContainerLog.Describe(ex), null);
                return;
            }
            finally { SetBusy(false); }

            ProtectionChange change;
            using (var dlg = new ProtectionDialog(ThemeMode, e.Path, info))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                change = dlg.Change;
            }
            var log = new OperationLog(Operation.Schuetzen, e.Path);
            SetBusy(true);
            SetStatus(lblStatus, () => F("Status_Schutz", name), announce: true);
            Exception error = null;
            CreateResult result = null;
            ProtectorTypes after = ProtectorTypes.None;
            try
            {
                result = await Task.Run(() => ContainerService.ChangeProtection(e.Path, change, log));
                after = await Task.Run(() => ContainerService.GetProtection(e.Path).Types);
            }
            catch (Exception ex) { error = ex; }
            finally { SetBusy(false); change.Passphrase = null; }
            string logFile = ContainerLog.Write(log);
            if (error == null)
            {
                SetStatus(lblStatus, () => F("Status_SchutzGeaendert", name, ContainerService.Describe(after)), announce: true);
                if (result != null)
                    using (var dlg = new KeyResultDialog(ThemeMode, result)) dlg.ShowDialog(this);
            }
            else
            {
                SetStatus(lblStatus, () => T("Status_SchutzFehler"), announce: true);
                ShowError(ContainerLog.Describe(error), logFile);
            }
        }

        /// <summary>
        /// Buchstabe für das Öffnen: der gemerkte, wenn frei; ist er belegt, den nächsten freien vorschlagen.
        /// false = nicht öffnen (abgelehnt oder kein Buchstabe frei).
        /// </summary>
        private bool ChooseOpenLetter(Entry e, out char? wanted)
        {
            wanted = e.Letter;
            // ein schon angehängter Container behält seinen Buchstaben
            if (!wanted.HasValue || VirtualDisk.IsAttached(e.Path)) return true;
            HashSet<char> used = DriveLetters.Used();
            if (!used.Contains(wanted.Value)) return true;

            char? next = DriveLetters.NextFree(wanted.Value, used);
            if (next == null)
            {
                MessageBox.Show(this, T("Meldung_KeinBuchstabe"), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (MessageBox.Show(this, F("Frage_BuchstabeBelegt", DriveLetters.Display(wanted.Value), Path.GetFileName(e.Path),
                    DriveLetters.Display(next.Value)), AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return false;
            wanted = next;
            return true;
        }

        /// <summary>Gemerkten Laufwerksbuchstaben eines geschlossenen Containers ändern.</summary>
        private void ChangeLetter()
        {
            Entry e = Selected;
            if (busy || e == null || e.Status?.State != ContainerState.Geschlossen) return;
            using (var dlg = new DriveLetterDialog(ThemeMode, e.Path, e.Letter))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                e.Letter = dlg.Letter;
            }
            SaveList();
            ShowEntry(ItemOf(e.Path));
            string name = Path.GetFileName(e.Path);
            char? letter = e.Letter;
            SetStatus(lblStatus, () => letter.HasValue ? F("Status_Buchstabe", name, DriveLetters.Display(letter.Value)) : F("Status_BuchstabeAuto", name),
                announce: true);
        }

        /// <returns>true, wenn der Container danach geschlossen ist.</returns>
        private async Task<bool> CloseContainerAsync(Entry e, bool askForce)
        {
            var log = new OperationLog(Operation.Schliessen, e.Path);
            SetBusy(true);
            SetStatus(lblStatus, () => F("Status_Schliesse", Path.GetFileName(e.Path)), announce: true);
            CloseResult result = CloseResult.InBenutzung;
            Exception error = null;
            try
            {
                int explorer = ExplorerWindows.CloseFor(e.Status?.Drive);
                if (explorer > 0)
                {
                    log.Step("Log_ExplorerGeschlossen", explorer);
                    await Task.Delay(700);   // der Explorer gibt das Laufwerk erst kurz nach dem Schließen frei
                }
                result = await Task.Run(() => ContainerService.Close(e.Path, false, log));
                if (result == CloseResult.InBenutzung && askForce &&
                    MessageBox.Show(this, F("Frage_Erzwingen", Path.GetFileName(e.Path)), AppInfo.Name,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                    result = await Task.Run(() => ContainerService.Close(e.Path, true, log));
                if (result == CloseResult.InBenutzung) log.Finish(Outcome.Abgebrochen);
            }
            catch (Exception ex)
            {
                error = ex;
                log.Finish(Outcome.Fehler, ex.Message);
            }
            finally { SetBusy(false); }
            string logFile = ContainerLog.Write(log);
            await RefreshAsync(ItemOf(e.Path));

            if (error != null)
            {
                SetStatus(lblStatus, () => T("Status_SchliessenFehler"), announce: true);
                ShowError(F("Fehler_Schliessen", error.Message), logFile);
                return false;
            }
            if (result == CloseResult.InBenutzung)
            {
                SetStatus(lblStatus, () => T("Status_InBenutzung"), announce: true);
                return false;
            }
            SetStatus(lblStatus, () => F("Status_Geschlossen", Path.GetFileName(e.Path)), announce: true);
            return true;
        }

        private void ShowDrive(Entry e)
        {
            if (e?.Status?.Drive != null) OpenPath(e.Status.Drive + "\\");
        }

        /// <summary>Während eines Vorgangs ist die Bearbeitung gesperrt.</summary>
        private void SetBusy(bool on)
        {
            busy = on;
            UseWaitCursor = on && cts == null;
            UpdateUi();
        }

        // ------------------------------------------------------------------ Beenden

        private async void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (busy)
            {
                // erst den laufenden Vorgang sauber beenden, dann schließen
                e.Cancel = true;
                if (cts != null && !cts.IsCancellationRequested) cts.Cancel();
                closeWhenDone = true;
                return;
            }
            if (Program.Demo || closeWhenDone) return;
            var open = list.Items.Cast<ListViewItem>().Select(i => (Entry)i.Tag).Where(x => x.IsOpen).ToList();
            if (open.Count == 0) return;

            DialogResult answer = MessageBox.Show(this, F("Frage_OffeneContainer", open.Count), AppInfo.Name,
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
            if (answer == DialogResult.No) return;
            e.Cancel = true;
            if (answer == DialogResult.Cancel) return;
            foreach (Entry entry in open)
                if (!await CloseContainerAsync(entry, askForce: true)) return;   // Rest offen lassen, Fenster bleibt
            closeWhenDone = true;
            Close();
        }

        // ------------------------------------------------------------------ Hilfen

        private void ShowError(string message, string logFile)
        {
            string text = logFile == null ? message : message + "\n\n" + F("Hinweis_Protokoll", logFile);
            MessageBox.Show(this, text, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void OpenLastLog()
        {
            string latest = ContainerLog.Latest();
            if (latest == null)
                MessageBox.Show(this, T("Meldung_KeinProtokoll"), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            else OpenPath(latest);
        }

        private void OpenPath(string target, bool createFolder = false)
        {
            try
            {
                if (createFolder) Directory.CreateDirectory(target);
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, F("Fehler_Oeffnen_Pfad", ex.Message, target), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowAbout()
        {
            string text = F("Ueber_Text", AppInfo.Name, AppInfo.Version, AppInfo.Description, AppInfo.Copyright, AppInfo.Website);
            if (MessageBox.Show(this, text, F("Ueber_Titel", AppInfo.Name), MessageBoxButtons.YesNo, MessageBoxIcon.Information,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                OpenPath(AppInfo.Website);
        }

        /// <summary>Neutrale Beispielinhalte für Screenshots (nur Debug-Build, /demo).</summary>
        private void FillDemo()
        {
            AddContainers(new (string, char?)[] { (@"D:\Demo\Tresor.vhdx", 'T'), (@"E:\Projekte.vhdx", 'P'), (@"\\NAS\Sicherung\Archiv.vhdx", null) },
                save: false);
            var states = new[]
            {
                new ContainerStatus { State = ContainerState.Geoeffnet, Drive = "T:", SizeBytes = 1288490189 },
                new ContainerStatus { State = ContainerState.Geschlossen, SizeBytes = 8589934592 },
                new ContainerStatus { State = ContainerState.Geschlossen, SizeBytes = 3435973837 },
            };
            for (int i = 0; i < list.Items.Count; i++)
            {
                ((Entry)list.Items[i].Tag).Status = states[i];
                ShowEntry(list.Items[i]);
            }
            // Vor dem Anlegen des Fenster-Handles wirkt SelectedItems.Clear() nicht → jede Zeile einzeln setzen
            for (int i = 0; i < list.Items.Count; i++) list.Items[i].Selected = i == 0;
            list.Items[0].Focused = true;
            canEncrypt = true;
            windowsText = () => F("Windows_Kann", "Windows 11 Pro");
            lblWindowsValue.Text = windowsText();
            SetStatus(lblStatus, () => F("Status_Geoeffnet", "Tresor.vhdx", "T:"), announce: false);
            UpdateUi();
        }
    }
}
