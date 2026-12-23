using System;
using System.IO;
using System.Media;

namespace EcoGuard.Engine
{
    public enum GrafikKalitesi
    {
        Dusuk = 0,
        Orta = 1,
        Yuksek = 2
    }

    /// <summary>
    /// Oyun geneli grafik, ses ve müzik ayarlarını kalıcı olarak yönetir.
    /// Hem Ana Menü (FormGiris) hem de Oyun İçi ESC Menüsü (FormEscMenu) tarafından paylaşılır.
    /// </summary>
    public static class OyunAyarlari
    {
        private static GrafikKalitesi grafik = GrafikKalitesi.Yuksek;
        private static bool sesAcik = true;
        private static bool muzikAcik = true;
        private static bool yuklendi;

        public static event Action AyarlarDegisti;

        public static GrafikKalitesi Grafik
        {
            get { YukleEgerGerekirse(); return grafik; }
            set
            {
                YukleEgerGerekirse();
                if (grafik != value)
                {
                    grafik = value;
                    Kaydet();
                    Bildir();
                }
            }
        }

        public static bool SesAcik
        {
            get { YukleEgerGerekirse(); return sesAcik; }
            set
            {
                YukleEgerGerekirse();
                if (sesAcik != value)
                {
                    sesAcik = value;
                    Kaydet();
                    Bildir();
                }
            }
        }

        public static bool MuzikAcik
        {
            get { YukleEgerGerekirse(); return muzikAcik; }
            set
            {
                YukleEgerGerekirse();
                if (muzikAcik != value)
                {
                    muzikAcik = value;
                    Kaydet();
                    Bildir();
                }
            }
        }

        private static string AyarDosyaYolu
        {
            get
            {
                string klasor = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "EcoGuard");
                return Path.Combine(klasor, "ayarlar.cfg");
            }
        }

        private static void YukleEgerGerekirse()
        {
            if (!yuklendi) Yukle();
        }

        public static void Yukle()
        {
            yuklendi = true;
            try
            {
                string yol = AyarDosyaYolu;
                if (!File.Exists(yol)) return;

                string[] satirlar = File.ReadAllLines(yol);
                foreach (string s in satirlar)
                {
                    string[] p = s.Split('=');
                    if (p.Length != 2) continue;
                    string anahtar = p[0].Trim().ToUpperInvariant();
                    string deger = p[1].Trim();

                    if (anahtar == "GRAFIK")
                    {
                        int g;
                        if (int.TryParse(deger, out g) && g >= 0 && g <= 2)
                        {
                            grafik = (GrafikKalitesi)g;
                        }
                    }
                    else if (anahtar == "SES")
                    {
                        sesAcik = (deger == "1" || deger.Equals("true", StringComparison.OrdinalIgnoreCase));
                    }
                    else if (anahtar == "MUZIK")
                    {
                        muzikAcik = (deger == "1" || deger.Equals("true", StringComparison.OrdinalIgnoreCase));
                    }
                }
            }
            catch
            {
                // Ayar okunamazsa varsayılanlarla devam et
            }
        }

        public static void Kaydet()
        {
            try
            {
                string yol = AyarDosyaYolu;
                string klasor = Path.GetDirectoryName(yol);
                if (!string.IsNullOrEmpty(klasor) && !Directory.Exists(klasor))
                {
                    Directory.CreateDirectory(klasor);
                }

                string icerik = string.Format("GRAFIK={0}\r\nSES={1}\r\nMUZIK={2}\r\n",
                    (int)grafik,
                    sesAcik ? 1 : 0,
                    muzikAcik ? 1 : 0);
                File.WriteAllText(yol, icerik);
            }
            catch
            {
                // Kayıt başarısız olursa oyunu çökertme
            }
        }

        private static void Bildir()
        {
            Action handler = AyarlarDegisti;
            if (handler != null) handler();
        }

        public static void TikSesiCal()
        {
            // Rahatsız edici Windows sistem ding sesi (SystemSounds.Asterisk) kaldırıldı.
            // İleride özel oyun içi yumuşak .wav ses dosyası eklendiğinde buradan çalınacak.
        }

        public static string GrafikMetni(GrafikKalitesi g)
        {
            switch (g)
            {
                case GrafikKalitesi.Dusuk: return "Düşük";
                case GrafikKalitesi.Orta: return "Orta";
                default: return "Yüksek";
            }
        }
    }
}
