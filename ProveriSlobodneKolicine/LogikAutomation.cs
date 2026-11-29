using System;
using System.Linq;
using System.Threading;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA2;   // Logik je Delphi aplikacija – UIA2 radi pouzdanije od UIA3
using static ProveriSlobodneKolicine.Logger;

namespace ProveriSlobodneKolicine
{
    /// <summary>
    /// Svi koraci nad Logik-om: pokretanje, prijava, prozor Opcije, tab, checkbox, zatvaranje.
    /// Radi samo sa prozorima procesa koji je SAM pokrenuo, pa ne dira druge otvorene Logik-e.
    /// </summary>
    internal sealed class LogikAutomation : IDisposable
    {
        readonly AppConfig cfg;
        readonly UIA2Automation automation = new UIA2Automation();
        Application logik;

        public LogikAutomation(AppConfig cfg) => this.cfg = cfg;

        /// <summary>Ceo tok. Vraća true ako je checkbox morao da se uključi.</summary>
        public bool Pokreni()
        {
            Window main = PokreniIPrijaviSe();          // posle prijave smo već na Dokumentima
            Window opcije = OtvoriOpcije(main);
            IzaberiTab(opcije);

            bool promenjeno = UkljuciCheckboxAkoTreba(opcije);
            ZatvoriOpcije(opcije, sacuvaj: promenjeno);
            return promenjeno;
        }

        // 1. Start Logik-a → glavni prozor → Ctrl+F5 (Dokumenti) → prozor "Prijava" → login
        Window PokreniIPrijaviSe()
        {
            logik = Application.Launch(cfg.LogikPutanja);
            Log("Pokrenut Logik, PID " + logik.ProcessId);

            var main = CekajProzor(w => (w.Name ?? "").Contains("Logik"), 30, "glavni prozor Logika");
            Thread.Sleep(1500);   // da se Delphi prozor do kraja iscrta

            IntPtr h = main.Properties.NativeWindowHandle.Value;
            Win32.ShowWindow(h, Win32.SW_MAXIMIZE);

            // Ponekad Logik još nije spreman pa Ctrl+F5 "propadne" – probamo do 3 puta
            Window prijava = null;
            for (int pokusaj = 1; pokusaj <= 3 && prijava == null; pokusaj++)
            {
                Win32.SetForegroundWindow(h);
                Thread.Sleep(300);
                Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.F5);
                Log(pokusaj == 1 ? "Poslat Ctrl+F5 (Dokumenti)" : $"Ponovo poslat Ctrl+F5 (pokušaj {pokusaj})");

                prijava = Retry.WhileNull(() => NadjiProzor(w => (w.Name ?? "").Contains("Prijava")),
                                          TimeSpan.FromSeconds(10)).Result;
            }
            if (prijava == null)
                throw new TimeoutException("Prozor 'Prijava' se nije pojavio ni posle 3 pokušaja Ctrl+F5.");

