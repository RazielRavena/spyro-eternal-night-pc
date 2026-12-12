// Reads which program a PS2 disc image boots (the BOOT2 line of SYSTEM.CNF) straight from its ISO 9660 file system,
// so the launcher can tell the player at once when they picked another game or another region.
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace SpyroLauncher
{
    static class DiscImage
    {
        const int Sector = 2048;

        // The boot program, for example "SLUS_216.07"; throws with a readable reason when the file is not a PS2 disc image
        public static string BootProgram(string path)
        {
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                byte[] pvd = ReadAt(f, 16L * Sector, Sector);
                if (pvd[0] != 1 || Encoding.ASCII.GetString(pvd, 1, 5) != "CD001")
                    throw new InvalidDataException("no ISO 9660 file system (sector 16 is not a primary volume descriptor)");
                uint rootLba = BitConverter.ToUInt32(pvd, 156 + 2);
                uint rootSize = BitConverter.ToUInt32(pvd, 156 + 10);
                if (rootSize == 0 || rootSize > 1024 * 1024) throw new InvalidDataException("the root directory is not readable");
                byte[] root = ReadAt(f, (long)rootLba * Sector, (int)rootSize);

                int pos = 0;
                while (pos < root.Length)
                {
                    int len = root[pos];
                    if (len == 0)
                    {
                        pos = (pos / Sector + 1) * Sector;   // records do not cross sectors: the rest of this one is padding
                        continue;
                    }
                    if (pos + 33 > root.Length) break;
                    int nameLen = root[pos + 32];
                    string name = Encoding.ASCII.GetString(root, pos + 33, Math.Min(nameLen, root.Length - pos - 33));
                    if (name.Equals("SYSTEM.CNF;1", StringComparison.OrdinalIgnoreCase))
                    {
                        uint lba = BitConverter.ToUInt32(root, pos + 2);
                        uint size = BitConverter.ToUInt32(root, pos + 10);
                        string cnf = Encoding.ASCII.GetString(ReadAt(f, (long)lba * Sector, (int)Math.Min(size, 4096u)));
                        Match m = Regex.Match(cnf, @"BOOT2\s*=\s*cdrom0:\\?([^;\s]+)", RegexOptions.IgnoreCase);
                        if (!m.Success) throw new InvalidDataException("SYSTEM.CNF has no BOOT2 line (not a PS2 game disc)");
                        return m.Groups[1].Value.ToUpperInvariant();
                    }
                    pos += len;
                }
                throw new InvalidDataException("no SYSTEM.CNF in the root folder (not a PS2 game disc)");
            }
        }

        static byte[] ReadAt(FileStream f, long offset, int count)
        {
            if (offset + count > f.Length) throw new InvalidDataException("the file ends early (is it a whole disc image?)");
            var buffer = new byte[count];
            f.Seek(offset, SeekOrigin.Begin);
            int done = 0;
            while (done < count)
            {
                int n = f.Read(buffer, done, count - done);
                if (n <= 0) throw new InvalidDataException("the file ends early");
                done += n;
            }
            return buffer;
        }
    }
}
