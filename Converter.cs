using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace BOTW_SaveConv
{
    internal static class Converter
    {
        private static readonly string[] Items = ("Item Weap Armo Fire Norm IceA Elec Bomb Anci Anim Obj_ Game Dm_N Dm_A Dm_E Dm_P " +
            "FldO Gano Gian Grea KeyS Kokk Liza Mann Mori Npc_ OctO Octa arro Pict PutR Rema Site TBox TwnO Prie Dye0 Dye1 Map " +
            "Play Oasi Cele Wolf Gata Ston Kaka Soji Hyru Powe Lana Hate Akka Yash Dung BeeH Boar Boko Brig DgnO").Split(' ');

        private static readonly HashSet<string> Hashes = new HashSet<string>(("7B74E117 17E1747B D913B769 69B713D9 B666D246 46D266B6 " +
            "021A6FF2 F26F1A02 FF74960F 0F9674FF 8932285F 5F283289 3B0A289B 9B280A3B 2F95768F 8F76952F 9C6CFD3F 3FFD6C9C BBAC416B " +
            "6B41ACBB CCAB71FD FD71ABCC CBC6B5E4 E4B5C6CB 2CADB0E7 E7B0AD2C A6EB3EF4 F43EEBA6 21D4CFFA FACFD421 22A510D1 D110A522 " +
            "98D10D53 530DD198 55A22047 4720A255 E5A63A33 333AA6E5 BEC65061 6150C6BE BC118370 708311BC 0E9D0E75 750E9D0E").Split(' '));

        private static readonly Dictionary<int, string> Versions = new Dictionary<int, string>
        {
            {0x24E2, "1.0"}, {0x24EE, "1.1"}, {0x2588, "1.2"}, {0x29C0, "1.3"}, {0x3EF8, "1.3.3"},
            {0x471A, "1.4"}, {0x471B, "1.5"}, {0x471E, "1.6"}
        };

        public static bool IsWiiU(string folder)
        {
            string option = Path.Combine(folder, "option.sav");
            if (!File.Exists(option))
                throw new InvalidDataException("option.sav was not found in the selected folder.");
            byte[] h = File.ReadAllBytes(option);
            if (h.Length < 4 || (h[0] == 0) == (h[3] == 0))
                throw new InvalidDataException("option.sav is not a recognized BOTW save.");
            return h[0] == 0;
        }

        // Game versions of all game_data.sav files; "unknown" if not recognized
        public static List<string> DetectVersions(string folder)
        {
            bool wiiU = IsWiiU(folder);
            var found = new List<string>();
            foreach (string file in Directory.GetFiles(folder, "game_data.sav", SearchOption.AllDirectories))
            {
                byte[] d = File.ReadAllBytes(file);
                int id = d.Length < 4 ? 0 : wiiU ? (d[2] << 8) | d[3] : d[0] | (d[1] << 8);
                if (!wiiU && id == 0x2A46) id = 0x29C0;
                if (!wiiU && id == 0x3EF9) id = 0x3EF8;
                string version;
                found.Add(Versions.TryGetValue(id, out version) ? version : "unknown");
            }
            return found.Distinct().ToList();
        }

        public static void ConvertFolder(string source, string output)
        {
            IsWiiU(source);
            source = Path.GetFullPath(source).TrimEnd('\\', '/');
            output = Path.GetFullPath(output).TrimEnd('\\', '/');
            string partial = output + ".partial";
            if (Directory.Exists(partial) || File.Exists(output) ||
                (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any()))
                throw new IOException("The output folder must be new or empty, and no '.partial' folder may be left over.");

            var files = Directory.GetFiles(source, "*", SearchOption.AllDirectories)
                .Select(f => f.Substring(source.Length + 1))
                .Where(f => !f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && !f.EndsWith(".log") &&
                            !f.Split('\\', '/').Any(p => p == "converted" || p == "converted.partial"))
                .ToList();

            foreach (string file in files.Where(f => f.EndsWith(".sav")))
            {
                long length = new FileInfo(Path.Combine(source, file)).Length;
                if (length < 8 || length % 4 != 0)
                    throw new InvalidDataException(file + " has an unexpected size. Nothing was converted.");
            }

            foreach (string file in files)
            {
                string target = Path.Combine(partial, file);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                byte[] data = File.ReadAllBytes(Path.Combine(source, file));
                if (file.EndsWith(".sav"))
                    Convert(data, Path.GetFileName(file).Contains("trackblock"));
                File.WriteAllBytes(target, data);
            }

            if (Directory.Exists(output)) Directory.Delete(output);
            Directory.Move(partial, output);
        }

        private static void Swap(byte[] data, int offset)
        {
            if (offset < data.Length)
                Array.Reverse(data, offset, Math.Min(4, data.Length - offset));
        }

        private static void Convert(byte[] d, bool trackblock)
        {
            int start = 0;
            if (trackblock) // Hero's Path files have a 16-bit value at offset 4
            {
                Array.Reverse(d, 4, 2);
                start = 2;
            }

            for (int h = start; h < d.Length / 4; h++)
            {
                if (Hashes.Contains(BitConverter.ToString(d, h * 4, 4).Replace("-", "")))
                {
                    Swap(d, h * 4);
                    h++;
                }
                else if (!Items.Any(Encoding.UTF8.GetString(d, h * 4, 4).Contains))
                {
                    Swap(d, h * 4);
                }
                else // string: swap the 16 interleaved words that follow
                {
                    h++;
                    for (int i = 0; i < 16; i++)
                        Swap(d, (h + i * 2) * 4);
                    h += 0x1E;
                }
            }
        }
    }
}
