using System;
using System.Drawing;
using EcoGuard.Models.Interfaces;

namespace EcoGuard.Models.Yapilar
{
    /// <summary>
    /// Tüm şehir yapılarının soyut (abstract) üst sınıfı.
    /// Canlı şantiye/inşaat süreci, yangın durumu, dayanıklılık, seviye ve static sayaçları kapsüller.
    /// </summary>
    public abstract class Yapi : IYukseltilebilir, ICevreEtkili
    {
        private static int toplamInsaEdilen = 0;
        private static int aktifYapiSayisi = 0;
        private static int toplamYikilan = 0;

        public static int ToplamInsaEdilen { get { return toplamInsaEdilen; } }
        public static int AktifYapiSayisi { get { return aktifYapiSayisi; } }
        public static int ToplamYikilan { get { return toplamYikilan; } }

        public static void SayaclariSifirla()
        {
            toplamInsaEdilen = 0;
            aktifYapiSayisi = 0;
            toplamYikilan = 0;
        }

        public static string GenelIstatistikOzeti()
        {
            return string.Format("Toplam İnşa: {0} | Aktif Yapı: {1} | Yıkılan: {2}",
                toplamInsaEdilen, aktifYapiSayisi, toplamYikilan);
        }

        private int seviye;
        private int dayaniklilik;
        private bool insaatHalinde;
        private double insaatYuzdesi;
        private bool yanginVar;
        private double yanginSiddeti;

        public string Kod { get; private set; }
        public string Ad { get; protected set; }
        public string KisaEtiket { get; protected set; }
        public BinaKategorisi Kategori { get; protected set; }
        public int Satir { get; private set; }
        public int Sutun { get; private set; }
        public int BoyutSatir { get; protected set; }
        public int BoyutSutun { get; protected set; }
        public int StilNo { get; set; }
        public bool YatayAynaliMi { get; set; }
        public int YonNo { get; set; }
        public double InsaMaliyeti { get; protected set; }

        /// <summary>
        /// TheoTown tarzı dinamik parsel boyutlandırma: binanın taban boyutunu
        /// oluşturulduğu parselin ölçülerine göre ayarlar.
        /// </summary>
        public void BoyutAyarla(int boyutSatir, int boyutSutun)
        {
            BoyutSatir = Math.Max(1, Math.Min(8, boyutSatir));
            BoyutSutun = Math.Max(1, Math.Min(8, boyutSutun));
        }

        /// <summary>
        /// Binayı çizilen parselin ölçüsüne göre yeniden boyutlandırır ve inşa/bakım maliyetini
        /// parsel alanı oranında yumuşakça ölçekler.
        /// </summary>
        public void BoyutVeMaliyetAyarla(int boyutSatir, int boyutSutun)
        {
            int eskiAlan = Math.Max(1, BoyutSatir * BoyutSutun);
            BoyutAyarla(boyutSatir, boyutSutun);
            int yeniAlan = Math.Max(1, BoyutSatir * BoyutSutun);
            if (yeniAlan == eskiAlan) return;

            double oran = (double)yeniAlan / eskiAlan;
            double yumusakOran = 1.0 + (oran - 1.0) * 0.65;
            if (yumusakOran < 0.5) yumusakOran = 0.5;
            InsaMaliyeti = Math.Round(InsaMaliyeti * yumusakOran, 0);
            BakimMaliyeti = Math.Round(BakimMaliyeti * yumusakOran, 0);
        }

        public bool AnaHucreMi(int r, int c)
        {
            return r == Satir && c == Sutun;
        }

        public string BoyutMetni
        {
            get { return string.Format("{0}x{1}", BoyutSatir, BoyutSutun); }
        }

