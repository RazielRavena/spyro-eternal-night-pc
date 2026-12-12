// Extras from PCSX2's public patch collection (github.com/PCSX2/pcsx2_patches): the file for this game is downloaded on
// the player's request into work\patches, its [sections] become choices, and the chosen ones go to the build
// (build-game.ps1 -Pnach <file> -Sections "a|b"). Patches change the game's code, so a change means building again.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;

namespace SpyroLauncher
{
    class PnachSection
    {
        public string Name = "";
        public string Author = "";
        public string Description = "";
        public int Lines;
    }

    static class Pnach
    {
        public const string Collection = "https://raw.githubusercontent.com/PCSX2/pcsx2_patches/main/patches/";

        public static string FileName(GameState state) { return state.Info.Serial + "_" + state.Info.Crc + ".pnach"; }
        public static string LocalPath(GameState state) { return Path.Combine(state.Work, Path.Combine("patches", FileName(state))); }

        // Downloads the game's file; returns false when the collection has none (HTTP 404)
        public static bool Download(GameState state)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2 on .NET Framework 4.x
            using (var web = new WebClient())
            {
                web.Encoding = Encoding.UTF8;
                web.Headers[HttpRequestHeader.UserAgent] = "spyro-eternal-night-pc launcher";
                string text;
                try { text = web.DownloadString(Collection + FileName(state)); }
                catch (WebException e)
                {
                    var response = e.Response as HttpWebResponse;
                    if (response != null && response.StatusCode == HttpStatusCode.NotFound) return false;
                    throw;
                }
                string path = LocalPath(state);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, text, new UTF8Encoding(false));
                return true;
            }
        }

        // The [sections] of a patch file with their author and description lines
        public static List<PnachSection> Sections(string path)
        {
            var list = new List<PnachSection>();
            if (!File.Exists(path)) return list;
            PnachSection current = null;
            foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                string line = raw.Trim();
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    current = new PnachSection { Name = line.Substring(1, line.Length - 2).Trim() };
                    list.Add(current);
                    continue;
                }
                if (current == null) continue;
                int eq = line.IndexOf('=');
                if (eq < 0) continue;
                string key = line.Substring(0, eq).Trim().ToLowerInvariant(), value = line.Substring(eq + 1).Trim();
                if (key == "author") current.Author = value;
                else if (key == "description" || key == "comment") current.Description = current.Description.Length > 0 ? current.Description + " " + value : value;
                else if (key == "patch") current.Lines++;
            }
            return list;
        }

        // launcher.ini keeps the chosen sections as "a|b"
        public static string[] Split(string joined)
        {
            var list = new List<string>();
            foreach (string s in (joined ?? "").Split('|')) if (s.Trim().Length > 0) list.Add(s.Trim());
            return list.ToArray();
        }
    }
}
