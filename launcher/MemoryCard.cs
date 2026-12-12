// The game's memory card: one 8 MB card file (games\<name>\<name>.ps2), the same format PCSX2 uses for its .ps2 cards.
// Backups go to work\saves with the date in the name.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SpyroLauncher
{
    static class MemoryCard
    {
        const string Magic = "Sony PS2 Memory Card Format ";

        public static string CardPath(GameState state) { return Path.Combine(state.GameDir, state.Info.Name + ".ps2"); }
        public static string BackupDir(GameState state) { return Path.Combine(state.Work, "saves"); }

        // A PS2 memory card image starts with the format's signature (the runtime's cards and PCSX2's .ps2 files both do)
        public static bool IsCard(string path)
        {
            try
            {
                using (var f = File.OpenRead(path))
                {
                    if (f.Length < 1024 * 1024) return false;
                    var head = new byte[Magic.Length];
                    return f.Read(head, 0, head.Length) == head.Length && Encoding.ASCII.GetString(head) == Magic;
                }
            }
            catch (Exception) { return false; }
        }

        public static string Backup(GameState state)
        {
            string card = CardPath(state);
            if (!File.Exists(card)) return null;
            Directory.CreateDirectory(BackupDir(state));
            string target = Path.Combine(BackupDir(state), state.Info.Name + "-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".ps2");
            File.Copy(card, target, false);
            return target;
        }

        // Puts another card in place of the game's; the current one is backed up first. Returns that backup (or null).
        public static string Replace(GameState state, string source)
        {
            if (!IsCard(source)) throw new InvalidDataException(T.Get("notACard"));
            string before = Backup(state);
            Directory.CreateDirectory(state.GameDir);
            File.Copy(source, CardPath(state), true);
            return before;
        }

        public static List<string> Backups(GameState state)
        {
            var list = new List<string>();
            if (Directory.Exists(BackupDir(state))) list.AddRange(Directory.GetFiles(BackupDir(state), "*.ps2"));
            list.Sort();
            list.Reverse();
            return list;
        }
    }
}
