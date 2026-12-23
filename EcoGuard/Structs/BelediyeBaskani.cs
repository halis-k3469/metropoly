using System;

namespace EcoGuard.Structs
{
    /// <summary>
    /// Belediye Başkanı ve iç içe SehirEkoEndeksi struct yapısı.
    /// (Müfredat: struct, iç içe struct, private metotlar ve F2 formatlama)
    /// Üye 3 sorumluluk alanı.
    /// </summary>
    public struct BelediyeBaskani
    {
        public string KullaniciAdi;
        public string SehirAdi;
        public int GorevTuru;

        /// <summary>
        /// İç içe struct: Şehrin anlık sürdürülebilirlik ve güvenlik endeksini hesaplar.
        /// </summary>
        public struct SehirEkoEndeksi
        {
            public double YesilSkor;
            public double MutlulukSkor;
            public double GuvenlikSkor;
            public double KarbonCezasi;

            // Private yardımcı metot: sadece struct içinden çağrılabilir
            private double EndeksHesapla()
            {
                double sonuc = (YesilSkor * 0.35) + (MutlulukSkor * 0.35) + (GuvenlikSkor * 0.30) - (KarbonCezasi * 0.25);
                if (sonuc < 0) return 0;
                if (sonuc > 100) return 100;
                return sonuc;
            }

            // Private yorum metodu
            private string EndeksYorumuGetir(double endeks)
            {
                if (endeks >= 85.0) return "Mükemmel (Örnek Eko-Şehir)";
                else if (endeks >= 70.0) return "İyi (Dengeli Sürdürülebilirlik)";
                else if (endeks >= 50.0) return "Orta (İyileştirme Gerekli)";
                else return "Kritik (Acil Eko & Güvenlik Müdahalesi)";
            }

            public double GetEndeksPuani()
            {
                return EndeksHesapla();
            }

            public string RaporMetniOlustur()
            {
                double puan = EndeksHesapla();
                return string.Format("Eko-Güvenlik Endeksi: {0:F2} / 100 — Durum: {1}", puan, EndeksYorumuGetir(puan));
            }
        }

        public string TamKarneOzetiGetir(SehirEkoEndeksi endeks)
        {
            return string.Format("Başkan: {0} | Şehir: {1} | Görev Turu: {2}\r\n{3}",
                KullaniciAdi, SehirAdi, GorevTuru, endeks.RaporMetniOlustur());
        }
    }
}
