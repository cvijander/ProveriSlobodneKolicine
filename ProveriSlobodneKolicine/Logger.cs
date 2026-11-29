using System;
using System.IO;

namespace ProveriSlobodneKolicine
{
    /// <summary>Jednostavan log: konzola + log.txt pored exe-a.</summary>
    internal static class Logger
    {
        static readonly string LogPath = Path.Combine(AppContext.BaseDirectory, "log.txt");
        static readonly object Brava = new object();

        public static void Log(string poruka)
        {
            string linija = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {poruka}";
            Console.WriteLine(linija);
            lock (Brava)
            {
                try { File.AppendAllText(LogPath, linija + Environment.NewLine); }
                catch { /* log nikad ne sme da obori program */ }
            }
        }
    }
}
