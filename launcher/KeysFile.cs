// keys.ini in the game folder: the runtime's own settings file for keys and picture (ps2-native-recomp host/keymap.cpp).
// The runtime starts from its defaults and applies the lines it finds, so a file with only some lines works too; when the
// file is missing it writes one with every default and its explanations. The launcher changes single "name = value"
// lines and keeps everything else (comments, keys the player typed) as it is.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace SpyroLauncher
{
    class KeysFile
    {
        // The buttons the launcher shows, in order, with the runtime's defaults
        public static readonly string[][] Buttons =
        {
            new[] { "dpad_up", "Up" }, new[] { "dpad_down", "Down" }, new[] { "dpad_left", "Left" }, new[] { "dpad_right", "Right" },
            new[] { "left_up", "W" }, new[] { "left_down", "S" }, new[] { "left_left", "A" }, new[] { "left_right", "D" },
            new[] { "right_up", "I" }, new[] { "right_down", "K" }, new[] { "right_left", "J" }, new[] { "right_right", "L" },
            new[] { "cross", "Space, Enter, Keypad Enter" }, new[] { "circle", "E, Middle Mouse" },
            new[] { "square", "Left Mouse" }, new[] { "triangle", "Right Mouse" },
            new[] { "l1", "Left Shift, Mouse X2" }, new[] { "r1", "F" }, new[] { "l2", "Q" }, new[] { "r2", "R" },
            new[] { "l3", "X" }, new[] { "r3", "C" }, new[] { "start", "Esc" }, new[] { "select", "Tab, Backspace" },
        };

        public static readonly string[] Looks = { "sharp_edges", "sharp", "crisp", "crisp_edges", "soft", "soft_edges" };
        public static readonly string[] Sharp2d = { "soft", "sharp", "sharpest" };

        readonly string path;
        List<string> lines = new List<string>();

        public KeysFile(string path)
        {
            this.path = path;
            if (File.Exists(path)) lines = new List<string>(File.ReadAllLines(path, Encoding.UTF8));
        }

        public bool Exists { get { return File.Exists(path); } }

        static bool Comment(string line)
        {
            string t = line.TrimStart();
            return t.StartsWith("#") || t.StartsWith(";");
        }

        // The runtime reads the last active line of a name (squashed: case, spaces and underscores do not count)
        static string Squash(string text) { return Regex.Replace(text.ToLowerInvariant(), "[^a-z0-9]", ""); }

        int Active(string name)
        {
            int found = -1;
            for (int i = 0; i < lines.Count; i++)
            {
                if (Comment(lines[i])) continue;
                int eq = lines[i].IndexOf('=');
                if (eq > 0 && Squash(lines[i].Substring(0, eq)) == Squash(name)) found = i;
            }
            return found;
        }

        public string Get(string name, string fallback)
        {
            int i = Active(name);
            if (i < 0) return fallback;
            string v = lines[i].Substring(lines[i].IndexOf('=') + 1).Trim();
            return v.Length > 0 ? v : fallback;
        }

        // Replaces the active line, else adds one after a commented-out example ("# scale = 1") or at the end
        public void Set(string name, string value)
        {
            string text = name + " = " + value;
            int i = Active(name);
            if (i >= 0) { lines[i] = text; return; }
            for (int j = 0; j < lines.Count; j++)
            {
                if (!Comment(lines[j])) continue;
                string t = lines[j].TrimStart('#', ';', ' ', '\t');
                int eq = t.IndexOf('=');
                if (eq > 0 && Squash(t.Substring(0, eq)) == Squash(name) && t.Substring(0, eq).Trim().IndexOf(' ') < 0)
                {
                    lines.Insert(j + 1, text);
                    return;
                }
            }
            if (lines.Count == 0) lines.Add("# keys.ini, written by the launcher: every line missing here keeps the game's default. Delete the file to get the full one with explanations.");
            lines.Add(text);
        }

        // Back to the runtime's own default: the active line becomes a comment
        public void Unset(string name)
        {
            int i;
            while ((i = Active(name)) >= 0) lines[i] = "# " + lines[i].TrimStart();
        }

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllLines(path, lines.ToArray(), new UTF8Encoding(false));
        }

        public static string Default(string button)
        {
            foreach (string[] b in Buttons) if (b[0] == button) return b[1];
            return "none";
        }

        // ----- the name keys.ini uses for a key the player pressed (SDL scancode names, by the key's place) -----

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern short GetKeyState(int key);
        static bool Down(int vk) { return (GetKeyState(vk) & 0x8000) != 0; }

        // Keys of the program itself (quick menu, picture look, quick save and load, problem report, full screen)
        public static readonly Keys[] Reserved = { Keys.F1, Keys.F2, Keys.F5, Keys.F8, Keys.F9, Keys.F11 };

        public static string KeyName(Keys key)
        {
            if (key >= Keys.A && key <= Keys.Z) return key.ToString();
            if (key >= Keys.D0 && key <= Keys.D9) return ((int)(key - Keys.D0)).ToString();
            if (key >= Keys.NumPad0 && key <= Keys.NumPad9) return "Keypad " + (int)(key - Keys.NumPad0);
            if (key >= Keys.F1 && key <= Keys.F12) return "F" + (1 + (int)(key - Keys.F1));
            switch (key)
            {
                case Keys.ShiftKey: case Keys.LShiftKey: case Keys.RShiftKey:
                    return Down(0xA1) && !Down(0xA0) ? "Right Shift" : "Left Shift";
                case Keys.ControlKey: case Keys.LControlKey: case Keys.RControlKey:
                    return Down(0xA3) && !Down(0xA2) ? "Right Ctrl" : "Left Ctrl";
                case Keys.Menu: case Keys.LMenu: case Keys.RMenu:
                    return Down(0xA5) && !Down(0xA4) ? "Right Alt" : "Left Alt";
                case Keys.Space: return "Space";
                case Keys.Return: return "Enter";
                case Keys.Escape: return "Esc";
                case Keys.Tab: return "Tab";
                case Keys.Back: return "Backspace";
                case Keys.Up: return "Up";
                case Keys.Down: return "Down";
                case Keys.Left: return "Left";
                case Keys.Right: return "Right";
                case Keys.Insert: return "Insert";
                case Keys.Delete: return "Delete";
                case Keys.Home: return "Home";
                case Keys.End: return "End";
                case Keys.PageUp: return "PageUp";
                case Keys.PageDown: return "PageDown";
                case Keys.CapsLock: return "CapsLock";
                // punctuation and the keypad's operators have names without letters or digits, which keys.ini cannot hold apart
            }
            return null;
        }

        public static string MouseName(MouseButtons button)
        {
            switch (button)
            {
                case MouseButtons.Left: return "Left Mouse";
                case MouseButtons.Right: return "Right Mouse";
                case MouseButtons.Middle: return "Middle Mouse";
                case MouseButtons.XButton1: return "Mouse X1";
                case MouseButtons.XButton2: return "Mouse X2";
            }
            return null;
        }
    }
}
