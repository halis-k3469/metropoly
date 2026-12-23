using System;
using System.Windows.Forms;
using EcoGuard.Forms;

namespace EcoGuard
{
    internal static class Program
    {
        /// <summary>
        /// Uygulamanın ana giriş noktasıdır (Klasik WinForms başlatıcısı).
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.DpiUnawareGdiScaled);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new FormGiris());
        }
    }
}
