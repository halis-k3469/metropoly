using System;
using EcoGuard.Engine;
using EcoGuard.Models.Yapilar;

namespace EcoGuard.Models.Olaylar
{
    /// <summary>
    /// Şehirde gerçekleşen yangın, doğa, hırsızlık ve terör/sabotaj olaylarının soyut üst sınıfı.
    /// Üye 1 sorumluluk alanı.
    /// </summary>
    public abstract class SehirOlayi
    {
        public static int ToplamEngellenenSaldiri = 0;
        public static int ToplamGerceklesenSaldiri = 0;

        public string Baslik { get; protected set; }
        public string Tur { get; protected set; }

        protected SehirOlayi(string baslik, string tur)
        {
            this.Baslik = baslik;
            this.Tur = tur;
        }

        public static void IstatistikSifirla()
        {
            ToplamEngellenenSaldiri = 0;
            ToplamGerceklesenSaldiri = 0;
        }

        public abstract string Uygula(SehirMotoru motor, Random rnd);
    }

    /// <summary>
    /// Konut Yangını Olayı: Bir evde veya apartmanda yangın çıkarır; İtfaiye Merkezi anında kamyon sevk eder!
    /// </summary>
    public class YanginOlayi : SehirOlayi
    {
        public YanginOlayi() : base("Konut Yangını", "Acil Durum") { }

        public override string Uygula(SehirMotoru motor, Random rnd)
        {
            return motor.KonutYanginiBaslat(rnd);
        }
    }

    public class HirsizlikOlayi : SehirOlayi
    {
        public HirsizlikOlayi() : base("Hırsızlık Girişimi", "Güvenlik") { }

        public override string Uygula(SehirMotoru motor, Random rnd)
        {
            double polisEngelleme = motor.PolisEngellemeOraniHesapla();
            double zar = rnd.NextDouble();

            if (polisEngelleme > 0 && zar <= polisEngelleme)
            {
                ToplamEngellenenSaldiri++;
                motor.MutlulukDegistir(2.5);
                return string.Format("[ENGELLENDİ] Polis Merkezleri şehirdeki hırsızlık girişimini başarıyla önledi! (Başarı olasılığı: %{0:F0})", polisEngelleme * 100.0);
            }
            else
            {
                ToplamGerceklesenSaldiri++;
                double calinacak = rnd.Next(220, 520);
                double kesilen = motor.HazinedenZorunluKes(calinacak);
                motor.MutlulukDegistir(-5.5);
                return string.Format("[HIRSIZLIK!] Yetersiz polis koruması! Hazineden {0:F0} EcoTL çalındı, mutluluk düştü.", kesilen);
            }
        }
    }

    public class TerorSabotajOlayi : SehirOlayi
    {
        public TerorSabotajOlayi() : base("Kritik Altyapı Sabotajı", "Güvenlik") { }

        public override string Uygula(SehirMotoru motor, Random rnd)
        {
            Yapi hedef = motor.RastgeleKritikYapiSec(rnd);
            if (hedef == null)
            {
                return "[GÜVENLİK] Şehirde sabotaj hedefi bulunamadı, tehdit dağıldı.";
            }

            double askeriEngelleme = motor.AskeriEngellemeOraniHesapla(hedef.Satir, hedef.Sutun);
            double zar = rnd.NextDouble();

            if (askeriEngelleme > 0 && zar <= askeriEngelleme)
            {
                ToplamEngellenenSaldiri++;
                motor.MutlulukDegistir(3.5);
                return string.Format("[PÜSKÜRTÜLDÜ] Askeri Komutanlık, {0} ({1}) hedefine yönelik sabotaj girişimini etkisiz hale getirdi!", hedef.Ad, hedef.Kod);
            }
            else
            {
                ToplamGerceklesenSaldiri++;
                int hasar = rnd.Next(30, 55);
                hedef.HasarAl(hasar);
                motor.MutlulukDegistir(-8.0);
                return string.Format("[SABOTAJ!] {0} ({1}) saldırı aldı! -{2} Dayanıklılık (Kalan: %{3}). Askeri Komutanlık kurun!",
                    hedef.Ad, hedef.Kod, hasar, hedef.Dayaniklilik);
            }
        }
    }

    public class FirtinaOlayi : SehirOlayi
    {
        public FirtinaOlayi() : base("Şiddetli Fırtına", "Doğa") { }

        public override string Uygula(SehirMotoru motor, Random rnd)
        {
            Yapi hedef = motor.RastgeleYapiSec(rnd);
            if (hedef == null)
            {
                return "[DOĞA] Fırtına boş arazilerden geçti, hasar oluşmadı.";
            }

            int hasar = rnd.Next(12, 26);
            hedef.HasarAl(hasar);
            return string.Format("[FIRTINA] Şiddetli rüzgar {0} ({1}) yapısına -{2} hasar verdi (Kalan Can: %{3}).",
                hedef.Ad, hedef.Kod, hasar, hedef.Dayaniklilik);
        }
    }

    public class EkoHibeOlayi : SehirOlayi
    {
        public EkoHibeOlayi() : base("Yeşil Şehir Hibesi", "Ekonomi") { }

        public override string Uygula(SehirMotoru motor, Random rnd)
        {
            double hibe = rnd.Next(350, 750);
            motor.HazineyeYatir(hibe);
            motor.MutlulukDegistir(2.0);
            return string.Format("[EKO-HİBE] Sürdürülebilirlik projeleriniz sayesinde +{0:F0} EcoTL yeşil hibe kazandınız!", hibe);
        }
    }
}