            // Redosled polja u Delphi formi: [0] lozinka, [1] korisničko ime; dugme [1] = potvrda
            var polja = prijava.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit));
            var dugmad = prijava.FindAllDescendants(cf => cf.ByControlType(ControlType.Button));
            if (polja.Length < 2 || dugmad.Length < 2)
                throw new InvalidOperationException("Prozor 'Prijava' nema očekivana polja/dugmad.");

            polja[0].AsTextBox().Text = cfg.Lozinka;
            polja[1].AsTextBox().Text = cfg.KorisnickoIme;
            dugmad[1].Click();
            Log($"Prijava kao {cfg.KorisnickoIme}");

            Retry.WhileTrue(() => NadjiProzor(w => (w.Name ?? "").Contains("Prijava")) != null,
                            TimeSpan.FromSeconds(5));
            Thread.Sleep(1000);
            Log("Ulogovan, otvoreni Dokumenti");
            return main;
        }

        // 2. Dugme "Opcije" u toolbaru → čekanje prozora "Opcije"
        Window OtvoriOpcije(Window main)
        {
            Win32.SetForegroundWindow(main.Properties.NativeWindowHandle.Value);
            Thread.Sleep(200);

            Cekaj(() => main.FindFirstDescendant(cf => cf.ByName("Opcije").And(cf.ByControlType(ControlType.Button))),
                  10, "dugme 'Opcije' u toolbaru").Click();

            var dlg = CekajProzor(w => w.Name == "Opcije", 10, "prozor 'Opcije'");
            Log("Otvoren prozor Opcije");
            return dlg;
        }

        // 3. Tab sa checkbox-om – TCM_SETCURFOCUS, da Delphi dobije normalnu promenu taba
        void IzaberiTab(Window dlg)
        {
            IntPtr dlgH = dlg.Properties.NativeWindowHandle.Value;
            if (CheckboxVidljiv(dlgH)) { Log("Tab je već otvoren"); return; }

            // Unutrašnji TPageControl je onaj sa najviše tabova (spoljni ima samo "Opšte")
            var pc = Win32.Deca(dlgH)
                          .Where(k => k.Klasa == "TPageControl")
                          .Select(k => new { k.H, Broj = Win32.Posalji(k.H, Win32.TCM_GETITEMCOUNT) })
                          .OrderByDescending(x => x.Broj)
                          .FirstOrDefault()
                     ?? throw new InvalidOperationException("Nije nađen TPageControl u Opcijama.");
            Log($"Unutrašnji TPageControl ima {pc.Broj} tabova, trenutno izabran {Win32.Posalji(pc.H, Win32.TCM_GETCURSEL)}");

            // Prvo očekivani indeks, pa svi ostali redom dok checkbox ne postane vidljiv
            int prvi = cfg.OcekivaniIndeksTaba;
            var redosled = new[] { prvi }.Concat(Enumerable.Range(0, pc.Broj).Where(i => i != prvi));
            foreach (int i in redosled)
            {
                Win32.Posalji(pc.H, Win32.TCM_SETCURFOCUS, i);
                Thread.Sleep(600);
                if (CheckboxVidljiv(dlgH)) { Log($"Izabran tab {cfg.NazivTaba} (indeks {i})"); return; }
            }

            IspisiKontrole(dlgH);
            throw new InvalidOperationException($"Nisam uspeo da otvorim tab '{cfg.NazivTaba}' (spisak kontrola je u log-u).");
        }

        // 4. Checkbox – vraća true ako je morao da ga uključi
        bool UkljuciCheckboxAkoTreba(Window dlg)
        {
            IntPtr dlgH = dlg.Properties.NativeWindowHandle.Value;
            var cb = NadjiCheckbox(dlgH)
                     ?? throw new InvalidOperationException($"Nije nađen checkbox '{cfg.NazivCheckboxa}'.");

            bool Stiklirano() => Win32.Posalji(cb.H, Win32.BM_GETCHECK) == Win32.BST_CHECKED;

            Log($"Stanje '{cb.Tekst}': {(Stiklirano() ? "štiklirano" : "NIJE štiklirano")}");
            if (Stiklirano()) return false;

            Win32.SetForegroundWindow(dlgH);
            Thread.Sleep(150);
            Win32.PostMessage(cb.H, Win32.BM_CLICK, IntPtr.Zero, IntPtr.Zero);
            Thread.Sleep(500);

            if (!Stiklirano())   // rezerva: pravi klik mišem na kvadratić
            {
                Win32.GetWindowRect(cb.H, out var r);
                Mouse.Click(new System.Drawing.Point(r.Left + 7, (r.Top + r.Bottom) / 2));
                Thread.Sleep(500);
            }
            if (!Stiklirano()) throw new InvalidOperationException("Ne mogu da uključim checkbox.");

            Log("Checkbox uključen");
            return true;
        }

        // 5. "U redu" ako je menjano, inače "Otkaži" (ništa se ne snima)
        void ZatvoriOpcije(Window dlg, bool sacuvaj)
        {
            string dugme = sacuvaj ? "U redu" : "Otkaži";
            Cekaj(() => dlg.FindFirstDescendant(cf => cf.ByName(dugme).And(cf.ByControlType(ControlType.Button))),
                  5, $"dugme '{dugme}'").Click();

            Retry.WhileTrue(() => NadjiProzor(w => w.Name == "Opcije") != null, TimeSpan.FromSeconds(5));
            Log($"Kliknuto {dugme}");
        }

        // ===== Pomoćne =====

        Win32.Kontrola NadjiCheckbox(IntPtr dlgH) =>
            Win32.Deca(dlgH).FirstOrDefault(k => k.Klasa == "TCheckBox" &&
                k.Tekst.Replace("&", "").StartsWith(cfg.NazivCheckboxa, StringComparison.OrdinalIgnoreCase));

        bool CheckboxVidljiv(IntPtr dlgH)
        {
            var cb = NadjiCheckbox(dlgH);
            return cb != null && Win32.IsWindowVisible(cb.H);
        }

        static void IspisiKontrole(IntPtr root)
        {
            Log("---- Win32 kontrole prozora Opcije ----");
            foreach (var k in Win32.Deca(root).Take(400))
                Log($"  {k.Klasa} | '{k.Tekst}' | vidljiv={Win32.IsWindowVisible(k.H)}");
            Log("---------------------------------------");
        }

        /// <summary>Top-level prozor koji pripada SAMO našem Logik procesu.</summary>
        Window NadjiProzor(Func<AutomationElement, bool> uslov)
        {
            foreach (var w in automation.GetDesktop().FindAllChildren(cf => cf.ByControlType(ControlType.Window)))
            {
                try
                {
                    if (w.Properties.ProcessId.ValueOrDefault != logik.ProcessId) continue;
                    if (uslov(w)) return w.AsWindow();
                }
                catch { /* prozor je možda nestao u međuvremenu */ }
            }
            return null;
        }

        Window CekajProzor(Func<AutomationElement, bool> uslov, int sekundi, string opis) =>
            Retry.WhileNull(() => NadjiProzor(uslov), TimeSpan.FromSeconds(sekundi)).Result
            ?? throw new TimeoutException($"Nije se pojavio: {opis}");

        static AutomationElement Cekaj(Func<AutomationElement> nadji, int sekundi, string opis) =>
            Retry.WhileNull(nadji, TimeSpan.FromSeconds(sekundi)).Result
            ?? throw new TimeoutException($"Nije nađeno: {opis}");

        /// <summary>Zatvara Logik koji je ovaj program pokrenuo (ako ne može lepo – Kill).</summary>
        public void Dispose()
        {
            try
            {
                if (logik != null && !logik.HasExited)
                {
                    logik.Close();
                    Thread.Sleep(2000);
                    if (!logik.HasExited) logik.Kill();
                    Log("Logik zatvoren");
                }
            }
            catch (Exception ex) { Log("Greška pri zatvaranju: " + ex.Message); }
            finally
            {
                logik?.Dispose();
                automation.Dispose();
            }
        }
    }
}