        public static void TurBoyutuGetir(string turKodu, out int boyutSatir, out int boyutSutun)
        {
            switch (turKodu)
            {
                case "EV":
                case "EV_1": case "EV_2": case "EV_3": case "EV_4":
                    boyutSatir = 1; boyutSutun = 1; break;
                case "APARTMAN":
                case "APT_1": case "APT_2": case "APT_3": case "APT_4":
                    boyutSatir = 2; boyutSutun = 1; break;
                case "PARK": boyutSatir = 2; boyutSutun = 2; break;
                case "DONUSUM": boyutSatir = 2; boyutSutun = 2; break;
                case "TURBIN": boyutSatir = 1; boyutSutun = 1; break;
                case "POLIS": boyutSatir = 2; boyutSutun = 2; break;
                case "ITFAIYE": boyutSatir = 2; boyutSutun = 2; break;
                case "GOKDELEN":
                case "KULE_1": case "KULE_2": case "KULE_3": case "KULE_4": case "KULE_5": case "KULE_6":
                    boyutSatir = 2; boyutSutun = 2; break;
                case "AVM": boyutSatir = 3; boyutSutun = 2; break;
                case "TICARET": boyutSatir = 1; boyutSutun = 1; break;
                case "IS_MERKEZI": boyutSatir = 2; boyutSutun = 2; break;
                case "ATOLYE": boyutSatir = 2; boyutSutun = 2; break;
                case "OKUL": boyutSatir = 3; boyutSutun = 2; break;
                case "FABRIKA": boyutSatir = 3; boyutSutun = 3; break;
                case "ASKERI": boyutSatir = 3; boyutSutun = 3; break;
                case "SU_POMPASI": boyutSatir = 1; boyutSutun = 1; break;
                case "TRAFO": boyutSatir = 2; boyutSutun = 2; break;
                default: boyutSatir = 1; boyutSutun = 1; break;
            }
        }
        public double BakimMaliyeti { get; protected set; }
        public int EtkiYaricapi { get; protected set; }
        public Color TemaRengi { get; protected set; }

        public int Seviye { get { return seviye; } }
        public int Dayaniklilik { get { return dayaniklilik; } }
        public bool InsaatHalindeMi { get { return insaatHalinde; } }
        public double InsaatYuzdesi { get { return insaatYuzdesi; } }
        public bool YanginVarMi { get { return yanginVar; } }
        public double YanginSiddeti { get { return yanginSiddeti; } }

        // Yer altı su boru ağı üzerinden pompa istasyonuna bağlı olup olmadığı (sadece ağ değişiminde güncellenir)
        public bool SuyaBagliMi { get; set; }

        /// <summary>
        /// Suya bağlı olmayan binalar için önerilen dengeli mutluluk cezası (-4.0).
        /// Su kaynağı ve parklar bu cezadan muaftır.
        /// </summary>
        protected double SuMutlulukCezasi()
        {
            if (DevreDisiMi || SuyaBagliMi || this is SuPompasi || this is SehirParki) return 0.0;
            return -4.0;
        }

        public bool DevreDisiMi
        {
            get { return dayaniklilik <= 0 || insaatHalinde; }
        }

        protected Yapi(string ad, string kisaEtiket, BinaKategorisi kategori, int satir, int sutun,
            double insaMaliyeti, double bakimMaliyeti, int etkiYaricapi, Color temaRengi)
        {
            toplamInsaEdilen++;
            aktifYapiSayisi++;

            this.Kod = "ECO-" + toplamInsaEdilen.ToString().PadLeft(3, '0');
            this.Ad = ad;
            this.KisaEtiket = kisaEtiket;
            this.Kategori = kategori;
            this.Satir = satir;
            this.Sutun = sutun;
            this.BoyutSatir = 1;
            this.BoyutSutun = 1;
            this.InsaMaliyeti = insaMaliyeti;
            this.BakimMaliyeti = bakimMaliyeti;
            this.EtkiYaricapi = etkiYaricapi;
            this.TemaRengi = temaRengi;
            this.seviye = 1;
            this.dayaniklilik = Sabitler.MAKS_DAYANIKLILIK;
            this.insaatHalinde = false;
            this.insaatYuzdesi = 100.0;
            this.yanginVar = false;
            this.yanginSiddeti = 0.0;
        }

