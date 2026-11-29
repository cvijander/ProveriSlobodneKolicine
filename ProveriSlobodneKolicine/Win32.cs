using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace ProveriSlobodneKolicine
{
    /// <summary>
    /// Win32 pomoćne funkcije. Logik je pisan u Delphi-ju, pa UI Automation (UIA2)
    /// ne vidi unutrašnje tabove i checkbox-ove u prozoru "Opcije" – njima se pristupa
    /// direktno preko window handle-ova i poruka (WM_GETTEXT, BM_GETCHECK, TCM_*...).
    /// </summary>
    internal static class Win32
    {
        public const int SW_MAXIMIZE = 3;
        public const int WM_GETTEXT = 0x000D;
        public const int BM_GETCHECK = 0x00F0;
        public const int BM_CLICK = 0x00F5;
        public const int BST_CHECKED = 1;
        public const int TCM_GETITEMCOUNT = 0x1304;
        public const int TCM_GETCURSEL = 0x130B;
        public const int TCM_SETCURFOCUS = 0x1330;

        public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr parent, EnumProc callback, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int max);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, StringBuilder lParam);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        /// <summary>Jedna Win32 kontrola: handle, Delphi klasa (TCheckBox, TPageControl...) i tekst.</summary>
        public class Kontrola
        {
            public IntPtr H;
            public string Klasa = "";
            public string Tekst = "";
        }

        /// <summary>Sve potomke prozora (rekurzivno) sa klasom i tekstom.</summary>
        public static List<Kontrola> Deca(IntPtr root)
        {
            var lista = new List<Kontrola>();
            EnumChildWindows(root, (h, _) =>
            {
                var klasa = new StringBuilder(256);
                GetClassName(h, klasa, klasa.Capacity);
                var tekst = new StringBuilder(512);
                SendMessage(h, WM_GETTEXT, (IntPtr)tekst.Capacity, tekst);
                lista.Add(new Kontrola { H = h, Klasa = klasa.ToString(), Tekst = tekst.ToString() });
                return true;
            }, IntPtr.Zero);
            return lista;
        }

        public static int Posalji(IntPtr h, int poruka, int wParam = 0) =>
            SendMessage(h, poruka, (IntPtr)wParam, IntPtr.Zero).ToInt32();
    }
}
