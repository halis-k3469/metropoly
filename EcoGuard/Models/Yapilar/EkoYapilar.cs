using System;
using System.Drawing;

namespace EcoGuard.Models.Yapilar
{
    /// <summary>
    /// Harita karelerine inşa edilebilen gerçek kentsel binalar (Ev, Apartman, Hizmet, Fabrika, Park).
    /// Güneş, Rüzgar, Su ve Elektrik yapı olmaktan çıkarılmış; şehir şebekesi/doğal kaynak olarak üst çubuğa taşınmıştır.
    /// Üye 2 sorumluluk alanı.
    /// </summary>
    public class MustakilEv : Yapi
    {
        private bool akilliSayacAktif;

        public MustakilEv(int satir, int sutun)
            : base("Müstakil Eko-Ev", "EV", BinaKategorisi.Konut, satir, sutun,
                  550, 30, 1, Color.FromArgb(46, 134, 193))
        {
            BoyutSatir = 1;
            BoyutSutun = 1;
            akilliSayacAktif = false;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava)
        {
            double tuketim = -8.0 * Seviye;
            if (akilliSayacAktif) tuketim *= 0.75;
            return tuketim * VerimCarpani();
        }

        public override double SuDengesiHesapla(HavaDurumu hava)
        {
            double tuketim = -7.0 * Seviye;
            if (akilliSayacAktif) tuketim *= 0.80;
            return tuketim * VerimCarpani();
        }

        public override double KarbonEtkisiHesapla(HavaDurumu hava)
        {
            return 2.5 * Seviye * VerimCarpani();
        }

        public override double GelirHesapla()
        {
            return 135.0 * Seviye * VerimCarpani();
        }

        public override int NufusKapasitesiHesapla()
        {
            return DevreDisiMi ? 0 : 30 * Seviye;
        }

        public override double MutlulukEtkisiHesapla()
        {
            return (DevreDisiMi ? -4.0 : (3.5 + (akilliSayacAktif ? 2.0 : 0.0))) + SuMutlulukCezasi();
        }

        public string AkilliSayacAktifEt()
        {
            akilliSayacAktif = true;
            return string.Format("{0}: Evde akıllı elektrik/su sayacı aktif edildi (%25 tasarruf).", Kod);
        }

        public override string OzelEylemCalistir()
        {
            return AkilliSayacAktifEt();
        }
    }

    public class EkoApartman : Yapi
    {
        private bool catiIzolasyonuVar;

        public EkoApartman(int satir, int sutun)
            : base("Yeşil Apartman Sitesi", "APARTMAN", BinaKategorisi.Konut, satir, sutun,
                  950, 55, 1, Color.FromArgb(31, 97, 141))
        {
            BoyutSatir = 2;
            BoyutSutun = 1;
            catiIzolasyonuVar = false;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava)
        {
            double tuketim = -15.0 * Seviye;
            if (catiIzolasyonuVar) tuketim *= 0.78;
            return tuketim * VerimCarpani();
        }

        public override double SuDengesiHesapla(HavaDurumu hava)
        {
            double tuketim = -13.0 * Seviye;
            if (catiIzolasyonuVar) tuketim *= 0.82;
            return tuketim * VerimCarpani();
        }

        public override double KarbonEtkisiHesapla(HavaDurumu hava)
        {
            double k = 5.0 * Seviye;
            if (catiIzolasyonuVar) k *= 0.70;
            return k * VerimCarpani();
        }

        public override double GelirHesapla()
        {
            return 250.0 * Seviye * VerimCarpani();
        }

        public override int NufusKapasitesiHesapla()
        {
            return DevreDisiMi ? 0 : 75 * Seviye;
        }

        public override double MutlulukEtkisiHesapla()
        {
            return (DevreDisiMi ? -6.0 : (4.0 + (catiIzolasyonuVar ? 2.5 : 0.0))) + SuMutlulukCezasi();
        }

        public string CatiIzolasyonuYap()
        {
            catiIzolasyonuVar = true;
            return string.Format("{0}: Apartman ısı ve yağmur suyu izolasyonu tamamlandı!", Kod);
        }

        public override string OzelEylemCalistir()
        {
            return CatiIzolasyonuYap();
        }
    }

    public class Gokdelen : Yapi
    {
        private bool akilliCepheAktif;

