using System;
using System.IO;
using System.Text.Json;

namespace ProveriSlobodneKolicine
{
    /// <summary>
    /// Podešavanja iz appsettings.json (fajl stoji pored exe-a i NE ide na GitHub).
    /// Šablon je appsettings.example.json.
    /// </summary>
    public class AppConfig
    {
        /// <summary>Puna putanja do Logik exe-a (npr. C:\Program Files (x86)\Logik\...\firma.exe).</summary>
        public string LogikPutanja { get; set; } = "";

        public string KorisnickoIme { get; set; } = "";
        public string Lozinka { get; set; } = "";

        /// <summary>Tekst kojim počinje checkbox koji proveravamo.</summary>
        public string NazivCheckboxa { get; set; } = "Samo slobodna";

        /// <summary>Naziv taba u prozoru Opcije na kome je checkbox (koristi se za log).</summary>
        public string NazivTaba { get; set; } = "Opcije dokumenata 1";

        /// <summary>Indeks taba koji se proba prvi; ako nije taj, probaju se svi redom.</summary>
        public int OcekivaniIndeksTaba { get; set; } = 3;

        public static AppConfig Ucitaj(string putanja)
        {
            if (!File.Exists(putanja))
                throw new FileNotFoundException(
                    "Nema appsettings.json pored exe-a. Napravi ga po uzoru na appsettings.example.json.", putanja);

            var cfg = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(putanja))
                      ?? throw new InvalidOperationException("appsettings.json nije ispravan JSON.");

            cfg.Proveri();
            return cfg;
        }

        void Proveri()
        {
            if (string.IsNullOrWhiteSpace(LogikPutanja))
                throw new InvalidOperationException("U appsettings.json nije podešen 'LogikPutanja'.");
            if (!File.Exists(LogikPutanja))
                throw new FileNotFoundException("Logik exe ne postoji na zadatoj putanji.", LogikPutanja);
            if (string.IsNullOrWhiteSpace(KorisnickoIme))
                throw new InvalidOperationException("U appsettings.json nije podešeno 'KorisnickoIme'.");
            if (string.IsNullOrWhiteSpace(NazivCheckboxa))
                throw new InvalidOperationException("'NazivCheckboxa' ne sme biti prazan.");
        }
    }
}
