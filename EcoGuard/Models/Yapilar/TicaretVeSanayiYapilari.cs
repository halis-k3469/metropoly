using System;
using System.Drawing;

namespace EcoGuard.Models.Yapilar
{
    /// <summary>
    /// Küçük ve orta ölçekli dükkan / mağaza (kod: TICARET).
    /// Dinamik BoyutSatir x BoyutSutun parsel alanına göre gelir, enerji, su, karbon ve mutluluk etkilerini ölçekler.
    /// </summary>
    public class Ticarethane : Yapi
    {
        private bool vitrinOptimizasyonuVar;

        public bool VitrinOptimizasyonuVar { get { return vitrinOptimizasyonuVar; } }

        public Ticarethane(int satir, int sutun)
            : base("Ticarethane", "TICARET", BinaKategorisi.Hizmet, satir, sutun,
                  520, 28, 1, Color.FromArgb(56, 189, 248))
        {
            BoyutSatir = 1;
            BoyutSutun = 1;
            vitrinOptimizasyonuVar = false;
        }

        private double AlanCarpani()
        {
            int alan = Math.Max(1, BoyutSatir * BoyutSutun);
            return 1.0 + (alan - 1) * 0.65;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava)
        {
            double tuketim = -6.5 * Seviye * AlanCarpani();
            if (vitrinOptimizasyonuVar) tuketim *= 0.72;
            return Math.Round(tuketim * VerimCarpani(), 1);
        }

        public override double SuDengesiHesapla(HavaDurumu hava)
        {
            double tuketim = -4.5 * Seviye * AlanCarpani();
            if (vitrinOptimizasyonuVar) tuketim *= 0.80;
            return Math.Round(tuketim * VerimCarpani(), 1);
        }

        public override double KarbonEtkisiHesapla(HavaDurumu hava)
        {
            double karbon = 3.0 * Seviye * AlanCarpani();
            if (vitrinOptimizasyonuVar) karbon *= 0.70;
            return Math.Round(karbon * VerimCarpani(), 1);
        }

        public override double GelirHesapla()
        {
            double gelir = 155.0 * Seviye * AlanCarpani();
            if (vitrinOptimizasyonuVar) gelir *= 1.15;
            return Math.Round(gelir * VerimCarpani(), 1);
        }

        public override int NufusKapasitesiHesapla()
        {
            return 0;
        }

        public override double MutlulukEtkisiHesapla()
        {
            double carpan = Math.Min(2.5, 0.7 + 0.3 * AlanCarpani());
            double etki = DevreDisiMi ? -3.0 : (3.0 + (vitrinOptimizasyonuVar ? 1.5 : 0.0)) * carpan;
            return Math.Round(etki + SuMutlulukCezasi(), 1);
        }

        public string VitrinVeEnerjiOptimizasyonu()
        {
            vitrinOptimizasyonuVar = true;
            return string.Format("{0}: Vitrin & Enerji Optimizasyonu tamamlandı (LED aydınlatma ve ısı yalıtımı ile %28 tasarruf, +%15 gelir).", Kod);
        }

        public override string OzelEylemCalistir()
        {
            return VitrinVeEnerjiOptimizasyonu();
        }
    }

    /// <summary>
    /// Çok katlı modern ofis / ticaret plazası (kod: IS_MERKEZI).
    /// Dinamik BoyutSatir x BoyutSutun parsel alanına göre gelir ve tüketim değerlerini ölçekler.
    /// </summary>
    public class IsMerkezi : Yapi
    {
        private bool akilliIklimlendirmeVar;

        public bool AkilliIklimlendirmeVar { get { return akilliIklimlendirmeVar; } }

        public IsMerkezi(int satir, int sutun)
            : base("İş Merkezi", "IS_MERKEZI", BinaKategorisi.Hizmet, satir, sutun,
                  1450, 80, 2, Color.FromArgb(59, 130, 246))
        {
            BoyutSatir = 2;
            BoyutSutun = 2;
            akilliIklimlendirmeVar = false;
        }

        private double AlanCarpani()
        {
            int alan = Math.Max(1, BoyutSatir * BoyutSutun);
            double oran = alan / 4.0;
            return Math.Max(0.5, 1.0 + (oran - 1.0) * 0.65);
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava)
        {
            double tuketim = -20.0 * Seviye * AlanCarpani();
            if (akilliIklimlendirmeVar) tuketim *= 0.74;
            return Math.Round(tuketim * VerimCarpani(), 1);
        }

