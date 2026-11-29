using System;
using System.IO;
using System.Threading;
using FlaUI.Core.Input;
using static ProveriSlobodneKolicine.Logger;

namespace ProveriSlobodneKolicine
{
    /// <summary>
    /// Proverava da li je u Logik-u (Opcije → Opcije dokumenata 1) uključeno
    /// "Samo slobodna količina" i uključuje ga ako nije. Namenjen za Windows Task Scheduler.
    ///
    /// Izlazni kodovi: 0 = OK, 1 = već radi druga instanca, 2 = greška (detalji u log.txt).
    /// </summary>
    internal static class Program
    {
        const int OK = 0, VEC_RADI = 1, GRESKA = 2;

        static int Main()
        {
            using var mutex = new Mutex(true, "ProveriSlobodneKolicine", out bool jedina);
            if (!jedina) { Log("Već radi druga instanca, izlazim."); return VEC_RADI; }

            try
            {
                Log("Start");
                Mouse.MovePixelsPerMillisecond = 20;
                var cfg = AppConfig.Ucitaj(Path.Combine(AppContext.BaseDirectory, "appsettings.json"));

                using var logik = new LogikAutomation(cfg);
                bool promenjeno = logik.Pokreni();

                Log(promenjeno
                    ? "OK – bilo je odštiklirano, uključeno i sačuvano (U redu)."
                    : "OK – već je bilo uključeno, ništa nije menjano (Otkaži).");
                return OK;
            }
            catch (Exception ex)
            {
                Log("GREŠKA: " + ex);
                return GRESKA;
            }
        }
    }
}