        public Gokdelen(int satir, int sutun)
            : base("Eko-Gökdelen Rezidans", "GÖKDELEN", BinaKategorisi.Konut, satir, sutun,
                  1600, 95, 2, Color.FromArgb(52, 152, 219))
        {
            BoyutSatir = 2;
            BoyutSutun = 2;
            akilliCepheAktif = false;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava)
        {
            double tuketim = -28.0 * Seviye;
            if (akilliCepheAktif) tuketim *= 0.72;
            return tuketim * VerimCarpani();
        }

        public override double SuDengesiHesapla(HavaDurumu hava)
        {
            double tuketim = -24.0 * Seviye;
            if (akilliCepheAktif) tuketim *= 0.78;
            return tuketim * VerimCarpani();
        }

        public override double KarbonEtkisiHesapla(HavaDurumu hava)
        {
            double k = 7.5 * Seviye;
            if (akilliCepheAktif) k *= 0.65;
            return k * VerimCarpani();
        }

        public override double GelirHesapla()
        {
            return 480.0 * Seviye * VerimCarpani();
        }

        public override int NufusKapasitesiHesapla()
        {
            return DevreDisiMi ? 0 : 180 * Seviye;
        }

        public override double MutlulukEtkisiHesapla()
        {
            return (DevreDisiMi ? -9.0 : (6.5 + (akilliCepheAktif ? 3.0 : 0.0))) + SuMutlulukCezasi();
        }

        public override string OzelEylemCalistir()
        {
            akilliCepheAktif = true;
            return string.Format("{0}: Akıllı cam cephe ve gri su geri dönüşümü aktif edildi!", Kod);
        }
    }

    public class SaglikVeEgitimMerkezi : Yapi
    {
        public SaglikVeEgitimMerkezi(int satir, int sutun)
            : base("Okul & Sağlık Merkezi", "OKUL/KLİNİK", BinaKategorisi.Hizmet, satir, sutun,
                  850, 50, 2, Color.FromArgb(14, 116, 144))
        {
            BoyutSatir = 3;
            BoyutSutun = 2;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava) { return -10.0 * Seviye * VerimCarpani(); }
        public override double SuDengesiHesapla(HavaDurumu hava) { return -8.0 * Seviye * VerimCarpani(); }
        public override double KarbonEtkisiHesapla(HavaDurumu hava) { return -3.0 * Seviye * VerimCarpani(); }
        public override double GelirHesapla() { return 60.0 * Seviye * VerimCarpani(); }
        public override int NufusKapasitesiHesapla() { return 0; }
        public override double MutlulukEtkisiHesapla() { return (DevreDisiMi ? -6.0 : 8.5 * Seviye) + SuMutlulukCezasi(); }

        public string CevreSemineriDuzenle()
        {
            Onar(15);
            return string.Format("{0}: Vatandaşlara sıfır atık ve tasarruf semineri verildi (+15 Dayanıklılık).", Kod);
        }

        public override string OzelEylemCalistir() { return CevreSemineriDuzenle(); }
    }

    public class SehirParki : Yapi
    {
        private int ekFidanSayisi;

        public SehirParki(int satir, int sutun)
            : base("Sosyal Yaşam Parkı", "PARK", BinaKategorisi.YesilAlan, satir, sutun,
                  450, 20, 2, Color.FromArgb(39, 174, 96))
        {
            BoyutSatir = 2;
            BoyutSutun = 2;
            ekFidanSayisi = 0;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava) { return -2.0 * VerimCarpani(); }
        public override double SuDengesiHesapla(HavaDurumu hava)
        {
            return (hava == HavaDurumu.Yagmurlu ? 2.0 : -3.0) * VerimCarpani();
        }
        public override double KarbonEtkisiHesapla(HavaDurumu hava)
        {
            return -(14.0 * Seviye + ekFidanSayisi * 1.5) * VerimCarpani();
        }
        public override double GelirHesapla() { return 20.0 * Seviye; }
        public override int NufusKapasitesiHesapla() { return 0; }
        public override double MutlulukEtkisiHesapla() { return (6.0 * Seviye) + (ekFidanSayisi * 0.5); }

        public string FidanDikimKampanyasi()
        {
            ekFidanSayisi += 2;
            return string.Format("{0}: Sosyal parkta fidan kampanyası tamamlandı (Ek ağaç: {1}).", Kod, ekFidanSayisi);
        }

