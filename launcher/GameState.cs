// Where things are and what state the port is in. The launcher sits in the project root (the repository, or the
// folder the installer made): scripts\build-game.ps1, game\game.json and work\recomp (ps2-native-recomp with the fixes).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace SpyroLauncher
{
    class GameInfo
    {
        public string Name = "SpyroEternalNight";
        public string Title = "The Legend of Spyro: The Eternal Night";
        public string Serial = "SLUS-21607";
        public string Elf = "SLUS_216.07";
        public string Crc = "B80CE8EC";

        // game.json is flat and written by us: a regex per field is enough (no JSON library in .NET Framework's core)
        public static GameInfo Load(string path)
        {
            var info = new GameInfo();
            if (!File.Exists(path)) return info;
            string text = File.ReadAllText(path);
            info.Name = Field(text, "name", info.Name);
            info.Title = Field(text, "title", info.Title);
            info.Serial = Field(text, "serial", info.Serial);
            info.Elf = Field(text, "elf", info.Elf);
            info.Crc = Field(text, "crc", info.Crc);
            return info;
        }

        static string Field(string json, string key, string fallback)
        {
            Match m = Regex.Match(json, "\"" + key + "\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : fallback;
        }
    }

    // work\launcher.ini: key=value lines (the disc image, the language, and in stage 3 the video and patch options)
    class Settings
    {
        readonly string path;
        readonly Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public Settings(string path)
        {
            this.path = path;
            if (!File.Exists(path)) return;
            foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
            {
                int eq = line.IndexOf('=');
                if (eq > 0 && !line.TrimStart().StartsWith("#")) values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
        }

        public string Get(string key, string fallback)
        {
            string v;
            return values.TryGetValue(key, out v) && v.Length > 0 ? v : fallback;
        }

        public void Set(string key, string value)
        {
            values[key] = value ?? "";
            var lines = new List<string> { "# The Eternal Night launcher settings" };
            foreach (var pair in values) lines.Add(pair.Key + "=" + pair.Value);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllLines(path, lines.ToArray(), new UTF8Encoding(false));
        }
    }

    class GameState
    {
        public readonly string Root, Work, Recomp, Script, GameDir;
        public readonly GameInfo Info;
        public readonly Settings Settings;

        public GameState(string root)
        {
            Root = root;
            Work = Path.Combine(root, "work");
            Recomp = Path.Combine(Work, "recomp");
            Script = Path.Combine(root, Path.Combine("scripts", "build-game.ps1"));
            Info = GameInfo.Load(Path.Combine(root, Path.Combine("game", "game.json")));
            GameDir = Path.Combine(Recomp, Path.Combine("games", Info.Name));
            Settings = new Settings(Path.Combine(Work, "launcher.ini"));
        }

        // The launcher may run from the project root or from a build folder under it: look upwards for scripts\build-game.ps1
        public static string FindRoot(string start)
        {
            for (string dir = start; dir != null; dir = Path.GetDirectoryName(dir))
            {
                if (File.Exists(Path.Combine(dir, Path.Combine("scripts", "build-game.ps1")))) return dir;
                if (Path.GetPathRoot(dir) == dir) break;
            }
            return start;
        }

        public bool Prepared { get { return File.Exists(Path.Combine(Recomp, ".spyro-prepared")) && File.Exists(Script); } }
        public string Exe { get { return Path.Combine(Recomp, Path.Combine("build", Path.Combine("native-" + Info.Name, "ps2run.exe"))); } }
        public string PatchedElf { get { return Path.Combine(GameDir, Path.Combine("patched", Info.Elf)); } }
        public string DiscCopy { get { return Path.Combine(GameDir, "disc.iso"); } }
        public bool Installed { get { return File.Exists(Exe) && File.Exists(PatchedElf) && File.Exists(DiscCopy); } }

        // The disc image for a rebuild: the one the player chose, else the copy the build keeps in the game folder
        public string ImageForRebuild()
        {
            string chosen = Settings.Get("iso", "");
            if (chosen.Length > 0 && File.Exists(chosen)) return chosen;
            return File.Exists(DiscCopy) ? DiscCopy : null;
        }

        // Graphics (VU1) programs ps2run recorded since the game was last built: "Make it faster" compiles them in
        public int RecordedPrograms()
        {
            string dir = Path.Combine(GameDir, "vu1");
            if (!Directory.Exists(dir) || !File.Exists(Exe)) return 0;
            DateTime built = File.GetLastWriteTimeUtc(Exe);
            int count = 0;
            foreach (string file in Directory.GetFiles(dir, "*.bin"))
                if (File.GetLastWriteTimeUtc(file) > built) count++;
            return count;
        }

        public string KeysPath { get { return Path.Combine(GameDir, "keys.ini"); } }

        // The extras chosen in Options and the ones the game was last built with ("a|b"); a difference means building again
        public string ChosenPatches { get { return Settings.Get("patches", ""); } }
        public bool PatchesPending { get { return Installed && ChosenPatches != Settings.Get("built_patches", ""); } }

        // The same start line build-game.ps1 writes to work\play.cmd (paths relative to work\recomp), plus the launcher's options
        public string PlayArguments()
        {
            string g = "games\\" + Info.Name;
            var args = new StringBuilder();
            args.AppendFormat("\"{0}\\patched\\{1}\" --disc \"{0}\\disc.iso\" ", g, Info.Elf);
            args.Append(Settings.Get("fullscreen", "0") == "1" ? "--fullscreen" : "--window");
            args.AppendFormat(" --game-dir \"{0}\" --memcard \"{0}\\{1}.ps2\"", g, Info.Name);
            if (Settings.Get("widescreen", "0") == "1") args.Append(" --widescreen");
            if (File.Exists(Path.Combine(GameDir, "patches.txt"))) args.AppendFormat(" --patches \"{0}\\patches.txt\"", g);
            return args.ToString();
        }

        // PS2_* switches for the run: the console processor's extra time (for the 60 FPS patch)
        public Dictionary<string, string> PlayEnvironment()
        {
            var env = new Dictionary<string, string>();
            string speed = Settings.Get("ee_speed", "100");
            if (speed != "100") env["PS2_EE_SPEED"] = speed;
            return env;
        }
    }
}