        public override double SuDengesiHesapla(HavaDurumu hava)
        {
            double tuketim = -14.0 * Seviye * AlanCarpani();
            if (akilliIklimlendirmeVar) tuketim *= 0.80;
            return Math.Round(tuketim * VerimCarpani(), 1);
        }

        public override double KarbonEtkisiHesapla(HavaDurumu hava)
        {
            double karbon = 8.0 * Seviye * AlanCarpani();
            if (akilliIklimlendirmeVar) karbon *= 0.68;
            return Math.Round(karbon * VerimCarpani(), 1);
        }

        public override double GelirHesapla()
        {
            double gelir = 420.0 * Seviye * AlanCarpani();
            if (akilliIklimlendirmeVar) gelir *= 1.12;
            return Math.Round(gelir * VerimCarpani(), 1);
        }

        public override int NufusKapasitesiHesapla()
        {
            return 0;
        }

        public override double MutlulukEtkisiHesapla()
        {
            double carpan = Math.Min(2.2, 0.75 + 0.25 * AlanCarpani());
            double etki = DevreDisiMi ? -5.0 : (4.5 + (akilliIklimlendirmeVar ? 2.0 : 0.0)) * carpan;
            return Math.Round(etki + SuMutlulukCezasi(), 1);
        }

        public string AkilliIklimlendirmeAktifEt()
        {
            akilliIklimlendirmeVar = true;
            return string.Format("{0}: Akıllı İklimlendirme sistemi devreye alındı (%26 enerji ve %32 karbon tasarrufu).", Kod);
        }

        public override string OzelEylemCalistir()
        {
            return AkilliIklimlendirmeAktifEt();
        }
    }

    /// <summary>
    /// Orta ve hafif üretim tesisi (kod: ATOLYE).
    /// Dinamik BoyutSatir x BoyutSutun parsel alanına göre üretim gelirini ve çevresel etkisini ölçekler.
    /// </summary>
    public class SanayiAtolyesi : Yapi
    {
        private bool hepaFiltreVar;

        public bool HepaFiltreVar { get { return hepaFiltreVar; } }

        public SanayiAtolyesi(int satir, int sutun)
            : base("Sanayi Atölyesi", "ATOLYE", BinaKategorisi.Sanayi, satir, sutun,
                  780, 44, 2, Color.FromArgb(245, 158, 11))
        {
            BoyutSatir = 2;
            BoyutSutun = 2;
            hepaFiltreVar = false;
        }

        private double AlanCarpani()
        {
            int alan = Math.Max(1, BoyutSatir * BoyutSutun);
            double oran = alan / 4.0;
            return Math.Max(0.5, 1.0 + (oran - 1.0) * 0.65);
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava)
        {
            return Math.Round(-12.0 * Seviye * AlanCarpani() * VerimCarpani(), 1);
        }

        public override double SuDengesiHesapla(HavaDurumu hava)
        {
            return Math.Round(-8.0 * Seviye * AlanCarpani() * VerimCarpani(), 1);
        }

        public override double KarbonEtkisiHesapla(HavaDurumu hava)
        {
            double karbon = 12.5 * Seviye * AlanCarpani();
            if (hepaFiltreVar) karbon *= 0.55;
            return Math.Round(karbon * VerimCarpani(), 1);
        }

        public override double GelirHesapla()
        {
            return Math.Round(225.0 * Seviye * AlanCarpani() * VerimCarpani(), 1);
        }

        public override int NufusKapasitesiHesapla()
        {
            return 0;
        }

        public override double MutlulukEtkisiHesapla()
        {
            double carpan = Math.Min(2.0, 0.75 + 0.25 * AlanCarpani());
            double etki = DevreDisiMi ? -2.0 : (hepaFiltreVar ? -1.5 : -4.0) * carpan;
            return Math.Round(etki + SuMutlulukCezasi(), 1);
        }

        public string HepaFiltreTak()
        {
            hepaFiltreVar = true;
            return string.Format("{0}: Sanayi atölyesine HEPA Filtre takıldı! Karbon salımı %45 düştü.", Kod);
        }

        public override string OzelEylemCalistir()
        {
            return HepaFiltreTak();
        }
    }
}
