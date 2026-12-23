using System.Drawing;
using EcoGuard.Models.Interfaces;

namespace EcoGuard.Models.Yapilar
{
    /// <summary>
    /// Güvenlik ve Acil Müdahale Kurumları: Polis Merkezi, İtfaiye Merkezi ve Askeri Komutanlık.
    /// Üye 1 (Senin Modülün):
    /// - Polis Merkezi: Yetki sınırları içindeki yollarda 1 dakikada bir devriye aracı çıkarır.
    /// - İtfaiye Merkezi: Yalnızca yangın çıkan evlere acil itfaiye kamyonu sevk edip söndürünce merkeze döner.
    /// </summary>
    public class PolisMerkezi : Yapi, IGuvenlikSaglayici
    {
        private bool devriyeAktif;

        public PolisMerkezi(int satir, int sutun)
            : base("Polis Merkezi", "POLİS", BinaKategorisi.Guvenlik, satir, sutun,
                  950, 55, 6, Color.FromArgb(37, 116, 184))
        {
            BoyutSatir = 2;
            BoyutSutun = 2;
            devriyeAktif = false;
        }

        public int GuvenlikGucu
        {
            get { return DevreDisiMi ? 0 : (18 * Seviye + (devriyeAktif ? 10 : 0)); }
        }

        public int KorumaYaricapi
        {
            get { return EtkiYaricapi + (Seviye - 1); }
        }

        public bool YuksekAlarmAktif
        {
            get { return devriyeAktif; }
        }

        public double EngellemeOraniHesapla()
        {
            if (DevreDisiMi) return 0.0;
            double oran = 0.45 + (Seviye * 0.12) + (devriyeAktif ? 0.15 : 0.0);
            return oran > 0.95 ? 0.95 : oran;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava) { return -8.0 * Seviye * VerimCarpani(); }
        public override double SuDengesiHesapla(HavaDurumu hava) { return -4.0 * Seviye * VerimCarpani(); }
        public override double KarbonEtkisiHesapla(HavaDurumu hava) { return 3.0 * Seviye * VerimCarpani(); }
        public override double GelirHesapla() { return 0; }
        public override int NufusKapasitesiHesapla() { return 0; }
        public override double MutlulukEtkisiHesapla() { return (DevreDisiMi ? -4.0 : 5.0 * Seviye) + SuMutlulukCezasi(); }

        public string DevriyeCikar()
        {
            devriyeAktif = true;
            return string.Format("{0}: Polis devriye aracı yetki sınırları içindeki caddelere sevk edildi!", Kod);
        }

        public override string OzelEylemCalistir() { return DevriyeCikar(); }
    }

    public class ItfaiyeMerkezi : Yapi, IGuvenlikSaglayici
    {
        private bool hazirKuvvetAktif;

        public ItfaiyeMerkezi(int satir, int sutun)
            : base("İtfaiye Merkezi", "İTFAİYE", BinaKategorisi.Guvenlik, satir, sutun,
                  900, 50, 7, Color.FromArgb(185, 56, 41))
        {
            BoyutSatir = 2;
            BoyutSutun = 2;
            hazirKuvvetAktif = false;
        }

        public int GuvenlikGucu
        {
            get { return DevreDisiMi ? 0 : (14 * Seviye + (hazirKuvvetAktif ? 8 : 0)); }
        }

        public int KorumaYaricapi
        {
            get { return EtkiYaricapi + (Seviye - 1); }
        }

        public bool YuksekAlarmAktif
        {
            get { return hazirKuvvetAktif; }
        }

        public double EngellemeOraniHesapla()
        {
            if (DevreDisiMi) return 0.0;
            double oran = 0.65 + (Seviye * 0.10) + (hazirKuvvetAktif ? 0.12 : 0.0);
            return oran > 0.98 ? 0.98 : oran;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava) { return -7.0 * Seviye * VerimCarpani(); }
        public override double SuDengesiHesapla(HavaDurumu hava) { return -9.0 * Seviye * VerimCarpani(); }
        public override double KarbonEtkisiHesapla(HavaDurumu hava) { return 2.5 * Seviye * VerimCarpani(); }
        public override double GelirHesapla() { return 0; }
        public override int NufusKapasitesiHesapla() { return 0; }
        public override double MutlulukEtkisiHesapla() { return (DevreDisiMi ? -4.0 : 5.5 * Seviye) + SuMutlulukCezasi(); }

        public string BasincPompalariniHazirla()
        {
            hazirKuvvetAktif = true;
            Onar(15);
            return string.Format("{0}: 112 İtfaiye su tankerleri ve yüksek basınç pompaları tam kapasite hazır!", Kod);
        }

        public override string OzelEylemCalistir() { return BasincPompalariniHazirla(); }
    }

    public class AskeriKomutanlik : Yapi, IGuvenlikSaglayici
    {
        private bool yuksekAlarm;

        public AskeriKomutanlik(int satir, int sutun)
            : base("Askeri Komutanlık", "ASKERİ", BinaKategorisi.Guvenlik, satir, sutun,
                  1600, 95, 8, Color.FromArgb(44, 62, 80))
        {
            BoyutSatir = 3;
            BoyutSutun = 3;
            yuksekAlarm = false;
        }

        public int GuvenlikGucu
        {
            get { return DevreDisiMi ? 0 : (32 * Seviye + (yuksekAlarm ? 18 : 0)); }
        }

        public int KorumaYaricapi
        {
            get { return EtkiYaricapi + (Seviye - 1); }
        }

        public bool YuksekAlarmAktif
        {
            get { return yuksekAlarm; }
        }

        public double EngellemeOraniHesapla()
        {
            if (DevreDisiMi) return 0.0;
            double oran = 0.60 + (Seviye * 0.10) + (yuksekAlarm ? 0.15 : 0.0);
            return oran > 0.96 ? 0.96 : oran;
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava) { return -15.0 * Seviye * VerimCarpani(); }
        public override double SuDengesiHesapla(HavaDurumu hava) { return -8.0 * Seviye * VerimCarpani(); }
        public override double KarbonEtkisiHesapla(HavaDurumu hava) { return 8.0 * Seviye * VerimCarpani(); }
        public override double GelirHesapla() { return 0; }
        public override int NufusKapasitesiHesapla() { return 0; }
        public override double MutlulukEtkisiHesapla() { return (DevreDisiMi ? -5.0 : 4.0 * Seviye) + SuMutlulukCezasi(); }

        public string YuksekAlarmVer()
        {
            yuksekAlarm = true;
            Onar(15);
            return string.Format("{0}: Kritik Altyapı Savunma Kalkanı aktif! Sabotaj/terör engelleme oranı %{1:F0}.",
                Kod, EngellemeOraniHesapla() * 100.0);
        }

        public override string OzelEylemCalistir() { return YuksekAlarmVer(); }
    }
}