        public override string OzelEylemCalistir() { return FidanDikimKampanyasi(); }
    }

    public class GeriDonusumMerkezi : Yapi
    {
        public GeriDonusumMerkezi(int satir, int sutun)
            : base("Geri Dönüşüm Tesisi", "DÖNÜŞÜM", BinaKategorisi.Hizmet, satir, sutun,
                  800, 45, 2, Color.FromArgb(20, 143, 119))
        {
            BoyutSatir = 2;
            BoyutSutun = 2;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava) { return -7.0 * Seviye * VerimCarpani(); }
        public override double SuDengesiHesapla(HavaDurumu hava) { return -4.0 * Seviye * VerimCarpani(); }
        public override double KarbonEtkisiHesapla(HavaDurumu hava) { return -12.0 * Seviye * VerimCarpani(); }
        public override double GelirHesapla() { return 120.0 * Seviye * VerimCarpani(); }
        public override int NufusKapasitesiHesapla() { return 0; }
        public override double MutlulukEtkisiHesapla() { return 4.5 + SuMutlulukCezasi(); }

        public string AtikAyristirmaSeferi()
        {
            Onar(10);
            return string.Format("{0}: Mahalle bazlı geri dönüşüm toplama seferi tamamlandı.", Kod);
        }

        public override string OzelEylemCalistir() { return AtikAyristirmaSeferi(); }
    }

    public class SanayiTesisi : Yapi
    {
        private bool bacaFiltresiVar;

        public SanayiTesisi(int satir, int sutun)
            : base("Üretim Fabrikası", "FABRİKA", BinaKategorisi.Sanayi, satir, sutun,
                  1100, 65, 2, Color.FromArgb(100, 116, 139))
        {
            BoyutSatir = 3;
            BoyutSutun = 3;
            bacaFiltresiVar = false;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava) { return -20.0 * Seviye * VerimCarpani(); }
        public override double SuDengesiHesapla(HavaDurumu hava) { return -14.0 * Seviye * VerimCarpani(); }
        public override double KarbonEtkisiHesapla(HavaDurumu hava)
        {
            double karbon = 22.0 * Seviye;
            if (bacaFiltresiVar) karbon *= 0.55;
            return karbon * VerimCarpani();
        }
        public override double GelirHesapla() { return 360.0 * Seviye * VerimCarpani(); }
        public override int NufusKapasitesiHesapla() { return 0; }
        public override double MutlulukEtkisiHesapla() { return (bacaFiltresiVar ? -2.5 : -7.0) + SuMutlulukCezasi(); }

        public string BacaFiltresiTak()
        {
            bacaFiltresiVar = true;
            return string.Format("{0}: Fabrikaya HEPA baca filtresi takıldı! Karbon salımı %45 düştü.", Kod);
        }

        public override string OzelEylemCalistir() { return BacaFiltresiTak(); }
    }

    /// <summary>
    /// Yer altı su boru hattına basınçlı su sağlayan Su Kaynağı / Pompa İstasyonu (1x1).
    /// Boru ağı üzerinden bağlı olduğu tüm binaları suya bağlar.
    /// </summary>
    public class SuPompasi : Yapi
    {
        public SuPompasi(int satir, int sutun)
            : base("Su Pompa İstasyonu", "SU POMPASI", BinaKategorisi.Hizmet, satir, sutun,
                  600, 35, 1, Color.FromArgb(14, 165, 233))
        {
            BoyutSatir = 1;
            BoyutSutun = 1;
            SuyaBagliMi = true;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava) { return -8.0 * Seviye * VerimCarpani(); }
        public override double SuDengesiHesapla(HavaDurumu hava) { return 45.0 * Seviye * VerimCarpani(); }
        public override double KarbonEtkisiHesapla(HavaDurumu hava) { return 1.0 * Seviye * VerimCarpani(); }
        public override double GelirHesapla() { return 40.0 * Seviye * VerimCarpani(); }
        public override int NufusKapasitesiHesapla() { return 0; }
        public override double MutlulukEtkisiHesapla() { return DevreDisiMi ? 0.0 : 1.5; }
        public override string OzelEylemCalistir()
        {
            return string.Format("{0}: Pompa basıncı artırıldı; bağlı boru hattı aktif.", Kod);
        }
    }