        public void InsaatSureciniBaslat()
        {
            insaatHalinde = true;
            insaatYuzdesi = 2.0;
        }

        public bool InsaatIlerlet(double artis)
        {
            if (!insaatHalinde) return false;

            insaatYuzdesi += artis;
            if (insaatYuzdesi >= 100.0)
            {
                insaatYuzdesi = 100.0;
                insaatHalinde = false;
                return true;
            }
            return false;
        }

        public void YanginBaslat()
        {
            if (insaatHalinde) return;
            yanginVar = true;
            yanginSiddeti = 100.0;
        }

        /// <summary>
        /// İtfaiye aracı müdahale ederken yangın şiddetini düşürür; tamamen söndüğünde true döner.
        /// </summary>
        public bool YanginSondurAdimi(double azalis)
        {
            if (!yanginVar) return true;

            yanginSiddeti -= azalis;
            if (yanginSiddeti <= 0.0)
            {
                yanginSiddeti = 0.0;
                yanginVar = false;
                return true;
            }
            return false;
        }

        public void YikimKaydet()
        {
            if (aktifYapiSayisi > 0)
            {
                aktifYapiSayisi--;
            }
            toplamYikilan++;
        }

        public void HasarAl(int miktar)
        {
            if (miktar <= 0) return;

            dayaniklilik -= miktar;
            if (dayaniklilik < 0)
            {
                dayaniklilik = 0;
            }
        }

        public void Onar(int miktar)
        {
            if (miktar <= 0) return;

            dayaniklilik += miktar;
            if (dayaniklilik > Sabitler.MAKS_DAYANIKLILIK)
            {
                dayaniklilik = Sabitler.MAKS_DAYANIKLILIK;
            }
        }

        public virtual double YukseltmeMaliyetiHesapla()
        {
            return InsaMaliyeti * (0.65 * seviye);
        }

        public virtual bool SeviyeAtla()
        {
            if (insaatHalinde || yanginVar || seviye >= Sabitler.MAKS_SEVIYE)
            {
                return false;
            }

            seviye++;
            dayaniklilik = Sabitler.MAKS_DAYANIKLILIK;
            return true;
        }

        public double EtkiAlaniHesapla()
        {
            double r = EtkiYaricapi + (seviye - 1) * 0.5;
            return Sabitler.PI * r * r;
        }

        protected double VerimCarpani()
        {
            if (insaatHalinde || dayaniklilik <= 0) return 0.0;
            if (yanginVar) return 0.25;
            if (dayaniklilik < 40) return 0.5;
            return 1.0;
        }

        public abstract double EnerjiDengesiHesapla(HavaDurumu hava);
        public abstract double SuDengesiHesapla(HavaDurumu hava);
        public abstract double KarbonEtkisiHesapla(HavaDurumu hava);
        public abstract double GelirHesapla();
        public abstract int NufusKapasitesiHesapla();
        public abstract double MutlulukEtkisiHesapla();

        public virtual string OzelEylemCalistir()
        {
            Onar(10);
            return string.Format("{0} ({1}) standart bakım uyguladı (+10 Dayanıklılık).", Ad, Kod);
        }

        public virtual string BilgiOzetiGetir()
        {
            string durum = insaatHalinde
                ? string.Format("İnşa Ediliyor (%{0:F0})", insaatYuzdesi)
                : (yanginVar ? string.Format("YANIYOR! (%{0:F0})", yanginSiddeti) : ("Can: %" + Dayaniklilik));
            return string.Format("{0} [{1}] | Sv.{2} | {3} | Etki Alanı: {4:F2} br²",
                Ad, Kod, Seviye, durum, EtkiAlaniHesapla());
        }
    }
}
