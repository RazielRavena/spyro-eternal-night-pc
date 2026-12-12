// Options: video, extras (PCSX2 patches), controls, saves and language. Video and controls are lines of keys.ini (the
// runtime's own settings file) and of launcher.ini; the saves page works on the memory card file at once.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace SpyroLauncher
{
    class OptionsForm : Form
    {
        readonly GameState state;
        readonly KeysFile keys;
        readonly bool gameRunning;
        readonly List<Button> navButtons = new List<Button>();
        readonly List<Panel> pages = new List<Panel>();

        // video
        CheckBox fullscreen, widescreen;
        ComboBox scale, look, sharp2d, pace;
        // extras
        CheckedListBox sections;
        Label sectionText, listSource;
        Button download;
        ComboBox eeSpeed;
        List<PnachSection> sectionList = new List<PnachSection>();
        // controls
        readonly Dictionary<string, Button> bindButtons = new Dictionary<string, Button>();
        readonly Dictionary<string, string> bindings = new Dictionary<string, string>();
        ComboBox mouseStick, mouseInvert;
        NumericUpDown mouseSpeed;
        // saves
        Label cardInfo;
        // language
        ComboBox language;

        static readonly int[] Speeds = { 100, 130, 150, 180, 200, 250, 300 };

        public OptionsForm(GameState state, bool gameRunning)
        {
            this.state = state;
            this.gameRunning = gameRunning;
            keys = new KeysFile(state.KeysPath);

            Text = T.Get("options");
            ClientSize = new Size(780, 540);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = MainForm.Back;
            ForeColor = MainForm.TextMain;
            Font = new Font("Segoe UI", 9.5f);

            string[] names = { "page.video", "page.extras", "page.controls", "page.saves", "page.language" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                var b = MainForm.MakeButton(T.Get(names[i]), false, new Rectangle(16, 20 + i * 46, 160, 38));
                b.TextAlign = ContentAlignment.MiddleLeft;
                b.Padding = new Padding(10, 0, 0, 0);
                b.Click += delegate { ShowPage(index); };
                navButtons.Add(b);
                Controls.Add(b);
                var page = new Panel { Bounds = new Rectangle(196, 12, 570, 466), Visible = false, BackColor = MainForm.Back };
                pages.Add(page);
                Controls.Add(page);
            }
            BuildVideo(pages[0]);
            BuildExtras(pages[1]);
            BuildControls(pages[2]);
            BuildSaves(pages[3]);
            BuildLanguage(pages[4]);

            var save = MainForm.MakeButton(T.Get("save"), true, new Rectangle(516, 490, 120, 36));
            save.Click += delegate { SaveAll(); };
            var close = MainForm.MakeButton(T.Get("cancel"), false, new Rectangle(646, 490, 120, 36));
            close.Click += delegate { DialogResult = DialogResult.Cancel; };
            Controls.Add(save);
            Controls.Add(close);
            AcceptButton = save;
            CancelButton = close;
            ShowPage(0);
        }

        void ShowPage(int index)
        {
            for (int i = 0; i < pages.Count; i++)
            {
                pages[i].Visible = i == index;
                navButtons[i].BackColor = i == index ? MainForm.Accent : MainForm.Panel2;
            }
        }

        // ----- small builders -----

        static Label Heading(Panel page, string text, int y)
        {
            var l = new Label { Text = text, Font = new Font("Segoe UI Semibold", 12f), ForeColor = MainForm.Gold, AutoSize = true, Location = new Point(0, y) };
            page.Controls.Add(l);
            return l;
        }

        static Label Note(Panel page, string text, int y, int height)
        {
            var l = new Label { Text = text, ForeColor = MainForm.TextDim, Location = new Point(0, y), Size = new Size(566, height) };
            page.Controls.Add(l);
            return l;
        }

        static ComboBox Choice(Panel page, string label, string[] items, int y)
        {
            page.Controls.Add(new Label { Text = label, AutoSize = false, Location = new Point(0, y + 3), Size = new Size(262, 22) });
            var c = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(266, y), Width = 296,
                BackColor = MainForm.Panel2, ForeColor = MainForm.TextMain, FlatStyle = FlatStyle.Flat,
            };
            c.Items.AddRange(items);
            page.Controls.Add(c);
            return c;
        }

        static CheckBox Check(Panel page, string text, int y)
        {
            var c = new CheckBox { Text = text, AutoSize = true, Location = new Point(0, y), FlatStyle = FlatStyle.Flat };
            page.Controls.Add(c);
            return c;
        }

        static int IndexOf(string[] values, string value, int fallback)
        {
            for (int i = 0; i < values.Length; i++) if (string.Equals(values[i], value, StringComparison.OrdinalIgnoreCase)) return i;
            return fallback;
        }

        // ----- video -----

        static readonly string[] LookValues = { "sharp_edges", "sharp", "crisp", "crisp_edges", "soft", "soft_edges" };
        static readonly string[] Sharp2dValues = { "soft", "sharp", "sharpest" };
        static readonly string[] PaceValues = { "", "30", "off" };

        void BuildVideo(Panel page)
        {
            Heading(page, T.Get("page.video"), 0);
            fullscreen = Check(page, T.Get("video.fullscreen"), 40);
            fullscreen.Checked = state.Settings.Get("fullscreen", "0") == "1";
            widescreen = Check(page, T.Get("video.widescreen"), 68);
            widescreen.Checked = state.Settings.Get("widescreen", "0") == "1";
            Note(page, T.Get("video.widescreenNote"), 94, 36);

            // the game shows a 640x448 picture (DISPLAY registers in a GS dump of the menu); the runtime draws it this many times larger
            var sizes = new string[4];
            for (int i = 1; i <= 4; i++) sizes[i - 1] = T.Format(i == 1 ? "video.scale1" : "video.scaleN", i, 640 * i, 448 * i);
            scale = Choice(page, T.Get("video.scale"), sizes, 140);
            int s;
            scale.SelectedIndex = int.TryParse(keys.Get("scale", "1"), out s) && s >= 1 && s <= 4 ? s - 1 : 0;

            look = Choice(page, T.Get("video.look"), new[]
            {
                T.Get("look.sharp_edges"), T.Get("look.sharp"), T.Get("look.crisp"), T.Get("look.crisp_edges"), T.Get("look.soft"), T.Get("look.soft_edges"),
            }, 176);
            look.SelectedIndex = IndexOf(LookValues, keys.Get("look", "sharp_edges").Replace(' ', '_'), 0);

            sharp2d = Choice(page, T.Get("video.sharp2d"), new[] { T.Get("sharp2d.soft"), T.Get("sharp2d.sharp"), T.Get("sharp2d.sharpest") }, 212);
            sharp2d.SelectedIndex = IndexOf(Sharp2dValues, keys.Get("sharp_2d", "sharp"), 1);

            pace = Choice(page, T.Get("video.pace"), new[] { T.Get("pace.auto"), T.Get("pace.30"), T.Get("pace.off") }, 248);
            string p = keys.Get("pace", "").ToLowerInvariant();
            pace.SelectedIndex = p.StartsWith("30") ? 1 : p == "off" || p.StartsWith("60") ? 2 : 0;

            Note(page, T.Get("video.note"), 290, 80);
            if (gameRunning) Note(page, T.Get("video.running"), 376, 40).ForeColor = MainForm.Gold;
        }

        // ----- extras -----

        void BuildExtras(Panel page)
        {
            Heading(page, T.Get("page.extras"), 0);
            Note(page, T.Get("extras.intro"), 34, 56);
            download = MainForm.MakeButton(T.Get(File.Exists(Pnach.LocalPath(state)) ? "extras.update" : "extras.download"), false, new Rectangle(0, 94, 200, 32));
            download.Click += delegate { DownloadList(); };
            page.Controls.Add(download);
            listSource = new Label { ForeColor = MainForm.TextDim, Location = new Point(210, 100), Size = new Size(356, 22), AutoEllipsis = true };
            page.Controls.Add(listSource);

            sections = new CheckedListBox
            {
                Location = new Point(0, 136), Size = new Size(566, 110), CheckOnClick = true, IntegralHeight = false,
                BackColor = MainForm.Panel2, ForeColor = MainForm.TextMain, BorderStyle = BorderStyle.None,
            };
            sections.SelectedIndexChanged += delegate { ShowSection(); };
            page.Controls.Add(sections);
            sectionText = Note(page, "", 252, 54);

            eeSpeed = Choice(page, T.Get("extras.speed"), SpeedNames(), 314);
            eeSpeed.SelectedIndex = Math.Max(0, Array.IndexOf(Speeds, ParseInt(state.Settings.Get("ee_speed", "100"), 100)));
            Note(page, T.Get("extras.speedNote"), 346, 54);
            Note(page, T.Get("extras.rebuildNote"), 404, 54).ForeColor = MainForm.Gold;
            FillSections();
        }

        static string[] SpeedNames()
        {
            var names = new string[Speeds.Length];
            for (int i = 0; i < Speeds.Length; i++) names[i] = Speeds[i] == 100 ? T.Get("extras.speed100") : Speeds[i] + " %";
            return names;
        }

        static int ParseInt(string text, int fallback)
        {
            int v;
            return int.TryParse(text, out v) ? v : fallback;
        }

        void FillSections()
        {
            string path = Pnach.LocalPath(state);
            sectionList = Pnach.Sections(path);
            var chosen = new List<string>(Pnach.Split(state.ChosenPatches));
            sections.Items.Clear();
            foreach (PnachSection section in sectionList) sections.Items.Add(section.Name, chosen.Contains(section.Name));
            // a chosen extra the new list no longer has is still shown, so that unchecking it is possible
            foreach (string name in chosen)
                if (sectionList.FindIndex(x => x.Name == name) < 0) { sectionList.Add(new PnachSection { Name = name, Description = T.Get("extras.gone") }); sections.Items.Add(name, true); }
            listSource.Text = File.Exists(path) ? T.Format("extras.source", File.GetLastWriteTime(path).ToString("g")) : T.Get("extras.noList");
            if (sections.Items.Count > 0) sections.SelectedIndex = 0;
            else sectionText.Text = "";
        }

        void ShowSection()
        {
            int i = sections.SelectedIndex;
            if (i < 0 || i >= sectionList.Count) { sectionText.Text = ""; return; }
            PnachSection s = sectionList[i];
            string text = s.Description;
            if (s.Author.Length > 0) text += (text.Length > 0 ? "\n" : "") + T.Format("extras.author", s.Author);
            sectionText.Text = text;
        }

        void DownloadList()
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                if (!Pnach.Download(state)) MessageBox.Show(this, T.Get("extras.none"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                download.Text = T.Get("extras.update");
                FillSections();
            }
            catch (Exception e)
            {
                MessageBox.Show(this, T.Format("extras.failed", e.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally { Cursor = Cursors.Default; }
        }

        string CheckedSections()
        {
            var list = new List<string>();
            foreach (object item in sections.CheckedItems) list.Add(item.ToString());
            return string.Join("|", list.ToArray());
        }

        // ----- controls -----

        void BuildControls(Panel page)
        {
            Heading(page, T.Get("page.controls"), 0);
            var rows = new Panel { Location = new Point(0, 34), Size = new Size(566, 250), AutoScroll = true, BackColor = MainForm.Panel2 };
            page.Controls.Add(rows);
            int y = 6;
            foreach (string[] b in KeysFile.Buttons)
            {
                string name = b[0];
                bindings[name] = keys.Get(name, b[1]);
                rows.Controls.Add(new Label { Text = T.Get("pad." + name), Location = new Point(10, y + 5), Size = new Size(200, 22) });
                var button = MainForm.MakeButton(bindings[name], false, new Rectangle(214, y, 320, 30));
                button.TextAlign = ContentAlignment.MiddleLeft;
                button.Click += delegate { CaptureKey(name); };
                bindButtons[name] = button;
                rows.Controls.Add(button);
                y += 34;
            }

            var reset = MainForm.MakeButton(T.Get("controls.defaults"), false, new Rectangle(0, 292, 200, 30));
            reset.Click += delegate
            {
                foreach (string[] b in KeysFile.Buttons) { bindings[b[0]] = b[1]; bindButtons[b[0]].Text = b[1]; }
            };
            page.Controls.Add(reset);
            var open = MainForm.MakeButton(T.Get("controls.open"), false, new Rectangle(210, 292, 200, 30));
            open.Click += delegate
            {
                if (!keys.Exists) { keys.Set("scale", keys.Get("scale", "1")); keys.Save(); }
                try { Process.Start("notepad.exe", "\"" + state.KeysPath + "\""); } catch (Exception) { }
            };
            page.Controls.Add(open);

            mouseStick = Choice(page, T.Get("controls.mouseStick"), new[] { T.Get("mouse.off"), T.Get("mouse.left"), T.Get("mouse.right") }, 334);
            mouseStick.SelectedIndex = IndexOf(new[] { "off", "left", "right" }, keys.Get("mouse_stick", "off"), 0);
            page.Controls.Add(new Label { Text = T.Get("controls.mouseSpeed"), Location = new Point(0, 373), Size = new Size(262, 22) });
            decimal speed;
            if (!decimal.TryParse(keys.Get("mouse_speed", "1"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out speed)) speed = 1;
            mouseSpeed = new NumericUpDown
            {
                Location = new Point(266, 370), Width = 90, Minimum = 0.1m, Maximum = 10m, DecimalPlaces = 1, Increment = 0.1m,
                Value = Math.Min(10m, Math.Max(0.1m, speed)), BackColor = MainForm.Panel2, ForeColor = MainForm.TextMain,
            };
            page.Controls.Add(mouseSpeed);
            mouseInvert = Choice(page, T.Get("controls.mouseInvert"), new[] { T.Get("mouse.off"), T.Get("invert.x"), T.Get("invert.y"), T.Get("invert.both") }, 404);
            string inv = keys.Get("mouse_invert", "off").ToLowerInvariant();
            mouseInvert.SelectedIndex = inv == "x" ? 1 : inv == "y" ? 2 : inv == "both" || inv == "xy" ? 3 : 0;
            Note(page, T.Get("controls.note"), 436, 40);
        }

        void CaptureKey(string name)
        {
            using (var dialog = new KeyCaptureForm(T.Get("pad." + name), bindings[name], KeysFile.Default(name)))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                bindings[name] = dialog.Result;
                bindButtons[name].Text = dialog.Result;
            }
        }

        // ----- saves -----

        void BuildSaves(Panel page)
        {
            Heading(page, T.Get("page.saves"), 0);
            cardInfo = Note(page, "", 36, 46);
            cardInfo.ForeColor = MainForm.TextMain;
            string[][] actions =
            {
                new[] { "saves.backup", "saves.backupNote" }, new[] { "saves.restore", "saves.restoreNote" },
                new[] { "saves.import", "saves.importNote" }, new[] { "saves.export", "saves.exportNote" },
                new[] { "saves.folder", "saves.folderNote" },
            };
            int y = 92;
            for (int i = 0; i < actions.Length; i++)
            {
                int index = i;
                var b = MainForm.MakeButton(T.Get(actions[i][0]), false, new Rectangle(0, y, 236, 34));
                b.Click += delegate { SaveAction(index); };
                b.Enabled = !gameRunning || index == 3 || index == 4;
                page.Controls.Add(b);
                page.Controls.Add(new Label { Text = T.Get(actions[i][1]), ForeColor = MainForm.TextDim, Location = new Point(248, y), Size = new Size(318, 44) });
                y += 54;
            }
            if (gameRunning) Note(page, T.Get("saves.running"), y + 4, 40).ForeColor = MainForm.Gold;
            ShowCard();
        }

        void ShowCard()
        {
            string card = MemoryCard.CardPath(state);
            cardInfo.Text = File.Exists(card)
                ? T.Format("saves.card", File.GetLastWriteTime(card).ToString("g"), MemoryCard.Backups(state).Count)
                : T.Get("saves.noCard");
        }

        void SaveAction(int index)
        {
            try
            {
                switch (index)
                {
                    case 0:
                    {
                        string target = MemoryCard.Backup(state);
                        MessageBox.Show(this, target == null ? T.Get("saves.noCard") : T.Format("saves.backedUp", Path.GetFileName(target)), Text);
                        break;
                    }
                    case 1:
                    {
                        Directory.CreateDirectory(MemoryCard.BackupDir(state));
                        using (var open = new OpenFileDialog { Title = T.Get("saves.restore"), Filter = T.Get("saves.filter"), InitialDirectory = MemoryCard.BackupDir(state) })
                        {
                            if (open.ShowDialog(this) != DialogResult.OK) return;
                            if (!Confirm("saves.confirmRestore")) return;
                            ReplaceCard(open.FileName);
                        }
                        break;
                    }
                    case 2:
                    {
                        string pcsx2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), @"PCSX2\memcards");
                        using (var open = new OpenFileDialog { Title = T.Get("saves.import"), Filter = T.Get("saves.filter") })
                        {
                            if (Directory.Exists(pcsx2)) open.InitialDirectory = pcsx2;
                            if (open.ShowDialog(this) != DialogResult.OK) return;
                            if (!Confirm("saves.confirmImport")) return;
                            ReplaceCard(open.FileName);
                        }
                        break;
                    }
                    case 3:
                    {
                        string card = MemoryCard.CardPath(state);
                        if (!File.Exists(card)) { MessageBox.Show(this, T.Get("saves.noCard"), Text); return; }
                        using (var save = new SaveFileDialog { Title = T.Get("saves.export"), Filter = T.Get("saves.filter"), FileName = state.Info.Name + ".ps2" })
                        {
                            if (save.ShowDialog(this) != DialogResult.OK) return;
                            File.Copy(card, save.FileName, true);
                        }
                        break;
                    }
                    case 4:
                        Directory.CreateDirectory(MemoryCard.BackupDir(state));
                        Process.Start("explorer.exe", "\"" + MemoryCard.BackupDir(state) + "\"");
                        break;
                }
            }
            catch (Exception e)
            {
                MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            ShowCard();
        }

        bool Confirm(string key)
        {
            return MessageBox.Show(this, T.Get(key), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        void ReplaceCard(string source)
        {
            if (Path.GetFullPath(source).Equals(Path.GetFullPath(MemoryCard.CardPath(state)), StringComparison.OrdinalIgnoreCase)) return;
            string before = MemoryCard.Replace(state, source);
            MessageBox.Show(this, before == null ? T.Get("saves.replaced") : T.Format("saves.replacedBackup", Path.GetFileName(before)), Text);
        }

        // ----- language -----

        static readonly string[] LanguageValues = { "", "en", "pt" };

        void BuildLanguage(Panel page)
        {
            Heading(page, T.Get("page.language"), 0);
            language = Choice(page, T.Get("language.launcher"), new[] { T.Get("language.auto"), "English", "Português" }, 40);
            language.SelectedIndex = IndexOf(LanguageValues, state.Settings.Get("language", ""), 0);
            Note(page, T.Get("language.note"), 80, 60);
        }

        // ----- save -----

        void SaveAll()
        {
            try
            {
                // video and controls: keys.ini
                keys.Set("scale", (scale.SelectedIndex + 1).ToString());
                keys.Set("look", LookValues[Math.Max(0, look.SelectedIndex)]);
                keys.Set("sharp_2d", Sharp2dValues[Math.Max(0, sharp2d.SelectedIndex)]);
                if (pace.SelectedIndex <= 0) keys.Unset("pace");
                else keys.Set("pace", PaceValues[pace.SelectedIndex]);
                foreach (string[] b in KeysFile.Buttons)
                {
                    // a key the player did not change stays out of a file the runtime has not written yet
                    if (keys.Exists || bindings[b[0]] != b[1]) keys.Set(b[0], bindings[b[0]]);
                }
                keys.Set("mouse_stick", new[] { "off", "left", "right" }[Math.Max(0, mouseStick.SelectedIndex)]);
                keys.Set("mouse_speed", mouseSpeed.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
                keys.Set("mouse_invert", new[] { "off", "x", "y", "both" }[Math.Max(0, mouseInvert.SelectedIndex)]);
                keys.Save();

                // the launcher's own settings
                state.Settings.Set("fullscreen", fullscreen.Checked ? "1" : "0");
                state.Settings.Set("widescreen", widescreen.Checked ? "1" : "0");
                state.Settings.Set("patches", CheckedSections());
                state.Settings.Set("ee_speed", Speeds[Math.Max(0, eeSpeed.SelectedIndex)].ToString());
                state.Settings.Set("language", LanguageValues[Math.Max(0, language.SelectedIndex)]);
                DialogResult = DialogResult.OK;
            }
            catch (Exception e)
            {
                MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    // "Press a key or a mouse button": keys come through ProcessCmdKey before any button sees them, so Enter, Space, Tab
    // and Esc can be chosen too; the dialog's own buttons work with the mouse.
    class KeyCaptureForm : Form
    {
        public string Result;
        readonly string current;
        readonly Label shown, warning;
        readonly CheckBox add;

        public KeyCaptureForm(string what, string current, string fallback)
        {
            this.current = current;
            Result = current;
            Text = what;
            ClientSize = new Size(470, 250);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = MainForm.Back;
            ForeColor = MainForm.TextMain;
            Font = new Font("Segoe UI", 9.5f);
            KeyPreview = true;

            var area = new Label
            {
                Text = T.Format("capture.press", what), TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(16, 16, 438, 84),
                BackColor = MainForm.Panel2, Font = new Font("Segoe UI Semibold", 11f), Cursor = Cursors.Hand,
            };
            area.MouseDown += (s, e) => { string n = KeysFile.MouseName(e.Button); if (n != null) Take(n); };
            MouseWheel += (s, e) => Take(e.Delta > 0 ? "Wheel Up" : "Wheel Down");
            Controls.Add(area);
            shown = new Label { Text = T.Format("capture.now", current), ForeColor = MainForm.TextDim, Bounds = new Rectangle(16, 108, 438, 22), AutoEllipsis = true };
            Controls.Add(shown);
            add = new CheckBox { Text = T.Get("capture.add"), AutoSize = true, Location = new Point(16, 134), FlatStyle = FlatStyle.Flat };
            Controls.Add(add);
            warning = new Label { ForeColor = MainForm.Gold, Bounds = new Rectangle(16, 160, 438, 36) };
            Controls.Add(warning);

            var none = MainForm.MakeButton(T.Get("capture.none"), false, new Rectangle(16, 202, 130, 32));
            none.Click += delegate { Result = "none"; DialogResult = DialogResult.OK; };
            var def = MainForm.MakeButton(T.Get("capture.default"), false, new Rectangle(156, 202, 130, 32));
            def.Click += delegate { Result = fallback; DialogResult = DialogResult.OK; };
            var cancel = MainForm.MakeButton(T.Get("cancel"), false, new Rectangle(324, 202, 130, 32));
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; };
            foreach (var b in new[] { none, def, cancel }) { b.TabStop = false; Controls.Add(b); }
            add.TabStop = false;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (Array.IndexOf(KeysFile.Reserved, key) >= 0) { warning.Text = T.Format("capture.reserved", key); return true; }
            string name = KeysFile.KeyName(key);
            if (name == null) { warning.Text = T.Get("capture.unknown"); return true; }
            Take(name);
            return true;
        }

        void Take(string name)
        {
            if (add.Checked && current != "none" && current.Length > 0)
            {
                foreach (string part in current.Split(','))
                    if (string.Equals(part.Trim(), name, StringComparison.OrdinalIgnoreCase)) { Result = current; DialogResult = DialogResult.OK; return; }
                Result = current + ", " + name;
            }
            else Result = name;
            DialogResult = DialogResult.OK;
        }
    }
}