    public class RuzgarTurbini : Yapi
    {
        private bool kanatOptimizasyonuAktif;
        public double YerelRuzgarCarpani { get; private set; }
        public int YerelRuzgarYuzdesi { get { return (int)Math.Round(YerelRuzgarCarpani * 100.0); } }

        public RuzgarTurbini(int satir, int sutun)
            : base("Rüzgar Türbini", "TÜRBİN", BinaKategorisi.Hizmet, satir, sutun,
                  650, 18, 1, Color.FromArgb(14, 165, 233))
        {
            BoyutSatir = 1;
            BoyutSutun = 1;
            YerelRuzgarCarpani = 0.85;
            kanatOptimizasyonuAktif = false;
        }

        public void YerelRuzgarGuncelle(double carpan)
        {
            if (carpan < 0.25) carpan = 0.25;
            if (carpan > 2.8) carpan = 2.8;
            YerelRuzgarCarpani = carpan;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava)
        {
            if (DevreDisiMi) return 0.0;
            double bazUretim = 28.0 * Seviye;
            double opt = kanatOptimizasyonuAktif ? 1.22 : 1.0;
            return Math.Round(bazUretim * YerelRuzgarCarpani * opt * VerimCarpani(), 1);
        }

        public override double SuDengesiHesapla(HavaDurumu hava)
        {
            return 0.0;
        }

        public override double KarbonEtkisiHesapla(HavaDurumu hava)
        {
            return -6.0 * Seviye * YerelRuzgarCarpani * VerimCarpani();
        }

        public override double GelirHesapla()
        {
            return 55.0 * Seviye * Math.Max(0.6, YerelRuzgarCarpani) * VerimCarpani();
        }

        public override int NufusKapasitesiHesapla()
        {
            return 0;
        }

        public override double MutlulukEtkisiHesapla()
        {
            return 2.0;
        }

        public string KanatOptimizasyonuYap()
        {
            kanatOptimizasyonuAktif = true;
            return string.Format("{0}: Akıllı kanat açısı optimizasyonu aktif edildi (+%22 rüzgar verimi).", Kod);
        }

        public override string OzelEylemCalistir()
        {
            return KanatOptimizasyonuYap();
        }
    }

    /// <summary>
    /// 2x2 Elektrik / Trafo Merkezi — şehre yüksek kapasiteli enerji sağlar.
    /// </summary>
    public class TrafoMerkezi : Yapi
    {
        public TrafoMerkezi(int satir, int sutun)
            : base("Trafo Merkezi", "TRAFO", BinaKategorisi.Hizmet, satir, sutun,
                  750, 40, 1, Color.FromArgb(59, 130, 246))
        {
            BoyutSatir = 2;
            BoyutSutun = 2;
            SuyaBagliMi = true;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava) { return 55.0 * Seviye * VerimCarpani(); }
        public override double SuDengesiHesapla(HavaDurumu hava) { return 0.0; }
        public override double KarbonEtkisiHesapla(HavaDurumu hava) { return 1.5 * Seviye * VerimCarpani(); }
        public override double GelirHesapla() { return 45.0 * Seviye * VerimCarpani(); }
        public override int NufusKapasitesiHesapla() { return 0; }
        public override double MutlulukEtkisiHesapla() { return 0.5; }
        public override string OzelEylemCalistir()
        {
            return string.Format("{0}: Trafo yük dengelemesi yapıldı.", Kod);
        }
    }

    /// <summary>
    /// Oyuncunun Peyzaj menüsünden tek tek yerleştirip süsleme yapabileceği 1x1 doğa ve kent mobilyası öğeleri.
    /// Yol bağlantısı ve su hattı gerektirmez.
    /// </summary>
    public class PeyzajSusu : Yapi
    {
        public string AltTur { get; private set; }
        public string SpriteAnahtari { get; private set; }
        public double MutlulukBonusu { get; private set; }
        public double KarbonAzaltimi { get; private set; }

        public PeyzajSusu(int satir, int sutun, string altTur)
            : base(BaslikGetir(altTur), "PEYZAJ", BinaKategorisi.YesilAlan, satir, sutun,
                  MaliyetGetir(altTur), 0, 1, Color.FromArgb(74, 222, 128))
        {
            BoyutSatir = 1;
            BoyutSutun = 1;
            SuyaBagliMi = true;
            AltTur = altTur;
            SpriteAnahtari = SpriteAnahtariGetir(altTur);
            MutlulukBonusu = MutlulukGetir(altTur);
            KarbonAzaltimi = KarbonGetir(altTur);
        }

