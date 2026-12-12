// Runs scripts\build-game.ps1 and turns its output into a progress bar: build-game.ps1 prints "@stage <id>" before each
// step, portable.ps1 prints "@app download <done> <total>" while a tool downloads, port.sh prints "== [n/6]" and
// "[port] testing round r of at most m". Everything goes to work\logs\build-<time>.log as well.
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace SpyroLauncher
{
    // Pure line -> progress logic (no UI), so it can be tested on its own
    class ProgressParser
    {
        public int Percent;          // 0..100
        public string Status = T.Get("stage.start");
        public string Detail = "";
        public bool Faster;
        string stage = "";

        static readonly Regex Download = new Regex(@"^@app download (\d+) (\d+)");
        static readonly Regex Step = new Regex(@"^== \[(\d)/6\]");
        static readonly Regex Round = new Regex(@"^\[port\] testing round (\d+) of at most (\d+)");

        // Returns true when the line changed what is shown
        public bool Feed(string line)
        {
            Match m;
            if (line.StartsWith("@stage "))
            {
                stage = line.Substring(7).Trim();
                Detail = "";
                switch (stage)
                {
                    case "tools": Set(2, "stage.tools"); break;
                    case "setup": Set(18, "stage.setup"); break;
                    case "port": Set(26, Faster ? "stage.faster" : "stage.port"); break;
                    case "play": Set(98, "stage.play"); break;
                }
                return true;
            }
            if ((m = Download.Match(line)).Success && stage == "tools")
            {
                double done = double.Parse(m.Groups[1].Value), total = Math.Max(1, double.Parse(m.Groups[2].Value));
                Percent = 2 + (int)(14 * Math.Min(1.0, done / total));
                Detail = T.Format("download", (int)(done / 1048576), (int)(total / 1048576));
                return true;
            }
            if ((m = Step.Match(line)).Success && stage == "port")
            {
                switch (m.Groups[1].Value)
                {
                    case "1": Percent = 27; Detail = T.Get("step.disc"); break;
                    case "2": Percent = 29; Detail = T.Get("step.executable"); break;
                    case "3": Percent = 31; Detail = T.Get("step.translate"); break;
                    case "4": Percent = 36; Detail = T.Get("step.exploreStart"); break;
                    case "5": Percent = 86; Detail = T.Get("step.vector"); break;
                    case "6": Percent = 89; Detail = T.Get("step.compile"); break;
                }
                return true;
            }
            if ((m = Round.Match(line)).Success && stage == "port")
            {
                int round = int.Parse(m.Groups[1].Value), max = Math.Max(1, int.Parse(m.Groups[2].Value));
                Percent = 36 + 48 * (round - 1) / max;
                Detail = T.Format("step.explore", round, max);
                return true;
            }
            return false;
        }

        void Set(int percent, string key)
        {
            Percent = percent;
            Status = T.Get(key);
        }
    }

    class BuildRunner
    {
        public event Action<string> Line;              // every output line (raised on a worker thread)
        public event Action<int, string> Finished;     // exit code, log path (raised on a worker thread)
        public string LogPath;
        Process process;
        StreamWriter log;
        readonly object gate = new object();
        public bool Cancelled;

        public void Start(GameState state, string iso, bool faster)
        {
            string logs = Path.Combine(state.Work, "logs");
            Directory.CreateDirectory(logs);
            LogPath = Path.Combine(logs, "build-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");
            log = new StreamWriter(LogPath, false, new UTF8Encoding(false)) { AutoFlush = true };

            string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
            string args = string.Format("-NoProfile -ExecutionPolicy Bypass -File \"{0}\" -Iso \"{1}\"", state.Script, iso);
            if (faster) args += " -Faster";
            // the extras chosen in Options go into every build (a patch changes the game's code)
            string[] sections = Pnach.Split(state.ChosenPatches);
            if (sections.Length > 0 && File.Exists(Pnach.LocalPath(state)))
                args += string.Format(" -Pnach \"{0}\" -Sections \"{1}\"", Pnach.LocalPath(state), string.Join("|", sections));
            Write("launcher: " + ps + " " + args);

            var psi = new ProcessStartInfo(ps, args)
            {
                WorkingDirectory = state.Root,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            process.OutputDataReceived += (s, e) => { if (e.Data != null) Write(e.Data); };
            process.ErrorDataReceived += (s, e) => { if (e.Data != null) Write(e.Data); };
            process.Exited += (s, e) =>
            {
                process.WaitForExit();   // drains the output events
                int code = process.ExitCode;
                Write("launcher: build-game.ps1 ended with exit code " + code + (Cancelled ? " (cancelled)" : ""));
                lock (gate) { log.Dispose(); log = null; }
                if (Finished != null) Finished(code, LogPath);
            };
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }

        void Write(string text)
        {
            lock (gate) { if (log != null) log.WriteLine(text); }
            if (Line != null) Line(text);
        }

        // The build runs powershell -> bash -> cmake/ninja/clang/ps2run: stop the whole tree
        public void Cancel()
        {
            if (process == null || process.HasExited) return;
            Cancelled = true;
            try
            {
                var kill = new ProcessStartInfo("taskkill", "/T /F /PID " + process.Id) { CreateNoWindow = true, UseShellExecute = false };
                Process.Start(kill).WaitForExit(10000);
            }
            catch (Exception) { }
        }
    }
}
