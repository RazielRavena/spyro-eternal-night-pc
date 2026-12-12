// Entry point of the launcher for the Eternal Night PC port.
using System;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("The Legend of Spyro: The Eternal Night - PC port launcher")]
[assembly: System.Reflection.AssemblyProduct("spyro-eternal-night-pc")]
[assembly: System.Reflection.AssemblyVersion("0.4.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.4.0.0")]

namespace SpyroLauncher
{
    static class Program
    {
        // The installer waits for (or closes) a running launcher before it changes files (AppMutex in installer\spyro-en.iss)
        static System.Threading.Mutex running;

        [STAThread]
        static void Main()
        {
            running = new System.Threading.Mutex(false, "SpyroEternalNightPCLauncher");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => Report(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Report(e.ExceptionObject as Exception);

            var state = new GameState(GameState.FindRoot(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/')));
            string language = state.Settings.Get("language", "");
            if (language == "pt") T.Portuguese = true;
            else if (language == "en") T.Portuguese = false;
            Application.Run(new MainForm(state));
            GC.KeepAlive(running);
        }

        static void Report(Exception e)
        {
            MessageBox.Show(e != null ? e.ToString() : "unknown error", "The Eternal Night launcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