        public static string TurKoduOlustur(string altTur) { return "PEYZAJ_" + altTur; }

        public static string BaslikGetir(string altTur)
        {
            switch (altTur)
            {
                case "LAMBA": return "Sokak Lambası";
                case "FIDAN": return "Genç Fidan";
                case "HIDRANT": return "Yangın Hidrantı";
                case "KIRAZ": return "Kiraz Ağacı";
                case "CIT_CALI": return "Çit Çalı";
                case "CICEKLI_CALI": return "Çiçekli Çalı";
                case "PALMIYE": return "Palmiye Ağacı";
                case "BANK": return "Park Bankı";
                default: return "Peyzaj Süsü";
            }
        }

        public static double MaliyetGetir(string altTur)
        {
            switch (altTur)
            {
                case "LAMBA": return 60;
                case "FIDAN": return 50;
                case "HIDRANT": return 45;
                case "KIRAZ": return 95;
                case "CIT_CALI": return 40;
                case "CICEKLI_CALI": return 55;
                case "PALMIYE": return 110;
                case "BANK": return 65;
                default: return 50;
            }
        }

        private static string SpriteAnahtariGetir(string altTur)
        {
            switch (altTur)
            {
                case "LAMBA": return "lamba_dekor";
                case "FIDAN": return "fidan";
                case "HIDRANT": return "hidrant";
                case "KIRAZ": return "agac_kiraz";
                case "CIT_CALI": return "cit_cali";
                case "CICEKLI_CALI": return "cicekli_cali";
                case "PALMIYE": return "palmiye";
                case "BANK": return "bank";
                default: return "fidan";
            }
        }

        private static double MutlulukGetir(string altTur)
        {
            switch (altTur)
            {
                case "KIRAZ": return 1.2;
                case "PALMIYE": return 1.1;
                case "CICEKLI_CALI": return 0.7;
                case "BANK": return 0.6;
                default: return 0.4;
            }
        }

        private static double KarbonGetir(string altTur)
        {
            switch (altTur)
            {
                case "KIRAZ": return -2.2;
                case "PALMIYE": return -2.0;
                case "FIDAN": return -1.2;
                case "CIT_CALI": return -0.8;
                case "CICEKLI_CALI": return -0.8;
                default: return 0.0;
            }
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava) { return AltTur == "LAMBA" ? -0.5 : 0.0; }
        public override double SuDengesiHesapla(HavaDurumu hava) { return 0.0; }
        public override double KarbonEtkisiHesapla(HavaDurumu hava) { return KarbonAzaltimi; }
        public override double GelirHesapla() { return 0.0; }
        public override int NufusKapasitesiHesapla() { return 0; }
        public override double MutlulukEtkisiHesapla() { return MutlulukBonusu; }
        public override string OzelEylemCalistir() { return Ad + " bakımı yapıldı."; }
    }

    /// <summary>
    /// 3x2 Modern Alışveriş Merkezi (AVM) — yüksek gelir ve mutluluk sağlar.
    /// </summary>
    public class AlisverisMerkezi : Yapi
    {
        public AlisverisMerkezi(int satir, int sutun)
            : base("Alışveriş Merkezi", "AVM", BinaKategorisi.Hizmet, satir, sutun,
                  1350, 75, 2, Color.FromArgb(236, 72, 153))
        {
            BoyutSatir = 3;
            BoyutSutun = 2;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava) { return -22.0 * Seviye * VerimCarpani(); }
        public override double SuDengesiHesapla(HavaDurumu hava) { return -14.0 * Seviye * VerimCarpani(); }
        public override double KarbonEtkisiHesapla(HavaDurumu hava) { return 6.0 * Seviye * VerimCarpani(); }
        public override double GelirHesapla() { return 290.0 * Seviye * VerimCarpani(); }
        public override int NufusKapasitesiHesapla() { return 0; }
        public override double MutlulukEtkisiHesapla() { return (DevreDisiMi ? -3.0 : 6.5) + SuMutlulukCezasi(); }
        public override string OzelEylemCalistir() { return string.Format("{0}: Kampanya festivali başlatıldı (+gelir).", Kod); }
    }
}
