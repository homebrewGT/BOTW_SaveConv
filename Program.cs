using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BOTW_SaveConv
{
    internal static class Program
    {
        [DllImport("kernel32.dll")]
        private static extern bool FreeConsole();

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                if (Environment.OSVersion.Platform == PlatformID.Win32NT) FreeConsole();
                Application.EnableVisualStyles();
                Application.Run(new MainForm());
                return 0;
            }

            // command line: <save folder> [output folder] [--force]
            try
            {
                string[] paths = args.Where(a => a != "--force").ToArray();
                string source = paths[0];
                string output = paths.Length > 1 ? paths[1] : Path.Combine(source, "converted");
                var versions = Converter.DetectVersions(source);
                Console.WriteLine((Converter.IsWiiU(source) ? "Wii U -> Switch" : "Switch -> Wii U") +
                                  ", game version: " + string.Join(", ", versions));
                if (versions.Contains("unknown") && !args.Contains("--force"))
                {
                    Console.WriteLine("Unrecognized game version. Add --force to convert anyway.");
                    return 1;
                }
                Converter.ConvertFolder(source, output);
                Console.WriteLine("Done. Converted save written to " + output);
                return 0;
            }
            catch (Exception e)
            {
                Console.WriteLine("Error: " + e.Message);
                Log(e);
                return 1;
            }
        }

        public static void Log(Exception e)
        {
            try
            {
                File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "BOTW_SaveConv.log"),
                    DateTime.Now + " " + e + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
