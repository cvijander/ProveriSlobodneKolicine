# ProveriSlobodneKolicine

Mali Windows alat koji automatski proverava jedno podešavanje u **Logik** ERP programu i vraća ga ako ga je neko isključio.

*English version below.*

## Problem

U Logik-u, u **Dokumenti → Opcije → Opcije dokumenata 1**, postoji opcija **„Samo slobodna količina“**. Kada je uključena, u dokumentima se nudi samo roba koja je stvarno slobodna (nije rezervisana). Ako je neko slučajno isključi, kreću greške u izdavanju robe, a niko to ne primeti odmah.

Ručna provera više puta dnevno je dosadna i lako se zaboravi, pa je to sada posao za program.

## Šta program radi

1. Pokreće Logik i čeka glavni prozor.
2. Šalje **Ctrl+F5** (Dokumenti) i prijavljuje se korisnikom iz `appsettings.json`.
3. Otvara **Opcije** i prebacuje se na tab **Opcije dokumenata 1**.
4. Čita stanje checkbox-a **„Samo slobodna količina“**:
   - uključen → klikne **Otkaži**, ništa se ne menja;
   - isključen → uključi ga i klikne **U redu**.
5. Zatvara Logik koji je sam pokrenuo (drugi otvoreni Logik-i se ne diraju).
6. Svaki korak upisuje u `log.txt` pored exe-a.

Primer loga:

```
2026-11-02 16:55:11 Otvoren prozor Opcije
2026-11-02 16:55:11 Unutrašnji TPageControl ima 5 tabova, trenutno izabran 0
2026-11-02 16:55:12 Izabran tab Opcije dokumenata 1 (indeks 3)
2026-11-02 16:55:12 Stanje 'Samo slobodna količina': NIJE štiklirano
2026-11-02 16:55:12 Checkbox uključen
2026-11-02 16:55:13 Kliknuto U redu
2026-11-02 16:55:13 OK – bilo je odštiklirano, uključeno i sačuvano (U redu).
```

## Zanimljiv deo: Delphi i UI Automation

Logik je Delphi aplikacija. [FlaUI](https://github.com/FlaUI/FlaUI) (UIA2) lepo vidi glavne prozore i dugmad, ali **ne vidi unutrašnje tabove i checkbox-ove** u prozoru Opcije. Zato program za taj deo prelazi na čist Win32:

- `EnumChildWindows` + `GetClassName` / `WM_GETTEXT` da nađe `TPageControl` i `TCheckBox`;
- `TCM_SETCURFOCUS` za promenu taba (Delphi tako dobije „pravu“ promenu taba, sa svim događajima);
- `BM_GETCHECK` / `BM_CLICK` za čitanje i klik na checkbox, uz rezervni pravi klik mišem.

## Podešavanje

1. Napravi `appsettings.json` pored exe-a po uzoru na [`appsettings.example.json`](ProveriSlobodneKolicine/appsettings.example.json):

   ```json
   {
     "LogikPutanja": "C:\\Program Files (x86)\\Logik\\<FOLDER_FIRME>\\firma.exe",
     "KorisnickoIme": "korisnik",
     "Lozinka": "lozinka",
     "NazivCheckboxa": "Samo slobodna",
     "NazivTaba": "Opcije dokumenata 1",
     "OcekivaniIndeksTaba": 3
   }
   ```

   `appsettings.json` je u `.gitignore` – lozinka nikad ne ide na GitHub.

2. Build: Visual Studio 2022+ ili `dotnet build -c Release` (cilj je .NET Framework 4.8).

3. Zakazivanje: u **Task Scheduler**-u napravi zadatak koji pokreće `ProveriSlobodneKolicine.exe` u željena vremena (kod nas 16:55, 17:15 i 17:30 radnim danima). Zadatak mora da radi **dok je korisnik prijavljen** („Run only when user is logged on“), jer program klikće po pravom ekranu.

Izlazni kodovi: `0` OK, `1` već radi druga instanca, `2` greška (detalji u `log.txt`).

## Tehnologije

C# · .NET Framework 4.8 · FlaUI (UIA2) · Win32 API (P/Invoke) · System.Text.Json · Windows Task Scheduler

---

## English

A small Windows tool that checks one setting in the **Logik** ERP (a Delphi desktop app) on a schedule and switches it back on if someone turned it off.

The option **"Samo slobodna količina"** ("free quantity only") makes documents offer only stock that is actually available. If it gets unchecked by accident, wrong items start going out. Instead of checking it by hand several times a day, this program:

1. launches Logik, sends **Ctrl+F5** and logs in with credentials from `appsettings.json`;
2. opens **Options → "Opcije dokumenata 1"**;
3. reads the checkbox: if checked, clicks **Cancel**; if not, checks it and clicks **OK**;
4. closes only the Logik instance it started and logs every step to `log.txt`.

FlaUI (UIA2) handles the main windows and buttons, but the inner tabs and checkboxes of Logik's Options dialog are invisible to UI Automation, so that part is done with raw Win32 messages (`EnumChildWindows`, `TCM_SETCURFOCUS`, `BM_GETCHECK`, `BM_CLICK`).

**Setup:** copy `appsettings.example.json` to `appsettings.json` next to the exe and fill it in (it is git-ignored), build with Visual Studio or `dotnet build -c Release` (.NET Framework 4.8), and schedule the exe in Windows Task Scheduler with "Run only when user is logged on".

## License

[MIT](LICENSE)
