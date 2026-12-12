// The launcher window: the game's name in text (no logos or art: those belong to the game's owners), what state the port
// is in, and the buttons that fit it. While the game builds the buttons give way to a progress bar and the log.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace SpyroLauncher
{
    class MainForm : Form
    {
        internal static readonly Color Back = Color.FromArgb(23, 18, 31);
        internal static readonly Color Panel2 = Color.FromArgb(36, 28, 48);
        internal static readonly Color Accent = Color.FromArgb(123, 79, 201);
        internal static readonly Color AccentHover = Color.FromArgb(146, 104, 222);
        internal static readonly Color Gold = Color.FromArgb(236, 190, 98);
        internal static readonly Color TextMain = Color.FromArgb(236, 230, 245);
        internal static readonly Color TextDim = Color.FromArgb(160, 150, 178);
        const long NeededBytes = 8L * 1024 * 1024 * 1024;

        readonly GameState state;
        readonly Label status, hint, progressStatus, progressDetail;
        readonly Button primary, faster, reinstall, openFolder, options, cancel;
        readonly LinkLabel detailsLink;
        readonly ProgressBar bar;
        readonly TextBox logBox;
        readonly Panel progressPanel;
        BuildRunner runner;
        string builtPatches = "";   // the extras the running build was given
        bool showLog;   // kept here: Control.Visible reads false while a parent is hidden
        ProgressParser parser;
        Process game;
        readonly Queue<string> pending = new Queue<string>();
        readonly Timer flush = new Timer { Interval = 150 };

        public MainForm(GameState state)
        {
            this.state = state;
            Text = state.Info.Title;
            ClientSize = new Size(780, 470);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Back;
            ForeColor = TextMain;
            Font = new Font("Segoe UI", 10f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

            Add(new Label { Text = "The Legend of Spyro", Font = new Font("Segoe UI Light", 22f), ForeColor = TextDim, AutoSize = true, Location = new Point(36, 26) });
            Add(new Label { Text = "The Eternal Night", Font = new Font("Segoe UI Semibold", 30f), ForeColor = Gold, AutoSize = true, Location = new Point(32, 62) });
            Add(new Label { Text = T.Get("subtitle"), Font = new Font("Segoe UI", 9.5f), ForeColor = TextDim, AutoSize = true, Location = new Point(38, 120) });

            status = Add(new Label { Font = new Font("Segoe UI Semibold", 13f), AutoSize = true, Location = new Point(36, 168) });
            hint = Add(new Label { ForeColor = TextDim, Location = new Point(38, 200), Size = new Size(700, 66) });

            primary = Add(MakeButton("", true, new Rectangle(36, 280, 230, 52)));
            primary.Font = new Font("Segoe UI Semibold", 13f);
            primary.Click += delegate { OnPrimary(); };
            faster = Add(MakeButton(T.Get("faster"), false, new Rectangle(280, 280, 170, 52)));
            faster.Click += delegate { StartBuild(state.ImageForRebuild(), true); };
            reinstall = Add(MakeButton(T.Get("reinstall"), false, new Rectangle(464, 280, 240, 52)));
            reinstall.Click += delegate { PickAndInstall(); };
            openFolder = Add(MakeButton(T.Get("openFolder"), false, new Rectangle(36, 344, 160, 36)));
            openFolder.Click += delegate { Process.Start("explorer.exe", "\"" + state.Root + "\""); };
            options = Add(MakeButton(T.Get("options"), false, new Rectangle(208, 344, 160, 36)));
            options.Click += delegate { ShowOptions(); };

            progressPanel = Add(new Panel { Location = new Point(36, 160), Size = new Size(708, 270), Visible = false, BackColor = Back });
            progressStatus = new Label { Font = new Font("Segoe UI Semibold", 13f), AutoSize = true, Location = new Point(0, 8) };
            bar = new ProgressBar { Location = new Point(2, 44), Size = new Size(704, 18), Maximum = 100, Style = ProgressBarStyle.Continuous };
            progressDetail = new Label { ForeColor = TextDim, Location = new Point(0, 70), Size = new Size(706, 22), AutoEllipsis = true };
            detailsLink = new LinkLabel { Text = T.Get("details"), AutoSize = true, Location = new Point(0, 98), LinkColor = AccentHover, ActiveLinkColor = Gold };
            detailsLink.LinkClicked += delegate { ToggleDetails(); };
            cancel = MakeButton(T.Get("cancel"), false, new Rectangle(586, 92, 120, 32));
            cancel.Click += delegate { OnCancel(); };
            logBox = new TextBox
            {
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, WordWrap = false, Visible = false,
                Location = new Point(0, 132), Size = new Size(706, 134), BackColor = Panel2, ForeColor = TextDim,
                BorderStyle = BorderStyle.None, Font = new Font("Consolas", 8.5f),
            };
            progressPanel.Controls.AddRange(new Control[] { progressStatus, bar, progressDetail, detailsLink, cancel, logBox });

            Add(new Label { Text = T.Get("credits"), Font = new Font("Segoe UI", 8f), ForeColor = TextDim, Location = new Point(36, 436), Size = new Size(720, 30) });

            flush.Tick += delegate { FlushLines(); };
            FormClosing += OnClosing;
            RefreshState();
        }

        C Add<C>(C control) where C : Control
        {
            Controls.Add(control);
            return control;
        }

        internal static Button MakeButton(string text, bool main, Rectangle bounds)
        {
            var b = new Button { Text = text, Bounds = bounds, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, UseVisualStyleBackColor = false };
            b.FlatAppearance.BorderColor = main ? Accent : Color.FromArgb(90, 78, 112);
            b.FlatAppearance.MouseOverBackColor = main ? AccentHover : Color.FromArgb(52, 42, 68);
            b.BackColor = main ? Accent : Panel2;
            b.ForeColor = TextMain;
            return b;
        }

        // What the window shows when nothing is building
        void RefreshState()
        {
            bool building = runner != null;
            bool playing = game != null;
            progressPanel.Visible = building;
            foreach (Control c in new Control[] { status, hint, primary, faster, reinstall, openFolder, options }) c.Visible = !building;
            if (building) return;

            if (!state.Prepared)
            {
                status.Text = T.Get("notPrepared");
                hint.Text = state.Root;
                primary.Visible = faster.Visible = reinstall.Visible = false;
                return;
            }
            if (state.Installed)
            {
                int recorded = state.RecordedPrograms();
                status.Text = playing ? T.Get("running") : T.Get("installed");
                hint.Text = state.PatchesPending ? T.Get("patchesPending") : recorded > 0 ? T.Format("fasterHint", recorded) : T.Get("installedHint");
                primary.Text = T.Get("play");
                faster.Visible = recorded > 0 && state.ImageForRebuild() != null;
                reinstall.Visible = true;
            }
            else
            {
                status.Text = T.Get("notInstalled");
                hint.Text = T.Get("notInstalledHint");
                primary.Text = T.Get("install");
                faster.Visible = false;
                reinstall.Visible = false;
            }
            primary.Enabled = faster.Enabled = reinstall.Enabled = !playing;
        }

        void OnPrimary()
        {
            if (state.Installed) Play();
            else PickAndInstall();
        }

        void PickAndInstall()
        {
            string iso;
            using (var dialog = new OpenFileDialog { Title = T.Get("pickIso"), Filter = T.Get("isoFilter"), CheckFileExists = true })
            {
                string last = state.Settings.Get("iso", "");
                if (last.Length > 0 && Directory.Exists(Path.GetDirectoryName(last))) dialog.InitialDirectory = Path.GetDirectoryName(last);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                iso = dialog.FileName;
            }
            try
            {
                string boots = DiscImage.BootProgram(iso);
                if (!boots.Equals(state.Info.Elf, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(this, T.Format("wrongDisc", boots), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            catch (Exception e)
            {
                MessageBox.Show(this, T.Format("unreadableDisc", e.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                long free = new DriveInfo(Path.GetPathRoot(state.Root)).AvailableFreeSpace;
                if (free < NeededBytes && MessageBox.Show(this, T.Format("lowSpace", free / 1073741824, NeededBytes / 1073741824), Text,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            }
            catch (Exception) { }
            state.Settings.Set("iso", iso);
            StartBuild(iso, false);
        }

        void StartBuild(string iso, bool makeFaster)
        {
            if (iso == null || runner != null) return;
            parser = new ProgressParser { Faster = makeFaster };
            builtPatches = File.Exists(Pnach.LocalPath(state)) ? state.ChosenPatches : "";
            runner = new BuildRunner();
            runner.Line += text => { lock (pending) pending.Enqueue(text); };
            runner.Finished += (code, log) => BeginInvoke((Action)(() => OnFinished(code, log, makeFaster)));
            logBox.Clear();
            bar.Value = 0;
            progressStatus.Text = parser.Status;
            progressDetail.Text = "";
            cancel.Enabled = true;
            RefreshState();
            flush.Start();
            try { runner.Start(state, iso, makeFaster); }
            catch (Exception e)
            {
                runner = null;
                flush.Stop();
                RefreshState();
                MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Output arrives on worker threads; the timer moves it to the window a few times a second
        void FlushLines()
        {
            var lines = new List<string>();
            lock (pending) while (pending.Count > 0) lines.Add(pending.Dequeue());
            if (lines.Count == 0 || parser == null) return;
            string last = null;
            foreach (string line in lines)
            {
                if (!parser.Feed(line) && line.Trim().Length > 0 && !line.StartsWith("@")) last = line.Trim();
            }
            progressStatus.Text = parser.Status;
            bar.Value = Math.Max(bar.Value, Math.Min(100, parser.Percent));
            progressDetail.Text = parser.Detail.Length > 0 ? parser.Detail + (last != null ? "  ·  " + last : "") : (last ?? progressDetail.Text);
            logBox.AppendText(string.Join(Environment.NewLine, lines.ToArray()) + Environment.NewLine);
            if (logBox.TextLength > 400000) logBox.Text = logBox.Text.Substring(logBox.TextLength - 200000);
        }

        void OnFinished(int code, string log, bool makeFaster)
        {
            FlushLines();
            flush.Stop();
            bool cancelled = runner != null && runner.Cancelled;
            runner = null;
            RefreshState();
            if (cancelled) status.Text = T.Get("cancelled");
            else if (code == 0)
            {
                bar.Value = 100;
                state.Settings.Set("built_patches", builtPatches);
                RefreshState();
                status.Text = T.Get(makeFaster ? "doneFaster" : "done");
            }
            else if (MessageBox.Show(this, T.Format("failed", log), Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Error) == DialogResult.OK)
            {
                try { Process.Start("notepad.exe", "\"" + log + "\""); } catch (Exception) { }
            }
        }

        void ToggleDetails()
        {
            showLog = !showLog;
            logBox.Visible = showLog;
            detailsLink.Text = T.Get(showLog ? "hideDetails" : "details");
        }

        void OnCancel()
        {
            if (runner == null) return;
            if (MessageBox.Show(this, T.Get("confirmCancel"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            cancel.Enabled = false;
            runner.Cancel();
        }

        void Play()
        {
            try
            {
                var psi = new ProcessStartInfo(state.Exe, state.PlayArguments()) { WorkingDirectory = state.Recomp, UseShellExecute = false };
                foreach (var pair in state.PlayEnvironment()) psi.EnvironmentVariables[pair.Key] = pair.Value;
                game = Process.Start(psi);
                game.EnableRaisingEvents = true;
                game.Exited += delegate { BeginInvoke((Action)(() => { game = null; WindowState = FormWindowState.Normal; RefreshState(); })); };
                WindowState = FormWindowState.Minimized;
                RefreshState();
            }
            catch (Exception e)
            {
                game = null;
                MessageBox.Show(this, T.Format("startFailed", e.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void ShowOptions()
        {
            using (var form = new OptionsForm(state, game != null))
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;
            }
            RefreshState();
            // extras change the game's code: offer to build it again with them
            if (state.PatchesPending && game == null && state.ImageForRebuild() != null &&
                MessageBox.Show(this, T.Get("rebuildForPatches"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                StartBuild(state.ImageForRebuild(), false);
        }

        void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (runner == null) return;
            if (MessageBox.Show(this, T.Get("confirmCancel"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            runner.Cancel();
        }
    }
}
