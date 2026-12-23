using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using EcoGuard.Models;
using EcoGuard.Models.Araclar;
using EcoGuard.Models.Interfaces;
using EcoGuard.Models.Olaylar;
using EcoGuard.Models.Tasitlar;
using EcoGuard.Models.Yapilar;
using EcoGuard.Structs;

namespace EcoGuard.Engine
{
    /// <summary>
    /// EcoGuard 20x20 3D İzometrik şehir simülasyonunun ortak çekirdek motoru.
    /// - Polis araçları: 1 dakikada bir Polis Merkezinin yetki sınırları içindeki yollarda devriye atıp merkeze döner.
    /// - İtfaiye araçları: Yalnızca yangın çıkan evlere yoldan gidip yangın sönene kadar duraklar ve merkeze döner.
    /// </summary>
    public class SehirMotoru
    {
        private const int BIR_DAKIKA_TICK = 666; // 666 * 90ms ≈ 60 saniye (1 dakika)
        private const int IKI_DAKIKA_TICK = 1332; // 1332 * 90ms ≈ 120 saniye (2 dakika)
        private const double TEMEL_DAKIKA_SANIYE = 12.0; // 1x hızda 1 gerçek sn = 12 oyun dk (1 gün ≈ 120 sn)

        private static readonly string[] AyAdlari = new string[]
        {
            "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
            "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"
        };
        private static readonly string[] KisaAyAdlari = new string[]
        {
            "Oca", "Şub", "Mar", "Nis", "May", "Haz",
            "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara"
        };
        private static readonly int[] AyBazSicaklik = new int[]
        {
            1, 3, 9, 14, 19, 25, 29, 28, 23, 16, 9, 4
        };

        private Yapi[,] harita;
        private AraziTipi[,] araziHaritasi;
        private YolYonu[,] yolYonuHaritasi;
        private bool[,] boruHaritasi;
        private int[,] yikintiSayac;
        private int[,] yukseklikHaritasi; // 0: düz vadi, 1: tepe/plato, 2: kayalık yamaç, 3: dağ zirvesi
        public const int MAKS_YUKSEKLIK = 3;
        public int YukseklikImzasi { get; private set; }
        private HazineHesabi hazine;
        private BelediyeBaskani baskan;
        private FaturaSistemi faturaSistemi;
        private List<SehirTasiti> filo;
        private List<GorevAraci> gorevAraclari;
        private List<Misyon> misyonlar;
        private List<string> olayGunlugu;
        private Random rnd;
        private int polisDevriyeTickSayaci;
        private double dakikaBirikim;

        private double[] butceGecmisi;
        private double[] karbonGecmisi;
        private double[] mutlulukGecmisi;
        private double[] guvenlikGecmisi;
        private int gecmisSayisi;

        public int Tur { get; private set; }
        public int Gun { get; private set; }
        public int Saat { get; private set; }
        public int Dakika { get; private set; }
        public int OyunHizi { get; private set; }
        public bool DuraklatildiMi { get { return OyunHizi == 0; } }

        // Her yeni oyunda benzersiz üretilen karasal / kıyılı harita coğrafyası
        public int HaritaTohmu { get; private set; }
        public bool KuzeyDenizMi { get; private set; } // r < 0 kenarı
        public bool GuneyDenizMi { get; private set; } // r >= HARITA_SATIR kenarı
        public bool BatiDenizMi { get; private set; }  // c < 0 kenarı
        public bool DoguDenizMi { get; private set; }  // c >= HARITA_SUTUN kenarı

        public int DenizKenarSayisi
        {
            get
            {
                return (KuzeyDenizMi ? 1 : 0) + (GuneyDenizMi ? 1 : 0)
                    + (BatiDenizMi ? 1 : 0) + (DoguDenizMi ? 1 : 0);
            }
        }

        public string HaritaTipiAdi
        {
            get
            {
                switch (DenizKenarSayisi)
                {
                    case 0: return "Tamamen Karasal";
                    case 1: return "Tek Kıyı Sahil";
                    case 2: return "2 Tarafı Deniz";
                    case 3: return "3 Tarafı Deniz (Yarımada)";
                    default: return "Ada";
                }
            }
        }
        public DateTime TakvimTarihi { get; private set; }
        public int Yil { get { return TakvimTarihi.Year; } }
        public int Ay { get { return TakvimTarihi.Month; } }
        public int AyinGunu { get { return TakvimTarihi.Day; } }
        public int SicaklikC { get; private set; }
        public string AyAdi { get { return AyAdlari[Math.Max(0, Math.Min(11, TakvimTarihi.Month - 1))]; } }
        public string KisaAyAdi { get { return KisaAyAdlari[Math.Max(0, Math.Min(11, TakvimTarihi.Month - 1))]; } }
        public string TarihMetni { get { return string.Format("{0} {1} {2}", TakvimTarihi.Day, AyAdi, TakvimTarihi.Year); } }
        public string KisaTarihSaatMetni { get { return string.Format("{0} {1} · {2:00}:{3:00}", TakvimTarihi.Day, KisaAyAdi, Saat, Dakika); } }
        public string ZamanMetni { get { return string.Format("Gün {0} · {1:00}:{2:00}", Gun, Saat, Dakika); } }
        public OyunZorlugu Zorluk { get; private set; }
        public Mevsim MevcutMevsim { get; private set; }
        public HavaDurumu MevcutHava { get; private set; }
        public GunZamani MevcutGunZamani { get; private set; }

        public int SebekeSeviyesi { get; private set; }
        public int GunesVerimiYuzde { get; private set; }
        public int RuzgarVerimiYuzde { get; private set; }
        public int ElektrikDolulukYuzde { get; private set; }
        public int SuDolulukYuzde { get; private set; }
        public double ToplamTurbinUretimiKw { get; private set; }
        public int TurbinSayisi { get; private set; }
        public string AnlikKaynakBildirimi { get; private set; }
        public int KaynakUyariSeviyesi { get; private set; }

        public double EnerjiDengesi { get; private set; }
        public double SuDengesi { get; private set; }
        public double KarbonAyakIzi { get; private set; }
        public double Mutluluk { get; private set; }
        public double GuvenlikPuani { get; private set; }
        public int Nufus { get; private set; }
        public SehirNotu MevcutNot { get; private set; }

        public double Butce { get { return hazine.GetBakiye(); } }
        public HazineHesabi Hazine { get { return hazine; } }
        public BelediyeBaskani Baskan { get { return baskan; } }
        public FaturaSistemi Faturalar { get { return faturaSistemi; } }
        public BolgelemeSistemi Bolgeleme { get; private set; }
        public List<SehirTasiti> Filo { get { return filo; } }
        public List<GorevAraci> GorevAraclari { get { return gorevAraclari; } }
        public List<Misyon> Misyonlar { get { return misyonlar; } }
        public List<string> OlayGunlugu { get { return olayGunlugu; } }

        public int SonrakiPolisDevriyeKalanSaniye
        {
            get
            {
                int kalanTick = BIR_DAKIKA_TICK - polisDevriyeTickSayaci;
                if (kalanTick < 0) kalanTick = 0;
                return (int)Math.Ceiling(kalanTick * 0.09);
            }
        }

        public double[] ButceGecmisi { get { return butceGecmisi; } }
        public double[] KarbonGecmisi { get { return karbonGecmisi; } }
        public double[] MutlulukGecmisi { get { return mutlulukGecmisi; } }
        public double[] GuvenlikGecmisi { get { return guvenlikGecmisi; } }
        public int GecmisSayisi { get { return gecmisSayisi; } }

        public SehirMotoru(string baskanAdi, string sehirAdi, OyunZorlugu zorluk)
        {
            Yapi.SayaclariSifirla();
            SehirOlayi.IstatistikSifirla();

            this.harita = new Yapi[Sabitler.HARITA_SATIR, Sabitler.HARITA_SUTUN];
            this.araziHaritasi = new AraziTipi[Sabitler.HARITA_SATIR, Sabitler.HARITA_SUTUN];
            this.yolYonuHaritasi = new YolYonu[Sabitler.HARITA_SATIR, Sabitler.HARITA_SUTUN];
            this.boruHaritasi = new bool[Sabitler.HARITA_SATIR, Sabitler.HARITA_SUTUN];
            this.yikintiSayac = new int[Sabitler.HARITA_SATIR, Sabitler.HARITA_SUTUN];
            this.yukseklikHaritasi = new int[Sabitler.HARITA_SATIR, Sabitler.HARITA_SUTUN];
            this.rnd = new Random();
            this.Zorluk = zorluk;
            this.Tur = 1;
            this.Gun = 1;
            this.Saat = 8;
            this.Dakika = 0;
            this.OyunHizi = 1;
            this.dakikaBirikim = 0.0;
            this.TakvimTarihi = new DateTime(2026, 3, 1);
            this.MevcutMevsim = AyToMevsim(this.TakvimTarihi.Month);
            this.MevcutHava = HavaDurumu.Gunesli;
            this.MevcutGunZamani = GunZamani.Gunduz;
            this.SicaklikC = SicaklikHesapla();
            this.SebekeSeviyesi = 1;
            this.polisDevriyeTickSayaci = 0;

            double baslangicPara = 8500;
            switch (zorluk)
            {
                case OyunZorlugu.Kolay: baslangicPara = 11500; break;
                case OyunZorlugu.Normal: baslangicPara = 8500; break;
                case OyunZorlugu.Zor: baslangicPara = 5800; break;
            }

            this.hazine = new HazineHesabi(baslangicPara);
            this.baskan = new BelediyeBaskani();
            this.baskan.KullaniciAdi = baskanAdi;
            this.baskan.SehirAdi = sehirAdi;
            this.baskan.GorevTuru = 1;

            this.faturaSistemi = new FaturaSistemi();
            this.Bolgeleme = new BolgelemeSistemi();
            this.filo = new List<SehirTasiti>();
            this.gorevAraclari = new List<GorevAraci>();
            this.misyonlar = new List<Misyon>();
            this.olayGunlugu = new List<string>();

            this.butceGecmisi = new double[Sabitler.GECMIS_UZUNLUGU];
            this.karbonGecmisi = new double[Sabitler.GECMIS_UZUNLUGU];
            this.mutlulukGecmisi = new double[Sabitler.GECMIS_UZUNLUGU];
            this.guvenlikGecmisi = new double[Sabitler.GECMIS_UZUNLUGU];
            this.gecmisSayisi = 0;

            this.Mutluluk = 74.0;
            this.KarbonAyakIzi = 14.0;
            this.GuvenlikPuani = 45.0;

            HaritaCografyasiOlustur();
            MisyonlariHazirla();
            GunlugeYaz(string.Format("Hoş geldiniz Başkan {0}! {1}x{2} {3} ({4}) hazır. Sağ tık sürükleyerek yol döşeyebilirsiniz.",
                baskanAdi, Sabitler.HARITA_SATIR, Sabitler.HARITA_SUTUN, sehirAdi, HaritaTipiAdi));
            MetrikleriGuncelle(true);
        }

        private void HaritaCografyasiOlustur()
        {
            // Tek, sabit ve tamamen karasal harita
            HaritaTohmu = 424242;
            KuzeyDenizMi = false;
            GuneyDenizMi = false;
            BatiDenizMi = false;
            DoguDenizMi = false;
            YukseltiHaritasiOlustur();
        }

        private static float YukseltiDegerNoise(int tohum, int gx, int gy)
        {
            unchecked
            {
                int h = tohum * 374761393 + gx * 668265263 + gy * 2147483647;
                h = (h ^ (h >> 13)) * 1274126177;
                h = h ^ (h >> 16);
                return (h & 0x7FFFFFFF) / 2147483647.0f;
            }
        }

        private static float YumusakNoise2D(int tohum, float x, float y)
        {
            int ix = (int)Math.Floor(x);
            int iy = (int)Math.Floor(y);
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);

            float v00 = YukseltiDegerNoise(tohum, ix, iy);
            float v10 = YukseltiDegerNoise(tohum, ix + 1, iy);
            float v01 = YukseltiDegerNoise(tohum, ix, iy + 1);
            float v11 = YukseltiDegerNoise(tohum, ix + 1, iy + 1);

            float nx0 = v00 + (v10 - v00) * ux;
            float nx1 = v01 + (v11 - v01) * ux;
            return nx0 + (nx1 - nx0) * uy;
        }

        /// <summary>
        /// HaritaTohmu (424242) tabanlı deterministik doğal yükselti ve dağ kümeleri üretir.
        /// Merkez vadi (m ± 16+ geniş alan) tamamen düz (0) kalır; kenar ve köşelerde
        /// organik yeşil tepeler (1), kayalık yamaçlar (2) ve dağ zirveleri (3) oluşur.
        /// </summary>
        private void YukseltiHaritasiOlustur()
        {
            int n = Sabitler.HARITA_SATIR;
            float m = n * 0.5f;
            int tohum = HaritaTohmu;

            // 4 köşe ana dağ masifi + 2 kenar sırtı (r, c, yarıçap, güç)
            float[][] masifler = new float[][]
            {
                // Kuzeybatı Büyük Sıradağları
                new float[] { 7f,  8f,  15f, 1.38f },
                new float[] { 12f, 16f, 10f, 0.85f },
                new float[] { 18f, 6f,  10f, 0.90f },

                // Kuzeydoğu Alpin Zirvesi
                new float[] { 8f,  n - 9f, 15f, 1.35f },
                new float[] { 16f, n - 14f, 9f, 0.80f },
                new float[] { 6f,  n - 21f, 9f, 0.82f },

                // Güneybatı Kayalık Dağları
                new float[] { n - 9f,  9f,  14f, 1.28f },
                new float[] { n - 17f, 12f, 9f,  0.72f },

                // Güneydoğu Yüksek Masif
                new float[] { n - 8f,  n - 8f, 14f, 1.32f },
                new float[] { n - 16f, n - 15f, 9f, 0.78f },

                // Kenar ortalarında alçak tepe/geçit kümeleri (şehir vadi çanağını hissettirir)
                new float[] { 4f,      m - 2f, 10f, 0.68f },
                new float[] { n - 5f,  m + 4f, 9f,  0.64f },
                new float[] { m - 4f,  4f,     9f,  0.66f },
                new float[] { m + 5f,  n - 5f, 9f,  0.64f }
            };

            float[,] ham = new float[n, n];
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    float dx = r - m;
                    float dy = c - m;
                    float merkezMesafe = (float)Math.Sqrt(dx * dx + dy * dy);

                    // Doğal çok oktavlı gürültü
                    float g1 = YumusakNoise2D(tohum + 11, r * 0.085f, c * 0.085f);
                    float g2 = YumusakNoise2D(tohum + 47, r * 0.17f, c * 0.17f);
                    float dalga = (g1 * 0.65f + g2 * 0.35f) - 0.5f; // -0.5..+0.5

                    // Merkez vadi koruma kalkanı: en az m ± 16 (demo ve ana şehir alanı tamamen düz!)
                    float guvenliKutu = Math.Max(Math.Abs(r + 0.5f - m), Math.Abs(c + 0.5f - m));
                    if (guvenliKutu <= 17.5f || merkezMesafe <= 20.5f)
                    {
                        yukseklikHaritasi[r, c] = 0;
                        ham[r, c] = 0f;
                        continue;
                    }

                    // Masif katkısı (en güçlü olanı + diğerlerinden yumuşak birikim)
                    float deger = 0f;
                    for (int i = 0; i < masifler.Length; i++)
                    {
                        float mr = masifler[i][0];
                        float mc = masifler[i][1];
                        float cap = masifler[i][2];
                        float guc = masifler[i][3];
                        float dr = r - mr;
                        float dc = c - mc;
                        float d = (float)Math.Sqrt(dr * dr + dc * dc);
                        if (d < cap)
                        {
                            float t = 1f - (d / cap);
                            float k = t * t * (3f - 2f * t) * guc;
                            if (k > deger) deger = k + deger * 0.18f;
                            else deger += k * 0.22f;
                        }
                    }

                    // Harita dış sınırına yaklaştıkça hafif sırt yükseltisi
                    float kenarMesafe = Math.Min(Math.Min(r, n - 1 - r), Math.Min(c, n - 1 - c));
                    if (kenarMesafe < 6f)
                    {
                        deger += (1f - kenarMesafe / 6f) * 0.22f;
                    }

                    // Organik kıvrım ekle
                    deger += dalga * 0.42f;

                    // Vadi geçiş yumuşatması (guvenliKutu 17.5..22.5)
                    float gecis = (guvenliKutu - 17.5f) / 5.0f;
                    if (gecis < 0f) gecis = 0f;
                    if (gecis > 1f) gecis = 1f;
                    deger *= gecis * gecis * (3f - 2f * gecis);

                    ham[r, c] = deger;
                    int seviye;
                    if (deger >= 1.05f) seviye = 3;
                    else if (deger >= 0.68f) seviye = 2;
                    else if (deger >= 0.34f) seviye = 1;
                    else seviye = 0;

                    yukseklikHaritasi[r, c] = seviye;
                }
            }

            // Tek karelik kopuk sivrilikleri temizle, geçişlerin 1->2->3 şeklinde pürüzsüz olmasını sağla
            for (int gecis = 0; gecis < 2; gecis++)
            {
                for (int r = 1; r < n - 1; r++)
                {
                    for (int c = 1; c < n - 1; c++)
                    {
                        int v = yukseklikHaritasi[r, c];
                        if (v == 0) continue;

                        int ayniVeyaUst = 0;
                        int maxKomsu = 0;
                        int minKomsu = v;
                        int[] drs = new int[] { -1, 1, 0, 0 };
                        int[] dcs = new int[] { 0, 0, -1, 1 };
                        for (int d = 0; d < 4; d++)
                        {
                            int kv = yukseklikHaritasi[r + drs[d], c + dcs[d]];
                            if (kv >= v) ayniVeyaUst++;
                            if (kv > maxKomsu) maxKomsu = kv;
                            if (kv < minKomsu) minKomsu = kv;
                        }

                        if (ayniVeyaUst == 0 && v <= 2)
                        {
                            yukseklikHaritasi[r, c] = maxKomsu;
                        }
                        else if (v - minKomsu > 1)
                        {
                            // Sarp uçurum farklarını en fazla 1 kademeye indir (dağlar doğal teraslı olsun)
                            yukseklikHaritasi[r, c] = minKomsu + 1;
                        }
                    }
                }
            }

            // Merkez vadi koruma kalkanını son kez garantiye al
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    float guvenliKutu = Math.Max(Math.Abs(r + 0.5f - m), Math.Abs(c + 0.5f - m));
                    if (guvenliKutu <= 17.0f) yukseklikHaritasi[r, c] = 0;
                }
            }

            YukseklikImzasiGuncelle();
        }

        private void YukseklikImzasiGuncelle()
        {
            unchecked
            {
                int n = Sabitler.HARITA_SATIR;
                int h = 23;
                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++)
                    {
                        h = h * 31 + yukseklikHaritasi[r, c];
                    }
                }
                YukseklikImzasi = h;
            }
        }

        private void DenizKenariAta(int indeks, bool denizMi)
        {
            switch (indeks)
            {
                case 0: KuzeyDenizMi = denizMi; break;
                case 1: DoguDenizMi = denizMi; break;
                case 2: GuneyDenizMi = denizMi; break;
                case 3: BatiDenizMi = denizMi; break;
            }
        }

        private void MisyonlariHazirla()
        {
            misyonlar.Add(new Misyon("M1", "İlk Yeşil Koridor", "En az 3 bitişik Sosyal Yaşam Parkı kur.", 800));
            misyonlar.Add(new Misyon("M2", "Acil & Güvenlik Ağı", "Polis Merkezi, İtfaiye ve Askeri Komutanlık kur.", 1300));
            misyonlar.Add(new Misyon("M3", "Gelişen Konut Nüfusu", "Ev ve Apartmanlarla nüfusu 220 üzerine çıkar.", 900));
            misyonlar.Add(new Misyon("M4", "A Seviye Eko-Şehir", "Şehir Eko-Notunu A seviyesine yükselt.", 1500));
        }

        public void DemoSehirOlustur()
        {
            hazine.ParaYatir(18000);
            SebekeSeviyesi = 3;

            // 80x80 ince ızgaranın merkezinde (40,40) çoklu-kare binalara göre ferah şehir düzeni
            int m = Sabitler.HARITA_SATIR / 2; // 40

            // Çift Şeritli Ana Bulvarlar
            for (int i = m - 9; i <= m + 9; i++)
            {
                araziHaritasi[m, i] = AraziTipi.CiftSeritliYol;
                araziHaritasi[i, m] = AraziTipi.CiftSeritliYol;
            }

            // Tek Şeritli Çevre Sokakları (4 geniş mahalle adacığı oluşturur)
            for (int i = m - 7; i <= m + 7; i++)
            {
                if (araziHaritasi[m - 6, i] == AraziTipi.DogalYesilAlan) araziHaritasi[m - 6, i] = AraziTipi.TekSeritliYol;
                if (araziHaritasi[m + 6, i] == AraziTipi.DogalYesilAlan) araziHaritasi[m + 6, i] = AraziTipi.TekSeritliYol;
                if (araziHaritasi[i, m - 7] == AraziTipi.DogalYesilAlan) araziHaritasi[i, m - 7] = AraziTipi.TekSeritliYol;
                if (araziHaritasi[i, m + 7] == AraziTipi.DogalYesilAlan) araziHaritasi[i, m + 7] = AraziTipi.TekSeritliYol;
            }

            // Sol-Üst Mahalle: Müstakil Evler (1x1), Apartman (2x1), Polis Merkezi (2x2)
            YapiInsaEt(new MustakilEv(m - 5, m - 6), true);
            YapiInsaEt(new MustakilEv(m - 5, m - 5), true);
            YapiInsaEt(new MustakilEv(m - 5, m - 4), true);
            YapiInsaEt(new MustakilEv(m - 5, m - 3), true);
            YapiInsaEt(new MustakilEv(m - 4, m - 6), true);
            YapiInsaEt(new MustakilEv(m - 3, m - 6), true);
            YapiInsaEt(new EkoApartman(m - 2, m - 4), true);
            YapiInsaEt(new PolisMerkezi(m - 2, m - 2), true);

            // Sağ-Üst Mahalle: Apartmanlar (2x1), Gökdelen (2x2), İtfaiye Merkezi (2x2)
            EkoApartman kule1 = new EkoApartman(m - 5, m + 1);
            YapiInsaEt(kule1, true);
            kule1.SeviyeAtla();
            kule1.SeviyeAtla();

            EkoApartman kule2 = new EkoApartman(m - 5, m + 3);
            YapiInsaEt(kule2, true);
            kule2.SeviyeAtla();

            Gokdelen gokdelen = new Gokdelen(m - 2, m + 4);
            YapiInsaEt(gokdelen, true);

            YapiInsaEt(new ItfaiyeMerkezi(m - 2, m + 1), true);

            // Sol-Alt Mahalle: Okul & Sağlık (3x2), Sosyal Park (2x2), Geri Dönüşüm (2x2)
            YapiInsaEt(new SaglikVeEgitimMerkezi(m + 1, m - 6), true);
            YapiInsaEt(new SehirParki(m + 1, m - 3), true);
            YapiInsaEt(new GeriDonusumMerkezi(m + 4, m - 3), true);

            // Sağ-Alt Mahalle: Sosyal Park (2x2), Askeri Komutanlık (3x3), Sanayi Tesisi (3x3)
            YapiInsaEt(new SehirParki(m + 1, m + 1), true);
            YapiInsaEt(new AskeriKomutanlik(m + 3, m + 1), true);
            YapiInsaEt(new SanayiTesisi(m + 1, m + 4), true);

            // Rüzgar potansiyelini göstermek için merkeze en yakın yüksek sırtlara (kot 2) 2 adet Rüzgar Türbini yerleştir
            int eklenenTurbin = 0;
            int[] adayR = new int[2] { -1, -1 };
            int[] adayC = new int[2] { -1, -1 };
            int[] enIyiMes = new int[2] { 9999, 9999 };
            for (int r = 6; r < Sabitler.HARITA_SATIR - 6; r++)
            {
                for (int c = 6; c < Sabitler.HARITA_SUTUN - 6; c++)
                {
                    if (yukseklikHaritasi[r, c] != 2 || !AlanInsaIcinUygunMu(r, c, 1, 1, true)) continue;
                    int mes = Math.Abs(r - m) + Math.Abs(c - m);
                    if (mes < enIyiMes[0])
                    {
                        enIyiMes[0] = mes;
                        adayR[0] = r;
                        adayC[0] = c;
                    }
                    else if (adayR[0] >= 0 && Math.Abs(r - adayR[0]) + Math.Abs(c - adayC[0]) >= 6 && mes < enIyiMes[1])
                    {
                        enIyiMes[1] = mes;
                        adayR[1] = r;
                        adayC[1] = c;
                    }
                }
            }
            for (int i = 0; i < 2; i++)
            {
                if (adayR[i] >= 0)
                {
                    YapiInsaEt(new RuzgarTurbini(adayR[i], adayC[i]), true);
                    eklenenTurbin++;
                }
            }
            if (eklenenTurbin == 0)
            {
                for (int r = 6; r < Sabitler.HARITA_SATIR - 6 && eklenenTurbin < 2; r++)
                {
                    for (int c = 6; c < Sabitler.HARITA_SUTUN - 6 && eklenenTurbin < 2; c++)
                    {
                        if (yukseklikHaritasi[r, c] == 1 && AlanInsaIcinUygunMu(r, c, 1, 1, true))
                        {
                            YapiInsaEt(new RuzgarTurbini(r, c), true);
                            eklenenTurbin++;
                            c += 5;
                        }
                    }
                }
            }

            FiloAraciEkle(new ElektrikliOtobus("EcoBus-01"));
            FiloAraciEkle(new OtonomGuvenlikDronu("GuardDrone-X1"));
            faturaSistemi.FaturaEkle("elektrik", 180);
            faturaSistemi.FaturaEkle("su", 120);

            // Demo açılışında oyuncunun hemen görmesi için ilk polis devriyesini 5 saniye sonra başlatacak şekilde sayacı ayarla
            polisDevriyeTickSayaci = BIR_DAKIKA_TICK - 55;

            GunlugeYaz("Demo Şehir yüklendi! Polis araçları 1 dk'da bir yetki sınırında devriye atar, İtfaiye yangın anında çıkar.");
            MetrikleriGuncelle(true);
        }

        // =========================================================================
        // POLİS (1 DK YETKİ SINIRI DEVRİYESİ) VE İTFAİYE (YANGIN MÜDAHALESİ) AI
        // =========================================================================

        private void BinaIcinGorevAraciKaydet(Yapi yapi)
        {
            if (yapi is PolisMerkezi)
            {
                gorevAraclari.Add(new GorevAraci(GorevAraciTipi.PolisDevriye, yapi));
            }
            else if (yapi is ItfaiyeMerkezi)
            {
                gorevAraclari.Add(new GorevAraci(GorevAraciTipi.ItfaiyeKamyonu, yapi));
            }
        }

        private void BinaGorevAraciniSil(Yapi yapi)
        {
            for (int i = gorevAraclari.Count - 1; i >= 0; i--)
            {
                if (gorevAraclari[i].MerkezBina == yapi)
                {
                    gorevAraclari.RemoveAt(i);
                }
            }
        }

        public bool MerkezAraciGarajdaMi(Yapi merkez)
        {
            foreach (GorevAraci a in gorevAraclari)
            {
                if (a.MerkezBina == merkez)
                {
                    return !a.SahadaAktifMi;
                }
            }
            return true;
        }

        /// <summary>
        /// Her 90ms animasyon adımında:
        /// 1) 1 dakikalık (60 sn) polis devriye zamanlayıcısını kontrol eder ve yetki sınırında devriye çıkarır.
        /// 2) Sahadaki polis ve itfaiye araçlarını ilerletir.
        /// 3) İtfaiye yoksa yanan binalara hafif hasar uygular; bekleyen yangın varsa boşalan itfaiyeyi sevk eder.
        /// </summary>
        /// <summary>
        /// Polis ve İtfaiye görev araçlarının hareketini ve yangın söndürme adımını gerçek deltaTime (saniye) ile günceller.
        /// </summary>
        public bool GorevAraclariniGuncelle(float deltaTime)
        {
            if (OyunHizi == 0) return false;
            bool durumDegisti = false;
            foreach (GorevAraci arac in gorevAraclari)
            {
                bool yanginSondu;
                Yapi sonenBina;
                arac.AdimGuncelle(deltaTime, out yanginSondu, out sonenBina);
                if (yanginSondu && sonenBina != null)
                {
                    MutlulukDegistir(2.0);
                    GunlugeYaz(string.Format("[YANGIN SÖNDÜRÜLDÜ] İtfaiye ekibi {0} ({1}) yangınını söndürdü, merkeze dönüyor!",
                        sonenBina.Ad, sonenBina.Kod));
                    durumDegisti = true;
                }
            }
            return durumDegisti;
        }

        public bool AracVeAcilDurumlariGuncelle(int animasyonAdimi)
        {
            if (OyunHizi == 0) return false;
            bool durumDegisti = false;

            // 1) 1 Dakikada Bir (666 * 90ms ≈ 60 sn) Polis Devriyesi
            polisDevriyeTickSayaci++;
            if (polisDevriyeTickSayaci >= BIR_DAKIKA_TICK)
            {
                polisDevriyeTickSayaci = 0;
                if (TumPolisMerkezlerindenDevriyeCikar())
                {
                    durumDegisti = true;
                }
            }

            // 1.5) Yıkılan yapı/yol karelerinin gizli 2 dakikalık (timerı gösterilmeyen) yeşerme sayacı
            for (int r = 0; r < Sabitler.HARITA_SATIR; r++)
            {
                for (int c = 0; c < Sabitler.HARITA_SUTUN; c++)
                {
                    if (yikintiSayac[r, c] > 0)
                    {
                        if (harita[r, c] != null || araziHaritasi[r, c] != AraziTipi.YikilmisBinaTopragi)
                        {
                            yikintiSayac[r, c] = 0;
                        }
                        else
                        {
                            yikintiSayac[r, c]--;
                            if (yikintiSayac[r, c] == 0)
                            {
                                araziHaritasi[r, c] = AraziTipi.DogalYesilAlan;
                                durumDegisti = true;
                            }
                        }
                    }
                }
            }

            // 2) Görev araçlarını güncelleme işlemi artık gerçek deltaTime ile GorevAraclariniGuncelle(dt) içinde yapılır.

            // 3) Aktif yangın kontrolü: Boşta itfaiye varsa müdahale edilmeyen yangına yönlendir; yoksa yavaş hasar
            if (animasyonAdimi % 15 == 0)
            {
                foreach (Yapi y in TumYapilariGetir())
                {
                    if (!y.YanginVarMi) continue;

                    bool mudahaleEdiliyor = false;
                    foreach (GorevAraci a in gorevAraclari)
                    {
                        if (a.Tip == GorevAraciTipi.ItfaiyeKamyonu && a.HedefYananBina == y)
                        {
                            mudahaleEdiliyor = true;
                            break;
                        }
                    }

                    if (!mudahaleEdiliyor)
                    {
                        if (!YanginaItfaiyeSevkEt(y))
                        {
                            // Şehirde müsait itfaiye yoksa bina yangın hasarı alır
                            y.HasarAl(2);
                            if (y.YanginSondurAdimi(4.0))
                            {
                                GunlugeYaz(string.Format("[YANGIN HASARI] {0} ({1}) itfaiye müdahalesi olmadan yandı (Can: %{2}).",
                                    y.Ad, y.Kod, y.Dayaniklilik));
                                durumDegisti = true;
                            }
                        }
                    }
                }
            }

            return durumDegisti;
        }

        public bool TumPolisMerkezlerindenDevriyeCikar()
        {
            bool cikanOldu = false;
            foreach (GorevAraci arac in gorevAraclari)
            {
                if (arac.Tip == GorevAraciTipi.PolisDevriye &&
                    !arac.SahadaAktifMi &&
                    !arac.MerkezBina.InsaatHalindeMi &&
                    !arac.MerkezBina.DevreDisiMi)
                {
                    PolisMerkezi pm = (PolisMerkezi)arac.MerkezBina;
                    List<Point> rota = PolisDevriyeRotasiOlustur(pm);
                    if (rota.Count >= 2)
                    {
                        arac.PolisDevriyesiBaslat(rota);
                        cikanOldu = true;
                    }
                }
            }

            if (cikanOldu)
            {
                GunlugeYaz("[POLİS DEVRİYESİ] Polis araçları yetki sınırları içindeki caddelerde 1 dk'lık devriyeye çıktı.");
            }
            return cikanOldu;
        }

        public void TekPolisMerkeziDevriyeCikar(PolisMerkezi pm)
        {
            foreach (GorevAraci arac in gorevAraclari)
            {
                if (arac.MerkezBina == pm && !arac.SahadaAktifMi)
                {
                    List<Point> rota = PolisDevriyeRotasiOlustur(pm);
                    if (rota.Count >= 2)
                    {
                        arac.PolisDevriyesiBaslat(rota);
                    }
                }
            }
        }

        /// <summary>
        /// Polis Merkezinin yalnızca yetki sınırları (KorumaYaricapi) içindeki asfalt yollarda gezinen
        /// ve tekrar Polis Merkezine geri dönen devriye rotası üretir.
        /// </summary>
        private List<Point> PolisDevriyeRotasiOlustur(PolisMerkezi pm)
        {
            List<Point> rota = new List<Point>();
            Point merkez = new Point(pm.Satir, pm.Sutun);
            rota.Add(merkez);

            int yaricap = pm.KorumaYaricapi;

            // Yetki sınırı içindeki en yakın yol karesini bul
            Point baslangicYol = new Point(-1, -1);
            int enKisaMesafe = 999;

            for (int r = 0; r < Sabitler.HARITA_SATIR; r++)
            {
                for (int c = 0; c < Sabitler.HARITA_SUTUN; c++)
                {
                    int m = Math.Abs(r - pm.Satir) + Math.Abs(c - pm.Sutun);
                    if (m <= yaricap && YolVarMi(r, c) && m < enKisaMesafe)
                    {
                        enKisaMesafe = m;
                        baslangicYol = new Point(r, c);
                    }
                }
            }

            // Yetki sınırında hiç yol döşenmemişse binanın hemen çevresinde kısa çevre turu atıp dönsün
            if (baslangicYol.X < 0)
            {
                int[,] cevre = new int[,] { { 0, 1 }, { 1, 1 }, { 1, 0 }, { 1, -1 }, { 0, -1 }, { -1, 0 } };
                for (int i = 0; i < 6; i++)
                {
                    int nr = pm.Satir + cevre[i, 0];
                    int nc = pm.Sutun + cevre[i, 1];
                    if (nr >= 0 && nr < Sabitler.HARITA_SATIR && nc >= 0 && nc < Sabitler.HARITA_SUTUN && harita[nr, nc] == null && !DagVarMi(nr, nc))
                    {
                        rota.Add(new Point(nr, nc));
                    }
                }
                rota.Add(merkez);
                return rota;
            }

            // Merkezden başlangıç yoluna bağlan
            List<Point> cikisBaglantisi = EnKisaYolBul(merkez, baslangicYol, true, pm);
            for (int i = 1; i < cikisBaglantisi.Count; i++) rota.Add(cikisBaglantisi[i]);

            // Yetki sınırı içindeki bağlantılı yollarda 14 adıma kadar devriye gezintisi yap
            Point mevcut = baslangicYol;
            Point onceki = merkez;
            HashSet<int> ziyaret = new HashSet<int>();
            int[] drs = new int[] { -1, 0, 1, 0 };
            int[] dcs = new int[] { 0, 1, 0, -1 };

            for (int adim = 0; adim < 14; adim++)
            {
                ziyaret.Add(mevcut.X * Sabitler.HARITA_SUTUN + mevcut.Y);
                List<Point> adaylar = new List<Point>();
                List<Point> yedekAdaylar = new List<Point>();

                for (int d = 0; d < 4; d++)
                {
                    int nr = mevcut.X + drs[d];
                    int nc = mevcut.Y + dcs[d];
                    if (nr < 0 || nr >= Sabitler.HARITA_SATIR || nc < 0 || nc >= Sabitler.HARITA_SUTUN) continue;
                    if (DagVarMi(nr, nc)) continue;

                    int mesafe = Math.Abs(nr - pm.Satir) + Math.Abs(nc - pm.Sutun);
                    if (mesafe > yaricap || !YolVarMi(nr, nc)) continue;

                    Point aday = new Point(nr, nc);
                    if (!ziyaret.Contains(nr * Sabitler.HARITA_SUTUN + nc))
                    {
                        adaylar.Add(aday);
                    }
                    else if (aday.X != onceki.X || aday.Y != onceki.Y)
                    {
                        yedekAdaylar.Add(aday);
                    }
                }

                Point secilen;
                if (adaylar.Count > 0)
                {
                    secilen = adaylar[rnd.Next(0, adaylar.Count)];
                }
                else if (yedekAdaylar.Count > 0)
                {
                    secilen = yedekAdaylar[rnd.Next(0, yedekAdaylar.Count)];
                }
                else if (onceki.X != merkez.X || onceki.Y != merkez.Y)
                {
                    secilen = onceki;
                }
                else
                {
                    break;
                }

                rota.Add(secilen);
                onceki = mevcut;
                mevcut = secilen;
            }

            // Devriye bitince yetki sınırındaki yollardan merkeze dönüş rotası ekle
            List<Point> donus = EnKisaYolBul(mevcut, merkez, true, pm);
            for (int i = 1; i < donus.Count; i++)
            {
                rota.Add(donus[i]);
            }
            if (rota[rota.Count - 1].X != merkez.X || rota[rota.Count - 1].Y != merkez.Y)
            {
                rota.Add(merkez);
            }

            return rota;
        }

        /// <summary>
        /// Şehirdeki bir evde (Müstakil Ev veya Çok Katlı Apartman) yangın çıkarır ve en yakın İtfaiye Aracını sevk eder!
        /// </summary>
        public string KonutYanginiBaslat(Random r)
        {
            List<Yapi> konutlar = new List<Yapi>();
            foreach (Yapi y in TumYapilariGetir())
            {
                if (!y.InsaatHalindeMi && !y.YanginVarMi && (y is MustakilEv || y is EkoApartman || y is Gokdelen))
                {
                    konutlar.Add(y);
                }
            }

            if (konutlar.Count == 0)
            {
                return "[BİLGİ] Şehirde yangın çıkabilecek tamamlanmış bir konut (Ev/Apartman) bulunmuyor.";
            }

            Yapi hedefEv = konutlar[r.Next(0, konutlar.Count)];
            hedefEv.YanginBaslat();
            hedefEv.HasarAl(10);

            bool sevkEdildi = YanginaItfaiyeSevkEt(hedefEv);
            string mesaj;
            if (sevkEdildi)
            {
                mesaj = string.Format("[YANGIN ALARMI!] {0} ({1}) [{2},{3}] parselinde yangın çıktı! 112 İtfaiye aracı olay yerine sevk edildi!",
                    hedefEv.Ad, hedefEv.Kod, hedefEv.Satir + 1, hedefEv.Sutun + 1);
            }
            else
            {
                mesaj = string.Format("[KRİTİK YANGIN!] {0} ({1}) [{2},{3}] yanıyor fakat müsait İtfaiye Merkezi yok! Acilen İtfaiye Merkezi kurun!",
                    hedefEv.Ad, hedefEv.Kod, hedefEv.Satir + 1, hedefEv.Sutun + 1);
            }

            GunlugeYaz(mesaj);
            MetrikleriGuncelle(false);
            return mesaj;
        }

        private bool YanginaItfaiyeSevkEt(Yapi yananEv)
        {
            GorevAraci enYakinItfaiye = null;
            int enKisa = 9999;

            foreach (GorevAraci a in gorevAraclari)
            {
                if (a.Tip == GorevAraciTipi.ItfaiyeKamyonu &&
                    !a.SahadaAktifMi &&
                    !a.MerkezBina.InsaatHalindeMi &&
                    !a.MerkezBina.DevreDisiMi)
                {
                    int m = Math.Abs(a.MerkezBina.Satir - yananEv.Satir) + Math.Abs(a.MerkezBina.Sutun - yananEv.Sutun);
                    if (m < enKisa)
                    {
                        enKisa = m;
                        enYakinItfaiye = a;
                    }
                }
            }

            if (enYakinItfaiye == null) return false;

            // Yanan evin hemen bitişiğindeki en uygun yol (veya açık alan) karesini hedefle
            Point merkezNokta = new Point(enYakinItfaiye.MerkezBina.Satir, enYakinItfaiye.MerkezBina.Sutun);
            Point hedefDurak = YananEvDuragiBul(yananEv, merkezNokta);
            List<Point> rota = EnKisaYolBul(merkezNokta, hedefDurak, false, null);

            enYakinItfaiye.YanginGoreviBaslat(yananEv, rota);
            return true;
        }

        private Point YananEvDuragiBul(Yapi yananEv, Point kaynak)
        {
            int[] drs = new int[] { -1, 0, 1, 0 };
            int[] dcs = new int[] { 0, 1, 0, -1 };
            Point enIyi = new Point(yananEv.Satir, yananEv.Sutun);
            int enDusukPuan = 99999;

            for (int d = 0; d < 4; d++)
            {
                int nr = yananEv.Satir + drs[d];
                int nc = yananEv.Sutun + dcs[d];
                if (nr < 0 || nr >= Sabitler.HARITA_SATIR || nc < 0 || nc >= Sabitler.HARITA_SUTUN) continue;

                int puan = Math.Abs(nr - kaynak.X) + Math.Abs(nc - kaynak.Y);
                if (YolVarMi(nr, nc)) puan -= 50; // Yol olan bitişik cepheyi tercih et
                else if (harita[nr, nc] != null) puan += 200;

                if (puan < enDusukPuan)
                {
                    enDusukPuan = puan;
                    enIyi = new Point(nr, nc);
                }
            }
            return enIyi;
        }

        /// <summary>
        /// Asfalt yolları önceliklendiren (maliyet=1, açık arazi=7) ve dağlardan kaçınan
        /// ikili min-heap tabanlı O((V+E) log V) Dijkstra en kısa yol algoritması.
        /// 80×80 (6400 kare) haritada dahi milisaniye altında çalışır.
        /// </summary>
        private List<Point> EnKisaYolBul(Point baslangic, Point hedef, bool yetkiSiniriKisitli, PolisMerkezi pm)
        {
            int n = Sabitler.HARITA_SATIR;
            int toplam = n * n;
            int[] maliyet = new int[toplam];
            int[] ebeveyn = new int[toplam];
            bool[] islendi = new bool[toplam];

            for (int i = 0; i < toplam; i++)
            {
                maliyet[i] = 999999;
                ebeveyn[i] = -1;
            }

            int basIdx = baslangic.X * n + baslangic.Y;
            int hedefIdx = hedef.X * n + hedef.Y;
            maliyet[basIdx] = 0;

            // Basit ve hızlı ikili min-heap (C# 7.3 uyumlu)
            int[] heapNode = new int[toplam + 16];
            int[] heapCost = new int[toplam + 16];
            int heapBoy = 0;

            heapNode[heapBoy] = basIdx;
            heapCost[heapBoy] = 0;
            heapBoy++;

            int[] drs = new int[] { -1, 0, 1, 0 };
            int[] dcs = new int[] { 0, 1, 0, -1 };

            while (heapBoy > 0)
            {
                int uIdx = heapNode[0];
                int uCost = heapCost[0];
                heapBoy--;
                if (heapBoy > 0)
                {
                    int sonNode = heapNode[heapBoy];
                    int sonCost = heapCost[heapBoy];
                    int idx = 0;
                    while (true)
                    {
                        int sol = idx * 2 + 1;
                        if (sol >= heapBoy) break;
                        int sag = sol + 1;
                        int enKucuk = (sag < heapBoy && heapCost[sag] < heapCost[sol]) ? sag : sol;
                        if (sonCost <= heapCost[enKucuk]) break;
                        heapNode[idx] = heapNode[enKucuk];
                        heapCost[idx] = heapCost[enKucuk];
                        idx = enKucuk;
                    }
                    heapNode[idx] = sonNode;
                    heapCost[idx] = sonCost;
                }

                if (islendi[uIdx]) continue;
                islendi[uIdx] = true;
                if (uIdx == hedefIdx) break;

                int ur = uIdx / n;
                int uc = uIdx % n;
                int uYuk = yukseklikHaritasi[ur, uc];

                for (int d = 0; d < 4; d++)
                {
                    int vr = ur + drs[d];
                    int vc = uc + dcs[d];
                    if (vr < 0 || vr >= n || vc < 0 || vc >= n) continue;

                    int vIdx = vr * n + vc;
                    if (islendi[vIdx]) continue;

                    bool hedefKare = (vIdx == hedefIdx);
                    if (!hedefKare && DagVarMi(vr, vc)) continue;

                    if (yetkiSiniriKisitli && pm != null)
                    {
                        int m = Math.Abs(vr - pm.Satir) + Math.Abs(vc - pm.Sutun);
                        if (m > pm.KorumaYaricapi + 1) continue;
                    }

                    int yukFark = Math.Abs(yukseklikHaritasi[vr, vc] - uYuk);
                    int gecisMaliyeti;
                    if (YolVarMi(vr, vc)) gecisMaliyeti = 1;
                    else if (harita[vr, vc] == null || hedefKare) gecisMaliyeti = 7 + yukFark * 4;
                    else gecisMaliyeti = 45; // Başka binanın üstünden geçmekten kaçın

                    int yeniM = uCost + gecisMaliyeti;
                    if (yeniM < maliyet[vIdx])
                    {
                        maliyet[vIdx] = yeniM;
                        ebeveyn[vIdx] = uIdx;

                        if (heapBoy >= heapNode.Length)
                        {
                            int yeniCap = heapNode.Length * 2;
                            Array.Resize(ref heapNode, yeniCap);
                            Array.Resize(ref heapCost, yeniCap);
                        }

                        int ins = heapBoy;
                        heapBoy++;
                        while (ins > 0)
                        {
                            int ata = (ins - 1) >> 1;
                            if (yeniM >= heapCost[ata]) break;
                            heapNode[ins] = heapNode[ata];
                            heapCost[ins] = heapCost[ata];
                            ins = ata;
                        }
                        heapNode[ins] = vIdx;
                        heapCost[ins] = yeniM;
                    }
                }
            }

            List<Point> sonuc = new List<Point>();
            if (maliyet[hedefIdx] >= 999999)
            {
                sonuc.Add(baslangic);
                sonuc.Add(hedef);
                return sonuc;
            }

            int curIdx = hedefIdx;
            while (curIdx != -1)
            {
                sonuc.Add(new Point(curIdx / n, curIdx % n));
                if (curIdx == basIdx) break;
                curIdx = ebeveyn[curIdx];
            }
            sonuc.Reverse();
            return sonuc;
        }

        // =========================================================================
        // HARİTA, YOL, İNŞAAT VE TUR METOTLARI
        // =========================================================================

        public bool BoruVarMi(int satir, int sutun)
        {
            if (satir < 0 || satir >= Sabitler.HARITA_SATIR || sutun < 0 || sutun >= Sabitler.HARITA_SUTUN)
                return false;
            return boruHaritasi[satir, sutun];
        }

        public const double BORU_MALIYETI = 25.0;

        /// <summary>
        /// Belirtilen parsele yer altı su borusu döşer (normal modda görünmez, boru inşa modunda silüet olarak görünür).
        /// </summary>
        public string BoruInsaEt(int satir, int sutun)
        {
            if (satir < 0 || satir >= Sabitler.HARITA_SATIR || sutun < 0 || sutun >= Sabitler.HARITA_SUTUN)
                return "Geçersiz parsel.";
            if (boruHaritasi[satir, sutun])
                return "Bu parselde zaten boru hattı var.";
            if (!hazine.ParaCek(BORU_MALIYETI))
                return string.Format("Boru döşemek için en az {0:F0} EcoTL gereklidir!", BORU_MALIYETI);

            boruHaritasi[satir, sutun] = true;
            SuBaglantilariniHesapla();
            return string.Format("[{0},{1}] parseline su borusu döşendi (-{2:F0} EcoTL).", satir + 1, sutun + 1, BORU_MALIYETI);
        }

        public bool BoruBirimDoseSessiz(int satir, int sutun, out double odenenMaliyet, out bool butceYetersiz)
        {
            odenenMaliyet = 0;
            butceYetersiz = false;
            if (satir < 0 || satir >= Sabitler.HARITA_SATIR || sutun < 0 || sutun >= Sabitler.HARITA_SUTUN)
                return false;
            if (boruHaritasi[satir, sutun]) return false;

            if (!hazine.ParaCek(BORU_MALIYETI))
            {
                butceYetersiz = true;
                return false;
            }

            boruHaritasi[satir, sutun] = true;
            odenenMaliyet = BORU_MALIYETI;
            SuBaglantilariniHesapla();
            return true;
        }

        public string BoruKaldir(int satir, int sutun)
        {
            if (!BoruVarMi(satir, sutun)) return "Bu parselde boru hattı yok.";
            boruHaritasi[satir, sutun] = false;
            hazine.ParaYatir(BORU_MALIYETI);
            SuBaglantilariniHesapla();
            return string.Format("[{0},{1}] su borusu kaldırıldı (+{2:F0} EcoTL).", satir + 1, sutun + 1, BORU_MALIYETI);
        }

        /// <summary>
        /// Su Pompa İstasyonlarından başlayıp boru ağı üzerinden BFS flood-fill çalıştırarak
        /// her binanın SuyaBagliMi durumunu günceller. Yalnızca boru/bina değişiminde çağrılır.
        /// </summary>
        public void SuBaglantilariniHesapla()
        {
            int n = Sabitler.HARITA_SATIR;
            bool[,] suluHucre = new bool[n, n];
            Queue<Point> kuyruk = new Queue<Point>();
            int[] drs = { -1, 1, 0, 0 };
            int[] dcs = { 0, 0, -1, 1 };

            List<Yapi> tumYapilar = TumYapilariGetir();
            foreach (Yapi y in tumYapilar)
            {
                if (y is SuPompasi && !y.InsaatHalindeMi && y.Dayaniklilik > 0)
                {
                    y.SuyaBagliMi = true;
                    for (int r = y.Satir; r < y.Satir + y.BoyutSatir; r++)
                    {
                        for (int c = y.Sutun; c < y.Sutun + y.BoyutSutun; c++)
                        {
                            if (r < 0 || r >= n || c < 0 || c >= n) continue;
                            if (!suluHucre[r, c])
                            {
                                suluHucre[r, c] = true;
                                kuyruk.Enqueue(new Point(r, c));
                            }
                        }
                    }
                }
                else
                {
                    y.SuyaBagliMi = (y is SehirParki);
                }
            }

            // BFS flood-fill yalnızca döşeli boru hücreleri üzerinden yayılır
            while (kuyruk.Count > 0)
            {
                Point p = kuyruk.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    int nr = p.X + drs[d];
                    int nc = p.Y + dcs[d];
                    if (nr < 0 || nr >= n || nc < 0 || nc >= n) continue;
                    if (suluHucre[nr, nc]) continue;
                    if (boruHaritasi[nr, nc])
                    {
                        suluHucre[nr, nc] = true;
                        kuyruk.Enqueue(new Point(nr, nc));
                    }
                }
            }

            // Bir binanın kendi hücresi veya 4-komşusu sulu ağdaysa suya bağlı sayılır
            foreach (Yapi y in tumYapilar)
            {
                if (y is SuPompasi || y is SehirParki) continue;
                bool bagli = false;
                for (int r = y.Satir; r < y.Satir + y.BoyutSatir && !bagli; r++)
                {
                    for (int c = y.Sutun; c < y.Sutun + y.BoyutSutun && !bagli; c++)
                    {
                        if (r >= 0 && r < n && c >= 0 && c < n && suluHucre[r, c])
                        {
                            bagli = true;
                            break;
                        }
                        for (int d = 0; d < 4; d++)
                        {
                            int nr = r + drs[d];
                            int nc = c + dcs[d];
                            if (nr >= 0 && nr < n && nc >= 0 && nc < n && suluHucre[nr, nc])
                            {
                                bagli = true;
                                break;
                            }
                        }
                    }
                }
                y.SuyaBagliMi = bagli;
            }
        }

        public AraziTipi AraziTipiGetir(int satir, int sutun)
        {
            if (satir < 0 || satir >= Sabitler.HARITA_SATIR || sutun < 0 || sutun >= Sabitler.HARITA_SUTUN)
                return AraziTipi.DogalYesilAlan;
            return araziHaritasi[satir, sutun];
        }

        public int YukseklikGetir(int satir, int sutun)
        {
            if (satir < 0 || satir >= Sabitler.HARITA_SATIR || sutun < 0 || sutun >= Sabitler.HARITA_SUTUN)
                return 0;
            return yukseklikHaritasi[satir, sutun];
        }

        public bool DagVarMi(int satir, int sutun)
        {
            return YukseklikGetir(satir, sutun) >= 2;
        }

        public bool TepeVarMi(int satir, int sutun)
        {
            return YukseklikGetir(satir, sutun) == 1;
        }

        public YolYonu YolYonuGetir(int satir, int sutun)
        {
            if (satir < 0 || satir >= Sabitler.HARITA_SATIR || sutun < 0 || sutun >= Sabitler.HARITA_SUTUN)
                return YolYonu.CiftYonlu;
            return yolYonuHaritasi[satir, sutun];
        }

        /// <summary>
        /// Mevcut bir tek şeritli yol hücresine çift yönlü veya tek yönlü trafik işareti atar.
        /// (Çift şeritli bulvarlar zaten kendi şeridinde çift yönlü çalışır.)
        /// </summary>
        public string YolYonuAyarla(int satir, int sutun, YolYonu yon)
        {
            if (!YolVarMi(satir, sutun))
            {
                return "Yön işareti yalnızca yol olan bir parsele eklenebilir.";
            }
            if (AraziTipiGetir(satir, sutun) == AraziTipi.CiftSeritliYol)
            {
                return "Çift şeritli bulvar zaten iki yönlü şeritlidir; yön işareti yalnızca tek şeritli yollara uygulanır.";
            }
            yolYonuHaritasi[satir, sutun] = yon;
            string yonMetin = yon == YolYonu.CiftYonlu ? "Çift Yönlü"
                : (yon == YolYonu.Kuzey ? "Tek Yön (Kuzey ↑)"
                : (yon == YolYonu.Guney ? "Tek Yön (Güney ↓)"
                : (yon == YolYonu.Dogu ? "Tek Yön (Doğu →)" : "Tek Yön (Batı ←)")));
            GunlugeYaz(string.Format("[YOL YÖNÜ] [{0},{1}] → {2}", satir + 1, sutun + 1, yonMetin));
            return string.Format("Yol yönü güncellendi: {0}", yonMetin);
        }

        /// <summary>
        /// (kaynakR, kaynakC) -> (hedefR, hedefC) geçişinin tek şeritli + tek yönlü yol kurallarına
        /// uygun olup olmadığını döner. Çift şeritli bulvarlar kısıtlanmaz.
        /// </summary>
        public bool YolGecisiUygunMu(int kaynakR, int kaynakC, int hedefR, int hedefC)
        {
            if (!YolVarMi(hedefR, hedefC)) return false;

            int dr = hedefR - kaynakR;
            int dc = hedefC - kaynakC;

            if (AraziTipiGetir(kaynakR, kaynakC) == AraziTipi.TekSeritliYol)
            {
                YolYonu kaynakYon = YolYonuGetir(kaynakR, kaynakC);
                if (kaynakYon != YolYonu.CiftYonlu && !YonVektoruEslesirMi(kaynakYon, dr, dc))
                {
                    return false;
                }
            }

            if (AraziTipiGetir(hedefR, hedefC) == AraziTipi.TekSeritliYol)
            {
                YolYonu hedefYon = YolYonuGetir(hedefR, hedefC);
                if (hedefYon != YolYonu.CiftYonlu && !YonVektoruEslesirMi(hedefYon, dr, dc))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool YonVektoruEslesirMi(YolYonu yon, int dr, int dc)
        {
            switch (yon)
            {
                case YolYonu.Kuzey: return dr == -1 && dc == 0;
                case YolYonu.Guney: return dr == 1 && dc == 0;
                case YolYonu.Dogu: return dr == 0 && dc == 1;
                case YolYonu.Bati: return dr == 0 && dc == -1;
                default: return true;
            }
        }

        public bool YolVarMi(int satir, int sutun)
        {
            AraziTipi tip = AraziTipiGetir(satir, sutun);
            return tip == AraziTipi.TekSeritliYol || tip == AraziTipi.CiftSeritliYol;
        }

        /// <summary>
        /// Bir parselin 4 komşu karesinden (kuzey, güney, doğu, batı) en az birinde yol olup olmadığını döndürür.
        /// </summary>
        public bool HaritaYolBaglantisiVarMi(int satir, int sutun)
        {
            return YolVarMi(satir - 1, sutun)
                || YolVarMi(satir + 1, sutun)
                || YolVarMi(satir, sutun - 1)
                || YolVarMi(satir, sutun + 1);
        }

        /// <summary>
        /// Şehir Parkı ve Rüzgar Türbini yoldan muaftır (türbinler yüksek rüzgarlı tepelere kurulabilir);
        /// diğer tüm binalar çalışmak için kapladığı karelerin çevresinden yola bağlı olmalıdır.
        /// </summary>
        public bool YapiYolaBagliMi(Yapi y)
        {
            if (y == null) return false;
            if (y is SehirParki || y is RuzgarTurbini || y is PeyzajSusu) return true;
            for (int r = y.Satir; r < y.Satir + y.BoyutSatir; r++)
            {
                for (int c = y.Sutun; c < y.Sutun + y.BoyutSutun; c++)
                {
                    if (HaritaYolBaglantisiVarMi(r, c)) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Yükselti ve mevcut hava durumuna bağlı yerel rüzgar çarpanını hesaplar.
        /// Vadi (0) = düşük rüzgar, tepe (1) = orta-yüksek, yüksek sırt (2) = güçlü rüzgar.
        /// </summary>
        public double RuzgarGucuHesapla(int satir, int sutun)
        {
            double havaCarpani = 0.85;
            switch (MevcutHava)
            {
                case HavaDurumu.Ruzgarli: havaCarpani = 1.38; break;
                case HavaDurumu.Firtinali: havaCarpani = 1.30; break;
                case HavaDurumu.Karli: havaCarpani = 1.12; break;
                case HavaDurumu.Yagmurlu: havaCarpani = 0.96; break;
                case HavaDurumu.Gunesli: havaCarpani = 0.78; break;
                case HavaDurumu.Sisli: havaCarpani = 0.62; break;
            }

            int yuk = YukseklikGetir(satir, sutun);
            double yukseltiCarpani = 0.65;
            if (yuk == 1) yukseltiCarpani = 1.15;
            else if (yuk == 2) yukseltiCarpani = 1.60;
            else if (yuk >= 3) yukseltiCarpani = 1.90;

            // Aynı kotta doğal rüzgar koridoru mikro-çeşitliliği (±%8)
            int h = Math.Abs(satir * 374761393 + sutun * 668265263 + HaritaTohmu);
            double mikro = 0.92 + ((h % 17) / 100.0);

            return Math.Round(havaCarpani * yukseltiCarpani * mikro, 2);
        }

        public int RuzgarYuzdeGetir(int satir, int sutun)
        {
            return (int)Math.Round(RuzgarGucuHesapla(satir, sutun) * 100.0);
        }

        public double TurbinElektrikUretimiTahmini(int satir, int sutun, int seviye)
        {
            return Math.Round(28.0 * Math.Max(1, seviye) * RuzgarGucuHesapla(satir, sutun), 1);
        }

        public bool AlanInsaIcinUygunMu(int satir, int sutun, int boyutSatir, int boyutSutun)
        {
            return AlanInsaIcinUygunMu(satir, sutun, boyutSatir, boyutSutun, false);
        }

        public bool AlanInsaIcinUygunMu(int satir, int sutun, int boyutSatir, int boyutSutun, bool yuksekAraziUygunMu)
        {
            if (satir < 0 || sutun < 0 ||
                satir + boyutSatir > Sabitler.HARITA_SATIR ||
                sutun + boyutSutun > Sabitler.HARITA_SUTUN)
            {
                return false;
            }

            int tabanYuk = yukseklikHaritasi[satir, sutun];
            int maksIzinYuk = yuksekAraziUygunMu ? 2 : 1; // Türbinler rüzgarlı sırtlara (2) kurulabilir; zirve (3) yasak
            if (tabanYuk > maksIzinYuk) return false;

            for (int r = satir; r < satir + boyutSatir; r++)
            {
                for (int c = sutun; c < sutun + boyutSutun; c++)
                {
                    if (harita[r, c] != null || YolVarMi(r, c) || yukseklikHaritasi[r, c] > maksIzinYuk || yukseklikHaritasi[r, c] != tabanYuk)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        public void OyunHiziAyarla(int hiz)
        {
            if (hiz < 0) hiz = 0;
            if (hiz > 3) hiz = 3;
            OyunHizi = hiz;
        }

        public bool GercekZamanliGuncelle(double deltaSaniye)
        {
            bool gunDegisti;
            return GercekZamanliGuncelle(deltaSaniye, out gunDegisti);
        }

        public bool GercekZamanliGuncelle(double deltaSaniye, out bool gunDegisti)
        {
            gunDegisti = false;
            if (double.IsNaN(deltaSaniye) || double.IsInfinity(deltaSaniye) || deltaSaniye <= 0.0)
            {
                return false;
            }
            if (deltaSaniye > 0.25)
            {
                deltaSaniye = 0.25;
            }
            if (OyunHizi <= 0)
            {
                return false;
            }

            int oncekiGun = Gun;
            int oncekiSaat = Saat;
            int oncekiDakika = Dakika;

            dakikaBirikim += deltaSaniye * TEMEL_DAKIKA_SANIYE * OyunHizi;
            int eklenecekDakika = (int)dakikaBirikim;
            if (eklenecekDakika <= 0)
            {
                return false;
            }
            dakikaBirikim -= eklenecekDakika;

            int toplamDakika = Dakika + eklenecekDakika;
            int saatArtisi = toplamDakika / 60;
            Dakika = toplamDakika % 60;
            Saat += saatArtisi;

            int gecenGun = 0;
            if (Saat >= 24)
            {
                gecenGun = Saat / 24;
                Saat = Saat % 24;
            }

            for (int i = 0; i < gecenGun; i++)
            {
                GunlukDonguyuCalistir(false);
                gunDegisti = true;
            }

            if (Saat != oncekiSaat || gunDegisti)
            {
                GunZamaniniSaateGoreGuncelle();
                SicaklikC = SicaklikHesapla();
                if (!gunDegisti)
                {
                    MetrikleriGuncelle(false);
                }
            }

            return (Gun != oncekiGun) || (Saat != oncekiSaat) || (Dakika != oncekiDakika);
        }

        public static Mevsim AyToMevsim(int ay)
        {
            if (ay == 12 || ay == 1 || ay == 2) return Mevsim.Kis;
            if (ay >= 3 && ay <= 5) return Mevsim.Ilkbahar;
            if (ay >= 6 && ay <= 8) return Mevsim.Yaz;
            return Mevsim.Sonbahar;
        }

        private HavaDurumu MevsimeGoreHavaSec(Mevsim mevsim)
        {
            int zar = rnd.Next(0, 100);
            switch (mevsim)
            {
                case Mevsim.Kis:
                    // Kış: ağırlıklı karlı, ardından sisli ve rüzgarlı
                    if (zar < 44) return HavaDurumu.Karli;
                    if (zar < 62) return HavaDurumu.Sisli;
                    if (zar < 80) return HavaDurumu.Ruzgarli;
                    if (zar < 90) return HavaDurumu.Firtinali;
                    return HavaDurumu.Gunesli;
                case Mevsim.Ilkbahar:
                    // İlkbahar: daha çok yağmurlu, ardından güneşli ve rüzgarlı
                    if (zar < 42) return HavaDurumu.Yagmurlu;
                    if (zar < 70) return HavaDurumu.Gunesli;
                    if (zar < 86) return HavaDurumu.Ruzgarli;
                    if (zar < 94) return HavaDurumu.Sisli;
                    return HavaDurumu.Firtinali;
                case Mevsim.Yaz:
                    // Yaz: çoğunlukla güneşli ve sıcak
                    if (zar < 64) return HavaDurumu.Gunesli;
                    if (zar < 79) return HavaDurumu.Ruzgarli;
                    if (zar < 89) return HavaDurumu.Yagmurlu;
                    if (zar < 95) return HavaDurumu.Sisli;
                    return HavaDurumu.Firtinali;
                case Mevsim.Sonbahar:
                default:
                    // Sonbahar: yağmurlu, rüzgarlı ve sisli ağırlıklı
                    if (zar < 32) return HavaDurumu.Yagmurlu;
                    if (zar < 58) return HavaDurumu.Ruzgarli;
                    if (zar < 78) return HavaDurumu.Sisli;
                    if (zar < 92) return HavaDurumu.Gunesli;
                    return HavaDurumu.Firtinali;
            }
        }

        private int SicaklikHesapla()
        {
            int baz = AyBazSicaklik[Math.Max(0, Math.Min(11, TakvimTarihi.Month - 1))];
            int havaFarki = 0;
            switch (MevcutHava)
            {
                case HavaDurumu.Gunesli: havaFarki = 3; break;
                case HavaDurumu.Ruzgarli: havaFarki = -1; break;
                case HavaDurumu.Yagmurlu: havaFarki = -2; break;
                case HavaDurumu.Sisli: havaFarki = -1; break;
                case HavaDurumu.Firtinali: havaFarki = -3; break;
                case HavaDurumu.Karli: havaFarki = -6; break;
            }

            int saatFarki = -4;
            if (Saat >= 12 && Saat <= 16) saatFarki = 3;
            else if (Saat >= 9 && Saat <= 18) saatFarki = 1;
            else if (Saat >= 6 && Saat <= 20) saatFarki = -1;

            int sonuc = baz + havaFarki + saatFarki;
            if (MevcutHava == HavaDurumu.Karli && sonuc > 1) sonuc = 1;
            return sonuc;
        }

        private void GunZamaniniSaateGoreGuncelle()
        {
            if (Saat >= 6 && Saat <= 17) MevcutGunZamani = GunZamani.Gunduz;
            else if (Saat >= 18 && Saat <= 20) MevcutGunZamani = GunZamani.Aksam;
            else MevcutGunZamani = GunZamani.Gece;
        }

        private void SaatiGunZamaninaEsitle(GunZamani zaman)
        {
            if (zaman == GunZamani.Gunduz) Saat = 8;
            else if (zaman == GunZamani.Aksam) Saat = 19;
            else Saat = 22;
            Dakika = 0;
            dakikaBirikim = 0.0;
        }

        public void GunZamaniDegistir(GunZamani yeniZaman)
        {
            MevcutGunZamani = yeniZaman;
            SaatiGunZamaninaEsitle(yeniZaman);
            SicaklikC = SicaklikHesapla();
        }

        public void SonrakiGunZamaninaGec()
        {
            if (MevcutGunZamani == GunZamani.Gunduz) MevcutGunZamani = GunZamani.Aksam;
            else if (MevcutGunZamani == GunZamani.Aksam) MevcutGunZamani = GunZamani.Gece;
            else MevcutGunZamani = GunZamani.Gunduz;
            SaatiGunZamaninaEsitle(MevcutGunZamani);
            SicaklikC = SicaklikHesapla();
        }

        /// <summary>
        /// Geliştirici zaman atlama aracı: şehrin takvim tarihini, saatini, mevsimini ve isteğe bağlı
        /// olarak hava durumunu anında değiştirir.
        /// </summary>
        public void ZamanaAtla(DateTime hedefTarih, int saat, int dakika, bool ozelHavaKullan, HavaDurumu ozelHava)
        {
            DateTime yeniTarih = hedefTarih.Date;
            int gunFarki = (yeniTarih - TakvimTarihi.Date).Days;

            TakvimTarihi = yeniTarih;
            int yeniGun = Gun + gunFarki;
            if (yeniGun < 1) yeniGun = 1;
            Gun = yeniGun;

            if (saat < 0) saat = 0;
            if (saat > 23) saat = 23;
            if (dakika < 0) dakika = 0;
            if (dakika > 59) dakika = 59;
            Saat = saat;
            Dakika = dakika;
            dakikaBirikim = 0.0;

            MevcutMevsim = AyToMevsim(TakvimTarihi.Month);
            MevcutHava = ozelHavaKullan ? ozelHava : MevsimeGoreHavaSec(MevcutMevsim);
            GunZamaniniSaateGoreGuncelle();
            SicaklikC = SicaklikHesapla();

            GunlugeYaz(string.Format("[ZAMAN ATLAMA] {0} · {1:00}:{2:00} ({3} / {4} · {5}°C)",
                TarihMetni, Saat, Dakika, MevcutMevsim, MevcutHava, SicaklikC));
            MetrikleriGuncelle(false);
        }

        public string YolInsaEt(int satir, int sutun, bool ciftSeritMi)
        {
            if (satir < 0 || satir >= Sabitler.HARITA_SATIR || sutun < 0 || sutun >= Sabitler.HARITA_SUTUN)
                return "Geçersiz parsel.";
            if (DagVarMi(satir, sutun))
                return "Sarp kayalık / dağlık araziye yol yapılamaz!";
            if (harita[satir, sutun] != null)
                return "Bu parselde bina var! Önce binayı yıkmalısınız.";

            AraziTipi mevcut = araziHaritasi[satir, sutun];
            AraziTipi hedefTip = ciftSeritMi ? AraziTipi.CiftSeritliYol : AraziTipi.TekSeritliYol;

            if (mevcut == hedefTip)
            {
                return ciftSeritMi
                    ? "Bu parselde zaten Çift Şeritli Bulvar var."
                    : "Bu parselde zaten Tek Şeritli Yol var.";
            }

            double maliyet = ciftSeritMi ? Sabitler.CIFT_SERIT_YOL_MALIYETI : Sabitler.TEK_SERIT_YOL_MALIYETI;
            if (mevcut == AraziTipi.TekSeritliYol && ciftSeritMi)
            {
                maliyet = Sabitler.CIFT_SERIT_YOL_MALIYETI - Sabitler.TEK_SERIT_YOL_MALIYETI;
            }

            if (!hazine.ParaCek(maliyet))
            {
                return string.Format("Yol yapımı için {0:F0} EcoTL gereklidir.", maliyet);
            }

            araziHaritasi[satir, sutun] = hedefTip;
            yikintiSayac[satir, sutun] = 0;
            string yolAdi = ciftSeritMi ? "Çift Şeritli Bulvar" : "Tek Şeritli Yol";
            string mesaj = string.Format("{0} döşendi [{1},{2}] (-{3:F0} EcoTL).", yolAdi, satir + 1, sutun + 1, maliyet);
            GunlugeYaz(mesaj);
            MetrikleriGuncelle(false);
            return mesaj;
        }

        public bool YolBirimDoseSessiz(int satir, int sutun, bool ciftSeritMi, out double harcananMaliyet, out bool butceYetersiz)
        {
            harcananMaliyet = 0;
            butceYetersiz = false;

            if (satir < 0 || satir >= Sabitler.HARITA_SATIR || sutun < 0 || sutun >= Sabitler.HARITA_SUTUN)
                return false;
            if (DagVarMi(satir, sutun))
                return false;
            if (harita[satir, sutun] != null)
                return false;

            AraziTipi mevcut = araziHaritasi[satir, sutun];
            AraziTipi hedefTip = ciftSeritMi ? AraziTipi.CiftSeritliYol : AraziTipi.TekSeritliYol;

            if (mevcut == hedefTip) return false;
            if (mevcut == AraziTipi.CiftSeritliYol && !ciftSeritMi) return false;

            double maliyet = ciftSeritMi ? Sabitler.CIFT_SERIT_YOL_MALIYETI : Sabitler.TEK_SERIT_YOL_MALIYETI;
            if (mevcut == AraziTipi.TekSeritliYol && ciftSeritMi)
            {
                maliyet = Sabitler.CIFT_SERIT_YOL_MALIYETI - Sabitler.TEK_SERIT_YOL_MALIYETI;
            }

            if (!hazine.ParaCek(maliyet))
            {
                butceYetersiz = true;
                return false;
            }

            araziHaritasi[satir, sutun] = hedefTip;
            yikintiSayac[satir, sutun] = 0;
            harcananMaliyet = maliyet;
            return true;
        }

        public string YolKaldir(int satir, int sutun)
        {
            if (!YolVarMi(satir, sutun)) return "Bu parselde yol yok.";

            AraziTipi tip = araziHaritasi[satir, sutun];
            double iade = (tip == AraziTipi.CiftSeritliYol)
                ? Sabitler.CIFT_SERIT_YOL_MALIYETI
                : Sabitler.TEK_SERIT_YOL_MALIYETI;
            string yolAdi = (tip == AraziTipi.CiftSeritliYol) ? "Çift Şeritli Bulvar" : "Tek Şeritli Yol";

            araziHaritasi[satir, sutun] = AraziTipi.YikilmisBinaTopragi;
            yolYonuHaritasi[satir, sutun] = YolYonu.CiftYonlu;
            yikintiSayac[satir, sutun] = IKI_DAKIKA_TICK;
            hazine.ParaYatir(iade);
            string mesaj = string.Format("[YOL SİLİNDİ] {0} kaldırıldı; toprak zemin kaldı [{1},{2}] (+{3:N0} EcoTL tam iade).",
                yolAdi, satir + 1, sutun + 1, iade);
            GunlugeYaz(mesaj);
            MetrikleriGuncelle(false);
            return mesaj;
        }

        public bool InsaatlariGuncelle(double artisYuzdesi, out bool tamamlananOldu)
        {
            bool aktifInsaatVar = false;
            tamamlananOldu = false;
            if (OyunHizi == 0) return false;

            for (int r = 0; r < Sabitler.HARITA_SATIR; r++)
            {
                for (int c = 0; c < Sabitler.HARITA_SUTUN; c++)
                {
                    Yapi y = harita[r, c];
                    if (y != null && y.InsaatHalindeMi)
                    {
                        aktifInsaatVar = true;
                        if (y.InsaatIlerlet(artisYuzdesi))
                        {
                            tamamlananOldu = true;
                            GunlugeYaz(string.Format("[İNŞAAT TAMAMLANDI] {0} ({1}) hizmete açıldı!", y.Ad, y.Kod));
                        }
                    }
                }
            }

            if (tamamlananOldu)
            {
                SuBaglantilariniHesapla();
                MetrikleriGuncelle(false);
                MisyonlariKontrolEt();
            }

            return aktifInsaatVar || tamamlananOldu;
        }

        public double SebekeYukseltmeMaliyetiHesapla()
        {
            return 750.0 * SebekeSeviyesi;
        }

        public string SebekeKapasitesiYukselt()
        {
            if (SebekeSeviyesi >= 6)
            {
                return "Şehir elektrik ve su şebekesi maksimum kapasitede (Sv.6)!";
            }

            double maliyet = SebekeYukseltmeMaliyetiHesapla();
            if (!hazine.ParaCek(maliyet))
            {
                return string.Format("Şebeke yükseltmesi için {0:F0} EcoTL gereklidir!", maliyet);
            }

            SebekeSeviyesi++;
            string mesaj = string.Format("Şehir Güneş-Elektrik ve Su Şebekesi Seviye {0} oldu! (-{1:F0} EcoTL)", SebekeSeviyesi, maliyet);
            GunlugeYaz("[ŞEBEKE] " + mesaj);
            MetrikleriGuncelle(false);
            return mesaj;
        }

        public Yapi HaritaHucresiGetir(int satir, int sutun)
        {
            if (satir < 0 || satir >= Sabitler.HARITA_SATIR || sutun < 0 || sutun >= Sabitler.HARITA_SUTUN)
            {
                return null;
            }
            return harita[satir, sutun];
        }

        public List<Yapi> TumYapilariGetir()
        {
            List<Yapi> liste = new List<Yapi>();
            for (int r = 0; r < Sabitler.HARITA_SATIR; r++)
            {
                for (int c = 0; c < Sabitler.HARITA_SUTUN; c++)
                {
                    Yapi y = harita[r, c];
                    if (y != null && y.AnaHucreMi(r, c))
                    {
                        liste.Add(y);
                    }
                }
            }
            return liste;
        }

        public string YapiInsaEt(Yapi yeniYapi)
        {
            return YapiInsaEt(yeniYapi, false);
        }

        public string YapiInsaEt(Yapi yeniYapi, bool anindaTamamla)
        {
            if (yeniYapi == null) return "Geçersiz yapı.";
            bool turbinMi = (yeniYapi is RuzgarTurbini);
            if (!AlanInsaIcinUygunMu(yeniYapi.Satir, yeniYapi.Sutun, yeniYapi.BoyutSatir, yeniYapi.BoyutSutun, turbinMi))
            {
                yeniYapi.YikimKaydet();
                return turbinMi
                    ? "Rüzgar türbini yalnızca boş vadi, tepe veya rüzgarlı yamaçlara (en fazla kot 2) kurulabilir!"
                    : string.Format("Bu yapı için {0} düz ve boş arazi gerekiyor (dağ/yamaç, farklı kot, yol veya başka bina var / sınır dışı)!", yeniYapi.BoyutMetni);
            }

            if (turbinMi)
            {
                ((RuzgarTurbini)yeniYapi).YerelRuzgarGuncelle(RuzgarGucuHesapla(yeniYapi.Satir, yeniYapi.Sutun));
            }

            if (!hazine.ParaCek(yeniYapi.InsaMaliyeti))
            {
                yeniYapi.YikimKaydet();
                return string.Format("Yetersiz bütçe! Gerekli: {0:F0} EcoTL", yeniYapi.InsaMaliyeti);
            }

            if (!anindaTamamla)
            {
                yeniYapi.InsaatSureciniBaslat();
            }

            for (int r = yeniYapi.Satir; r < yeniYapi.Satir + yeniYapi.BoyutSatir; r++)
            {
                for (int c = yeniYapi.Sutun; c < yeniYapi.Sutun + yeniYapi.BoyutSutun; c++)
                {
                    araziHaritasi[r, c] = AraziTipi.DogalYesilAlan;
                    yikintiSayac[r, c] = 0;
                    harita[r, c] = yeniYapi;
                }
            }

            BinaIcinGorevAraciKaydet(yeniYapi);
            SuBaglantilariniHesapla();

            string mesaj = anindaTamamla
                ? string.Format("Kuruldu: {0} ({1}, {2}) [{3},{4}]", yeniYapi.Ad, yeniYapi.Kod, yeniYapi.BoyutMetni, yeniYapi.Satir + 1, yeniYapi.Sutun + 1)
                : string.Format("[ŞANTİYE BAŞLADI] {0} ({1}, {2}) [{3},{4}] inşa ediliyor... (-{5:F0} EcoTL)",
                    yeniYapi.Ad, yeniYapi.Kod, yeniYapi.BoyutMetni, yeniYapi.Satir + 1, yeniYapi.Sutun + 1, yeniYapi.InsaMaliyeti);

            GunlugeYaz(mesaj);
            MetrikleriGuncelle(false);
            if (anindaTamamla) MisyonlariKontrolEt();
            return mesaj;
        }

        public string YapiYukselt(int satir, int sutun)
        {
            Yapi y = HaritaHucresiGetir(satir, sutun);
            if (y == null) return "Seçili parsel boş.";
            if (y.InsaatHalindeMi) return "İnşaatı devam eden yapı henüz yükseltilemez!";
            if (y.YanginVarMi) return "Yanan bina yangın söndürülmeden yükseltilemez!";
            if (y.Seviye >= Sabitler.MAKS_SEVIYE) return "Bu yapı zaten maksimum seviyede (Sv.3)!";

            double maliyet = y.YukseltmeMaliyetiHesapla();
            if (!hazine.ParaCek(maliyet))
            {
                return string.Format("Yükseltme için yetersiz bütçe! Gerekli: {0:F0} EcoTL", maliyet);
            }

            y.SeviyeAtla();
            string mesaj = string.Format("{0} ({1}) Seviye {2} oldu! (-{3:F0} EcoTL)", y.Ad, y.Kod, y.Seviye, maliyet);
            GunlugeYaz(mesaj);
            MetrikleriGuncelle(false);
            return mesaj;
        }

        public string YapiOnar(int satir, int sutun)
        {
            Yapi y = HaritaHucresiGetir(satir, sutun);
            if (y == null) return "Seçili parsel boş.";
            if (y.InsaatHalindeMi) return "Yapı henüz inşa aşamasında.";
            if (y.Dayaniklilik >= Sabitler.MAKS_DAYANIKLILIK) return "Yapı zaten tam sağlam (%100).";

            double maliyet = (Sabitler.MAKS_DAYANIKLILIK - y.Dayaniklilik) * 4.0;
            if (!hazine.ParaCek(maliyet))
            {
                return string.Format("Onarım için yetersiz bütçe! Gerekli: {0:F0} EcoTL", maliyet);
            }

            y.Onar(Sabitler.MAKS_DAYANIKLILIK);
            string mesaj = string.Format("{0} ({1}) tamamen onarıldı (-{2:F0} EcoTL).", y.Ad, y.Kod, maliyet);
            GunlugeYaz(mesaj);
            MetrikleriGuncelle(false);
            return mesaj;
        }

        public string YapiYik(int satir, int sutun)
        {
            Yapi y = HaritaHucresiGetir(satir, sutun);
            if (y == null)
            {
                if (YolVarMi(satir, sutun))
                {
                    return YolKaldir(satir, sutun);
                }
                return "Seçili parselde yıkılacak yapı yok.";
            }

            BinaGorevAraciniSil(y);
            double iade = y.InsaMaliyeti;
            hazine.ParaYatir(iade);
            y.YikimKaydet();

            for (int r = y.Satir; r < y.Satir + y.BoyutSatir; r++)
            {
                for (int c = y.Sutun; c < y.Sutun + y.BoyutSutun; c++)
                {
                    if (r >= 0 && r < Sabitler.HARITA_SATIR && c >= 0 && c < Sabitler.HARITA_SUTUN)
                    {
                        harita[r, c] = null;
                        araziHaritasi[r, c] = AraziTipi.YikilmisBinaTopragi;
                        yikintiSayac[r, c] = IKI_DAKIKA_TICK;
                    }
                }
            }

            string mesaj = string.Format("[YIKIM] {0} ({1}) yıkıldı; parselde toprak/enkaz alanı kaldı (+{2:N0} EcoTL tam iade).", y.Ad, y.Kod, iade);
            GunlugeYaz(mesaj);
            SuBaglantilariniHesapla();
            MetrikleriGuncelle(false);
            return mesaj;
        }

        public string YapiOzelEylem(int satir, int sutun)
        {
            Yapi y = HaritaHucresiGetir(satir, sutun);
            if (y == null) return "Özel eylem için bir yapı seçin.";
            if (y.InsaatHalindeMi) return "İnşaat tamamlanmadan özel eylem çalıştırılamaz.";

            double maliyet = 120.0;
            if (!hazine.ParaCek(maliyet))
            {
                return "Özel eylem için 120 EcoTL gereklidir.";
            }

            string sonuc = y.OzelEylemCalistir();
            if (y is PolisMerkezi)
            {
                TekPolisMerkeziDevriyeCikar((PolisMerkezi)y);
            }
            GunlugeYaz("[ÖZEL EYLEM] " + sonuc);
            MetrikleriGuncelle(false);
            return sonuc;
        }

        public string FiloAraciEkle(SehirTasiti arac)
        {
            if (arac == null) return "Geçersiz araç.";
            if (!hazine.ParaCek(arac.AlimMaliyeti))
            {
                return string.Format("Araç alımı için yetersiz bütçe ({0:F0} EcoTL).", arac.AlimMaliyeti);
            }

            filo.Add(arac);
            string mesaj = string.Format("Filoya eklendi: {0} ({1}) (-{2:F0} EcoTL)", arac.Marka, arac.TurAdi, arac.AlimMaliyeti);
            GunlugeYaz(mesaj);
            MetrikleriGuncelle(false);
            return mesaj;
        }

        public bool HazineyeYatir(double miktar)
        {
            bool ok = hazine.ParaYatir(miktar);
            if (ok) MetrikleriGuncelle(false);
            return ok;
        }

        public bool HazinedenCek(double miktar)
        {
            bool ok = hazine.ParaCek(miktar);
            if (ok) MetrikleriGuncelle(false);
            return ok;
        }

        public double HazinedenZorunluKes(double miktar)
        {
            double kesilen = hazine.ZorunluKesintiUygula(miktar);
            MetrikleriGuncelle(false);
            return kesilen;
        }

        public void MutlulukDegistir(double fark)
        {
            Mutluluk += fark;
            if (Mutluluk < 0) Mutluluk = 0;
            if (Mutluluk > 100) Mutluluk = 100;
        }

        public string TurIlerlet()
        {
            return GunlukDonguyuCalistir(true);
        }

        private string GunlukDonguyuCalistir(bool gunZamaniniIlerlet)
        {
            Tur++;
            Gun++;
            TakvimTarihi = TakvimTarihi.AddDays(1);
            baskan.GorevTuru = Tur;

            MevcutMevsim = AyToMevsim(TakvimTarihi.Month);
            MevcutHava = MevsimeGoreHavaSec(MevcutMevsim);
            if (gunZamaniniIlerlet)
            {
                SonrakiGunZamaninaGec();
            }
            SicaklikC = SicaklikHesapla();

            double turGelir = 0;
            double turBakim = 0;
            double turKarbonFarki = 0;
            double turMutluluk = 0;

            List<Yapi> yapilar = TumYapilariGetir();
            foreach (Yapi y in yapilar)
            {
                if (y.InsaatHalindeMi) continue;
                if (!YapiYolaBagliMi(y)) continue; // Yola bağlı olmayan binalar çalışmaz!
                turGelir += y.GelirHesapla();
                turBakim += y.BakimMaliyeti;
                turKarbonFarki += y.KarbonEtkisiHesapla(MevcutHava);
                turMutluluk += y.MutlulukEtkisiHesapla();
            }

            foreach (SehirTasiti arac in filo)
            {
                turKarbonFarki -= arac.KarbonAzaltimi;
                turMutluluk += arac.MutlulukKatkisi;
            }

            double netKazanc = turGelir - turBakim;
            if (netKazanc >= 0) hazine.ParaYatir(netKazanc);
            else hazine.ZorunluKesintiUygula(-netKazanc);

            if (Tur % 2 == 0 && yapilar.Count > 0)
            {
                faturaSistemi.FaturaEkle("elektrik", 45 + yapilar.Count * 8);
                faturaSistemi.FaturaEkle("su", 30 + yapilar.Count * 5);
            }

            KarbonAyakIzi += (turKarbonFarki * 0.25);
            if (KarbonAyakIzi < 0) KarbonAyakIzi = 0;
            if (KarbonAyakIzi > 100) KarbonAyakIzi = 100;

            MetrikleriGuncelle(false);

            Mutluluk += (turMutluluk * 0.15) - (KarbonAyakIzi > 60 ? 3.5 : 0.0);
            if (EnerjiDengesi < 0) Mutluluk -= 3.5;
            if (SuDengesi < 0) Mutluluk -= 3.5;
            if (Mutluluk < 0) Mutluluk = 0;
            if (Mutluluk > 100) Mutluluk = 100;

            if (Bolgeleme != null)
            {
                Bolgeleme.GelisimTuruCalistir(this);
            }

            StringBuilder ozet = new StringBuilder();
            ozet.AppendFormat("{0} ({1} / {2} · {3}°C) — Net Bütçe: {4:+0;-0;0} EcoTL",
                TarihMetni, MevcutMevsim, MevcutHava, SicaklikC, netKazanc);
            GunlugeYaz(ozet.ToString());

            double olayIhtimali = (Zorluk == OyunZorlugu.Zor) ? 0.58 : (Zorluk == OyunZorlugu.Normal ? 0.45 : 0.32);
            if (rnd.NextDouble() <= olayIhtimali && yapilar.Count > 0)
            {
                string olayMesaji = RastgeleOlayTetikle();
                ozet.Append(" | " + olayMesaji);
            }

            MetrikleriGuncelle(true);
            MisyonlariKontrolEt();
            return ozet.ToString();
        }

        public string RastgeleOlayTetikle()
        {
            SehirOlayi[] olayHavuzu = new SehirOlayi[]
            {
                new YanginOlayi(),
                new HirsizlikOlayi(),
                new TerorSabotajOlayi(),
                new FirtinaOlayi(),
                new EkoHibeOlayi()
            };

            SehirOlayi secilen = olayHavuzu[rnd.Next(0, olayHavuzu.Length)];
            string sonuc = secilen.Uygula(this, rnd);
            if (!(secilen is YanginOlayi))
            {
                GunlugeYaz(sonuc);
            }
            MetrikleriGuncelle(false);
            return sonuc;
        }

        public string BelirliOlayTetikle(SehirOlayi olay)
        {
            string sonuc = olay.Uygula(this, rnd);
            if (!(olay is YanginOlayi))
            {
                GunlugeYaz(sonuc);
            }
            MetrikleriGuncelle(false);
            return sonuc;
        }

        public double PolisEngellemeOraniHesapla()
        {
            double toplam = 0;
            foreach (Yapi y in TumYapilariGetir())
            {
                if (y is PolisMerkezi && !y.InsaatHalindeMi)
                {
                    PolisMerkezi p = (PolisMerkezi)y;
                    toplam += p.EngellemeOraniHesapla();
                }
            }
            foreach (SehirTasiti t in filo)
            {
                if (t is OtonomGuvenlikDronu) toplam += 0.08;
            }
            return toplam > 0.95 ? 0.95 : toplam;
        }

        public double AskeriEngellemeOraniHesapla(int hedefSatir, int hedefSutun)
        {
            double toplam = 0;
            foreach (Yapi y in TumYapilariGetir())
            {
                if (y is AskeriKomutanlik && !y.InsaatHalindeMi)
                {
                    AskeriKomutanlik a = (AskeriKomutanlik)y;
                    int mesafe = Math.Abs(a.Satir - hedefSatir) + Math.Abs(a.Sutun - hedefSutun);
                    double katsayi = (mesafe <= a.KorumaYaricapi) ? 1.0 : 0.65;
                    toplam += a.EngellemeOraniHesapla() * katsayi;
                }
            }
            foreach (SehirTasiti t in filo)
            {
                if (t is OtonomGuvenlikDronu) toplam += 0.06;
            }
            return toplam > 0.96 ? 0.96 : toplam;
        }

        public Yapi RastgeleYapiSec(Random r)
        {
            List<Yapi> liste = new List<Yapi>();
            foreach (Yapi y in TumYapilariGetir())
            {
                if (!y.InsaatHalindeMi) liste.Add(y);
            }
            if (liste.Count == 0) return null;
            return liste[r.Next(0, liste.Count)];
        }

        public Yapi RastgeleKritikYapiSec(Random r)
        {
            List<Yapi> kritikler = new List<Yapi>();
            foreach (Yapi y in TumYapilariGetir())
            {
                if (!y.InsaatHalindeMi &&
                    (y.Kategori == BinaKategorisi.Konut || y.Kategori == BinaKategorisi.Hizmet || y.Kategori == BinaKategorisi.Sanayi))
                {
                    kritikler.Add(y);
                }
            }
            if (kritikler.Count == 0) return RastgeleYapiSec(r);
            return kritikler[r.Next(0, kritikler.Count)];
        }

        public void MetrikleriGuncelle(bool gecmiseKaydet)
        {
            double yagisSuCarpani = 1.0;
            switch (MevcutHava)
            {
                case HavaDurumu.Gunesli:
                    GunesVerimiYuzde = 95; RuzgarVerimiYuzde = 48; yagisSuCarpani = 0.95; break;
                case HavaDurumu.Ruzgarli:
                    GunesVerimiYuzde = 68; RuzgarVerimiYuzde = 94; yagisSuCarpani = 1.00; break;
                case HavaDurumu.Yagmurlu:
                    GunesVerimiYuzde = 42; RuzgarVerimiYuzde = 62; yagisSuCarpani = 1.32; break;
                case HavaDurumu.Sisli:
                    GunesVerimiYuzde = 36; RuzgarVerimiYuzde = 34; yagisSuCarpani = 1.05; break;
                case HavaDurumu.Firtinali:
                    GunesVerimiYuzde = 28; RuzgarVerimiYuzde = 88; yagisSuCarpani = 1.22; break;
                case HavaDurumu.Karli:
                    GunesVerimiYuzde = 24; RuzgarVerimiYuzde = 72; yagisSuCarpani = 1.15; break;
            }

            double dogalEnerjiVerimi = (GunesVerimiYuzde * 0.60 + RuzgarVerimiYuzde * 0.40) / 100.0;
            double sebekeElektrikUretimi = (68.0 * SebekeSeviyesi) * (0.55 + dogalEnerjiVerimi * 0.65);
            double sebekeSuArzi = (58.0 * SebekeSeviyesi) * yagisSuCarpani;

            double binaElektrikEtkisi = 0;
            double binaElektrikUretim = 0;
            double binaElektrikTuketim = 0;
            double binaSuEtkisi = 0;
            int nufus = 0;
            int guvenlikGucu = 25;
            int baglantisizSayisi = 0;
            double turbinToplamKw = 0;
            int turbinAdet = 0;

            foreach (Yapi y in TumYapilariGetir())
            {
                if (y is RuzgarTurbini)
                {
                    RuzgarTurbini rt = (RuzgarTurbini)y;
                    rt.YerelRuzgarGuncelle(RuzgarGucuHesapla(rt.Satir, rt.Sutun));
                    turbinAdet++;
                }

                if (!y.InsaatHalindeMi && !YapiYolaBagliMi(y))
                {
                    baglantisizSayisi++;
                    continue; // Yola bağlı olmayan binalar hizmet/nüfus/enerji döngüsüne girmez
                }
                double el = y.EnerjiDengesiHesapla(MevcutHava);
                binaElektrikEtkisi += el;
                if (el >= 0)
                {
                    binaElektrikUretim += el;
                    if (y is RuzgarTurbini) turbinToplamKw += el;
                }
                else
                {
                    binaElektrikTuketim += -el;
                }
                binaSuEtkisi += y.SuDengesiHesapla(MevcutHava);
                nufus += y.NufusKapasitesiHesapla();
                if (y is IGuvenlikSaglayici && !y.InsaatHalindeMi)
                {
                    IGuvenlikSaglayici g = (IGuvenlikSaglayici)y;
                    guvenlikGucu += g.GuvenlikGucu;
                }
            }

            ToplamTurbinUretimiKw = Math.Round(turbinToplamKw, 1);
            TurbinSayisi = turbinAdet;

            foreach (SehirTasiti t in filo)
            {
                guvenlikGucu += t.GuvenlikKatkisi;
            }

            double toplamElektrikArzi = sebekeElektrikUretimi + binaElektrikUretim;
            EnerjiDengesi = toplamElektrikArzi - binaElektrikTuketim;
            SuDengesi = sebekeSuArzi + binaSuEtkisi;
            Nufus = nufus;
            GuvenlikPuani = guvenlikGucu > 100 ? 100 : guvenlikGucu;

            int elYuzde = toplamElektrikArzi > 0
                ? (int)Math.Round(((toplamElektrikArzi - binaElektrikTuketim * 0.70) / toplamElektrikArzi) * 100.0)
                : 0;
            if (elYuzde < 5) elYuzde = 5;
            if (elYuzde > 100) elYuzde = 100;
            if (EnerjiDengesi < 0) elYuzde = Math.Max(8, 35 + (int)EnerjiDengesi);
            if (elYuzde < 5) elYuzde = 5;
            ElektrikDolulukYuzde = elYuzde;

            double tuketilenSu = -binaSuEtkisi;
            if (tuketilenSu < 0) tuketilenSu = 0;
            int suYuzde = sebekeSuArzi > 0
                ? (int)Math.Round(((sebekeSuArzi - tuketilenSu * 0.70) / sebekeSuArzi) * 100.0)
                : 0;
            if (suYuzde < 5) suYuzde = 5;
            if (suYuzde > 100) suYuzde = 100;
            if (SuDengesi < 0) suYuzde = Math.Max(8, 35 + (int)SuDengesi);
            if (suYuzde < 5) suYuzde = 5;
            SuDolulukYuzde = suYuzde;

            if (EnerjiDengesi < 0 && SuDengesi < 0)
            {
                KaynakUyariSeviyesi = 2;
                AnlikKaynakBildirimi = "KRİTİK KESİNTİ: Elektrik ve Su tüketimi şebekeyi aştı! Sağ üstten Şebekeyi Güçlendirin.";
            }
            else if (EnerjiDengesi < 0)
            {
                KaynakUyariSeviyesi = 2;
                AnlikKaynakBildirimi = "ELEKTRİK UYARISI: Binaların elektrik ihtiyacı fazla! Şebekeyi yükseltin veya akıllı sayaç açın.";
            }
            else if (SuDengesi < 0)
            {
                KaynakUyariSeviyesi = 2;
                AnlikKaynakBildirimi = "SU UYARISI: Baraj rezervi yetersiz! Şebeke kapasitesini artırın.";
            }
            else if (baglantisizSayisi > 0)
            {
                KaynakUyariSeviyesi = 1;
                AnlikKaynakBildirimi = string.Format("YOL UYARISI: {0} binanın yol bağlantısı yok! Yanına yol döşeyin.", baglantisizSayisi);
            }
            else if (GunesVerimiYuzde < 45)
            {
                KaynakUyariSeviyesi = 1;
                AnlikKaynakBildirimi = (MevcutHava == HavaDurumu.Karli)
                    ? string.Format("KAR YAĞIŞI ({0}°C): Güneş verimi düşük, rüzgar ve şebeke devrede.", SicaklikC)
                    : "BİLDİRİM: Bulutlu/sisli hava nedeniyle güneş verimi düşük, şebeke yedekten besleniyor.";
            }
            else
            {
                KaynakUyariSeviyesi = 0;
                AnlikKaynakBildirimi = string.Format("ŞEBEKE STABİL: Güneş, elektrik ve su akışı {0}x{1} bölgedeki tüm binalar için dengeli.",
                    Sabitler.HARITA_SATIR, Sabitler.HARITA_SUTUN);
            }

            BelediyeBaskani.SehirEkoEndeksi endeks = EkoEndeksOlustur();
            double skor = endeks.GetEndeksPuani();

            if (skor >= Sabitler.NOT_A_SINIRI) MevcutNot = SehirNotu.A;
            else if (skor >= Sabitler.NOT_B_SINIRI) MevcutNot = SehirNotu.B;
            else if (skor >= Sabitler.NOT_C_SINIRI) MevcutNot = SehirNotu.C;
            else MevcutNot = SehirNotu.F;

            if (gecmiseKaydet)
            {
                GecmisDizisineEkle(Butce, KarbonAyakIzi, Mutluluk, GuvenlikPuani);
            }
        }

        public BelediyeBaskani.SehirEkoEndeksi EkoEndeksOlustur()
        {
            BelediyeBaskani.SehirEkoEndeksi endeks = new BelediyeBaskani.SehirEkoEndeksi();
            double yesilTemel = 100.0 - KarbonAyakIzi;
            if (EnerjiDengesi >= 0) yesilTemel += 8.0;
            if (SuDengesi >= 0) yesilTemel += 7.0;
            if (yesilTemel > 100) yesilTemel = 100;
            if (yesilTemel < 0) yesilTemel = 0;

            endeks.YesilSkor = yesilTemel;
            endeks.MutlulukSkor = Mutluluk;
            endeks.GuvenlikSkor = GuvenlikPuani;
            endeks.KarbonCezasi = KarbonAyakIzi * 0.4;
            return endeks;
        }

        private void GecmisDizisineEkle(double butce, double karbon, double mutluluk, double guvenlik)
        {
            if (gecmisSayisi < Sabitler.GECMIS_UZUNLUGU)
            {
                butceGecmisi[gecmisSayisi] = butce;
                karbonGecmisi[gecmisSayisi] = karbon;
                mutlulukGecmisi[gecmisSayisi] = mutluluk;
                guvenlikGecmisi[gecmisSayisi] = guvenlik;
                gecmisSayisi++;
            }
            else
            {
                for (int i = 0; i < Sabitler.GECMIS_UZUNLUGU - 1; i++)
                {
                    butceGecmisi[i] = butceGecmisi[i + 1];
                    karbonGecmisi[i] = karbonGecmisi[i + 1];
                    mutlulukGecmisi[i] = mutlulukGecmisi[i + 1];
                    guvenlikGecmisi[i] = guvenlikGecmisi[i + 1];
                }
                int son = Sabitler.GECMIS_UZUNLUGU - 1;
                butceGecmisi[son] = butce;
                karbonGecmisi[son] = karbon;
                mutlulukGecmisi[son] = mutluluk;
                guvenlikGecmisi[son] = guvenlik;
            }
        }

        public int EnBuyukYesilKoridorBul()
        {
            bool[,] ziyaret = new bool[Sabitler.HARITA_SATIR, Sabitler.HARITA_SUTUN];
            int enBuyuk = 0;

            for (int r = 0; r < Sabitler.HARITA_SATIR; r++)
            {
                for (int c = 0; c < Sabitler.HARITA_SUTUN; c++)
                {
                    if (!ziyaret[r, c] && harita[r, c] is SehirParki && !harita[r, c].InsaatHalindeMi)
                    {
                        int boyut = YesilKoridorSayRekursif(r, c, ziyaret);
                        if (boyut > enBuyuk) enBuyuk = boyut;
                    }
                }
            }
            return enBuyuk;
        }

        private int YesilKoridorSayRekursif(int r, int c, bool[,] ziyaret)
        {
            if (r < 0 || r >= Sabitler.HARITA_SATIR || c < 0 || c >= Sabitler.HARITA_SUTUN) return 0;
            if (ziyaret[r, c]) return 0;
            if (!(harita[r, c] is SehirParki) || harita[r, c].InsaatHalindeMi) return 0;

            ziyaret[r, c] = true;
            return 1
                + YesilKoridorSayRekursif(r - 1, c, ziyaret)
                + YesilKoridorSayRekursif(r + 1, c, ziyaret)
                + YesilKoridorSayRekursif(r, c - 1, ziyaret)
                + YesilKoridorSayRekursif(r, c + 1, ziyaret);
        }

        public double KarbonEmilimProjeksiyonuRekursif(int yil, double mevcutYillikEmilim)
        {
            if (yil <= 0) return 0;
            return mevcutYillikEmilim + KarbonEmilimProjeksiyonuRekursif(yil - 1, mevcutYillikEmilim * 1.08);
        }

        public static double EnYuksekBul(double[] dizi, int adet)
        {
            if (adet <= 0) return 0;
            double max = dizi[0];
            for (int i = 1; i < adet; i++)
            {
                if (dizi[i] > max) max = dizi[i];
            }
            return max;
        }

        private void MisyonlariKontrolEt()
        {
            bool polisVar = false;
            bool itfaiyeVar = false;
            bool askerVar = false;
            foreach (Yapi y in TumYapilariGetir())
            {
                if (y.InsaatHalindeMi) continue;
                if (y is PolisMerkezi) polisVar = true;
                if (y is ItfaiyeMerkezi) itfaiyeVar = true;
                if (y is AskeriKomutanlik) askerVar = true;
            }

            foreach (Misyon m in misyonlar)
            {
                if (m.Tamamlandi) continue;

                bool basarili = false;
                if (m.Kod == "M1" && EnBuyukYesilKoridorBul() >= 3) basarili = true;
                else if (m.Kod == "M2" && polisVar && itfaiyeVar && askerVar) basarili = true;
                else if (m.Kod == "M3" && Nufus >= 220) basarili = true;
                else if (m.Kod == "M4" && MevcutNot == SehirNotu.A) basarili = true;

                if (basarili && m.Tamamla())
                {
                    hazine.ParaYatir(m.OdulEcoTL);
                    GunlugeYaz(string.Format("[GÖREV TAMAMLANDI!] {0} -> Ödül: +{1:F0} EcoTL!", m.Baslik, m.OdulEcoTL));
                }
            }
        }

        public void GunlugeYaz(string mesaj)
        {
            string satir = string.Format("[Tur {0}] {1}", Tur, mesaj);
            olayGunlugu.Insert(0, satir);
            if (olayGunlugu.Count > 80)
            {
                olayGunlugu.RemoveAt(olayGunlugu.Count - 1);
            }
        }

        // =========================================================================
        // KAYDET / YÜKLE (SYSTEM.IO — .egsave METİN FORMATI)
        // =========================================================================

        private string YapiTurKoduGetir(Yapi y)
        {
            if (y is MustakilEv) return y.StilNo > 0 ? "EV_" + y.StilNo : "EV";
            if (y is EkoApartman) return y.StilNo > 0 ? "APT_" + y.StilNo : "APARTMAN";
            if (y is Gokdelen) return y.StilNo > 0 ? "KULE_" + y.StilNo : "GOKDELEN";
            if (y is AlisverisMerkezi) return "AVM";
            if (y is SaglikVeEgitimMerkezi) return "OKUL";
            if (y is SehirParki) return "PARK";
            if (y is GeriDonusumMerkezi) return "DONUSUM";
            if (y is SuPompasi) return "SU_POMPASI";
            if (y is TrafoMerkezi) return "TRAFO";
            if (y is PeyzajSusu) return PeyzajSusu.TurKoduOlustur(((PeyzajSusu)y).AltTur);
            if (y is RuzgarTurbini) return "TURBIN";
            if (y is Ticarethane) return "TICARET";
            if (y is IsMerkezi) return "IS_MERKEZI";
            if (y is SanayiAtolyesi) return "ATOLYE";
            if (y is SanayiTesisi) return "FABRIKA";
            if (y is PolisMerkezi) return "POLIS";
            if (y is ItfaiyeMerkezi) return "ITFAIYE";
            if (y is AskeriKomutanlik) return "ASKERI";
            return "";
        }

        private static Yapi TurKodundanYapiOlustur(string kod, int r, int c)
        {
            switch (kod)
            {
                case "EV": return new MustakilEv(r, c);
                case "EV_1": { var e = new MustakilEv(r, c); e.StilNo = 1; return e; }
                case "EV_2": { var e = new MustakilEv(r, c); e.StilNo = 2; return e; }
                case "EV_3": { var e = new MustakilEv(r, c); e.StilNo = 3; return e; }
                case "EV_4": { var e = new MustakilEv(r, c); e.StilNo = 4; return e; }
                case "APARTMAN": return new EkoApartman(r, c);
                case "APT_1": { var a = new EkoApartman(r, c); a.StilNo = 1; return a; }
                case "APT_2": { var a = new EkoApartman(r, c); a.StilNo = 2; return a; }
                case "APT_3": { var a = new EkoApartman(r, c); a.StilNo = 3; return a; }
                case "APT_4": { var a = new EkoApartman(r, c); a.StilNo = 4; return a; }
                case "GOKDELEN": return new Gokdelen(r, c);
                case "KULE_1": { var g = new Gokdelen(r, c); g.StilNo = 1; return g; }
                case "KULE_2": { var g = new Gokdelen(r, c); g.StilNo = 2; return g; }
                case "KULE_3": { var g = new Gokdelen(r, c); g.StilNo = 3; return g; }
                case "KULE_4": { var g = new Gokdelen(r, c); g.StilNo = 4; return g; }
                case "KULE_5": { var g = new Gokdelen(r, c); g.StilNo = 5; return g; }
                case "KULE_6": { var g = new Gokdelen(r, c); g.StilNo = 6; return g; }
                case "AVM": return new AlisverisMerkezi(r, c);
                case "OKUL": return new SaglikVeEgitimMerkezi(r, c);
                case "PARK": return new SehirParki(r, c);
                case "DONUSUM": return new GeriDonusumMerkezi(r, c);
                case "SU_POMPASI": return new SuPompasi(r, c);
                case "TRAFO": return new TrafoMerkezi(r, c);
                case "PEYZAJ_LAMBA": return new PeyzajSusu(r, c, "LAMBA");
                case "PEYZAJ_FIDAN": return new PeyzajSusu(r, c, "FIDAN");
                case "PEYZAJ_HIDRANT": return new PeyzajSusu(r, c, "HIDRANT");
                case "PEYZAJ_KIRAZ": return new PeyzajSusu(r, c, "KIRAZ");
                case "PEYZAJ_CIT_CALI": return new PeyzajSusu(r, c, "CIT_CALI");
                case "PEYZAJ_CICEKLI_CALI": return new PeyzajSusu(r, c, "CICEKLI_CALI");
                case "PEYZAJ_PALMIYE": return new PeyzajSusu(r, c, "PALMIYE");
                case "PEYZAJ_BANK": return new PeyzajSusu(r, c, "BANK");
                case "TURBIN": return new RuzgarTurbini(r, c);
                case "TICARET": return new Ticarethane(r, c);
                case "IS_MERKEZI": return new IsMerkezi(r, c);
                case "ATOLYE": return new SanayiAtolyesi(r, c);
                case "FABRIKA": return new SanayiTesisi(r, c);
                case "POLIS": return new PolisMerkezi(r, c);
                case "ITFAIYE": return new ItfaiyeMerkezi(r, c);
                case "ASKERI": return new AskeriKomutanlik(r, c);
                default: return null;
            }
        }

        public void OyunuKaydet(string dosyaYolu)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ECOGUARD_SAVE_V1");
            sb.AppendLine(string.Format("BASKAN|{0}|{1}", baskan.KullaniciAdi.Replace("|", " "), baskan.SehirAdi.Replace("|", " ")));
            sb.AppendLine(string.Format("DURUM|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}",
                Tur,
                (int)Zorluk,
                (int)MevcutMevsim,
                (int)MevcutHava,
                (int)MevcutGunZamani,
                SebekeSeviyesi,
                Butce.ToString(System.Globalization.CultureInfo.InvariantCulture),
                KarbonAyakIzi.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Mutluluk.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            sb.AppendLine(string.Format("ZAMAN|{0}|{1}|{2}|{3}",
                Gun,
                Saat,
                Dakika,
                OyunHizi));
            sb.AppendLine(string.Format("TARIH|{0}|{1}|{2}|{3}",
                TakvimTarihi.Year,
                TakvimTarihi.Month,
                TakvimTarihi.Day,
                SicaklikC));
            sb.AppendLine(string.Format("COGRAFYA|{0}|{1}|{2}|{3}|{4}",
                HaritaTohmu,
                KuzeyDenizMi ? 1 : 0,
                GuneyDenizMi ? 1 : 0,
                BatiDenizMi ? 1 : 0,
                DoguDenizMi ? 1 : 0));

            for (int r = 0; r < Sabitler.HARITA_SATIR; r++)
            {
                for (int c = 0; c < Sabitler.HARITA_SUTUN; c++)
                {
                    if (araziHaritasi[r, c] != AraziTipi.DogalYesilAlan)
                    {
                        sb.AppendLine(string.Format("ARAZI|{0}|{1}|{2}", r, c, (int)araziHaritasi[r, c]));
                        if (yolYonuHaritasi[r, c] != YolYonu.CiftYonlu)
                        {
                            sb.AppendLine(string.Format("ARAZI_YON|{0}|{1}|{2}", r, c, (int)yolYonuHaritasi[r, c]));
                        }
                    }
                    if (boruHaritasi[r, c])
                    {
                        sb.AppendLine(string.Format("BORU|{0}|{1}", r, c));
                    }
                }
            }

            foreach (Yapi y in TumYapilariGetir())
            {
                string turKodu = YapiTurKoduGetir(y);
                if (string.IsNullOrEmpty(turKodu)) continue;
                sb.AppendLine(string.Format("YAPI|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}",
                    turKodu,
                    y.Satir,
                    y.Sutun,
                    y.Seviye,
                    y.Dayaniklilik,
                    y.InsaatHalindeMi ? 1 : 0,
                    y.InsaatYuzdesi.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    y.YanginVarMi ? 1 : 0,
                    y.YonNo));
            }

            foreach (SehirTasiti arac in filo)
            {
                string aracKodu = (arac is ElektrikliOtobus) ? "OTOBUS"
                    : (arac is OtonomGuvenlikDronu ? "DRON"
                    : (arac is HidrojenTramvay ? "TRAMVAY" : "BISIKLET"));
                sb.AppendLine(string.Format("FILO|{0}|{1}", aracKodu, arac.Marka.Replace("|", " ")));
            }

            foreach (Misyon m in misyonlar)
            {
                sb.AppendLine(string.Format("MISYON|{0}|{1}", m.Kod, m.Tamamlandi ? 1 : 0));
            }

            File.WriteAllText(dosyaYolu, sb.ToString(), Encoding.UTF8);
            GunlugeYaz("Oyun kaydedildi: " + Path.GetFileName(dosyaYolu));
        }

        public static SehirMotoru OyunuYukle(string dosyaYolu)
        {
            string[] satirlar = File.ReadAllLines(dosyaYolu, Encoding.UTF8);
            if (satirlar.Length == 0 || satirlar[0].Trim() != "ECOGUARD_SAVE_V1")
            {
                throw new InvalidDataException("Geçersiz veya desteklenmeyen EcoGuard kayıt dosyası.");
            }

            string kullanici = "Baskan";
            string sehirAdi = "EcoGuard";
            OyunZorlugu zorluk = OyunZorlugu.Normal;
            SehirMotoru motor = null;
            bool tarihYuklendi = false;

            foreach (string hamSatir in satirlar)
            {
                if (string.IsNullOrWhiteSpace(hamSatir)) continue;
                string[] p = hamSatir.Split('|');

                if (p[0] == "BASKAN" && p.Length >= 3)
                {
                    kullanici = p[1];
                    sehirAdi = p[2];
                }
                else if (p[0] == "DURUM" && p.Length >= 10)
                {
                    zorluk = (OyunZorlugu)int.Parse(p[2]);
                    motor = new SehirMotoru(kullanici, sehirAdi, zorluk);
                    motor.Tur = int.Parse(p[1]);
                    motor.Gun = motor.Tur;
                    motor.Saat = 8;
                    motor.Dakika = 0;
                    motor.OyunHizi = 1;
                    motor.dakikaBirikim = 0.0;
                    motor.baskan.GorevTuru = motor.Tur;
                    motor.MevcutMevsim = (Mevsim)int.Parse(p[3]);
                    int havaKodu = int.Parse(p[4]);
                    if (Enum.IsDefined(typeof(HavaDurumu), havaKodu))
                    {
                        motor.MevcutHava = (HavaDurumu)havaKodu;
                    }
                    else
                    {
                        motor.MevcutHava = HavaDurumu.Gunesli;
                    }
                    motor.MevcutGunZamani = (GunZamani)int.Parse(p[5]);
                    motor.SebekeSeviyesi = int.Parse(p[6]);
                    double kayitButce = double.Parse(p[7], System.Globalization.CultureInfo.InvariantCulture);
                    motor.hazine = new HazineHesabi(kayitButce);
                    motor.KarbonAyakIzi = double.Parse(p[8], System.Globalization.CultureInfo.InvariantCulture);
                    motor.Mutluluk = double.Parse(p[9], System.Globalization.CultureInfo.InvariantCulture);
                }
                else if (motor != null && p[0] == "ZAMAN" && p.Length >= 5)
                {
                    int yuklenenGun;
                    int yuklenenSaat;
                    int yuklenenDakika;
                    int yuklenenHiz;
                    if (int.TryParse(p[1], out yuklenenGun) && yuklenenGun >= 1) motor.Gun = yuklenenGun;
                    if (int.TryParse(p[2], out yuklenenSaat) && yuklenenSaat >= 0 && yuklenenSaat <= 23) motor.Saat = yuklenenSaat;
                    if (int.TryParse(p[3], out yuklenenDakika) && yuklenenDakika >= 0 && yuklenenDakika <= 59) motor.Dakika = yuklenenDakika;
                    if (int.TryParse(p[4], out yuklenenHiz)) motor.OyunHiziAyarla(yuklenenHiz);
                    motor.dakikaBirikim = 0.0;
                    motor.GunZamaniniSaateGoreGuncelle();
                }
                else if (motor != null && p[0] == "TARIH" && p.Length >= 4)
                {
                    int yil, ay, gun;
                    if (int.TryParse(p[1], out yil) && int.TryParse(p[2], out ay) && int.TryParse(p[3], out gun)
                        && yil >= 1900 && yil <= 9999 && ay >= 1 && ay <= 12)
                    {
                        int maksGun = DateTime.DaysInMonth(yil, ay);
                        if (gun < 1) gun = 1;
                        if (gun > maksGun) gun = maksGun;
                        motor.TakvimTarihi = new DateTime(yil, ay, gun);
                        motor.MevcutMevsim = AyToMevsim(ay);
                        tarihYuklendi = true;
                        int kayitSicaklik;
                        if (p.Length >= 5 && int.TryParse(p[4], out kayitSicaklik))
                            motor.SicaklikC = kayitSicaklik;
                        else
                            motor.SicaklikC = motor.SicaklikHesapla();
                    }
                }
                else if (motor != null && p[0] == "COGRAFYA" && p.Length >= 6)
                {
                    // Tek tamamen karasal harita modu aktif
                    motor.HaritaTohmu = 424242;
                    motor.KuzeyDenizMi = false;
                    motor.GuneyDenizMi = false;
                    motor.BatiDenizMi = false;
                    motor.DoguDenizMi = false;
                }
                else if (motor != null && p[0] == "ARAZI" && p.Length >= 4)
                {
                    int r = int.Parse(p[1]);
                    int c = int.Parse(p[2]);
                    if (r >= 0 && r < Sabitler.HARITA_SATIR && c >= 0 && c < Sabitler.HARITA_SUTUN)
                    {
                        AraziTipi yuklenenTip = (AraziTipi)int.Parse(p[3]);
                        motor.araziHaritasi[r, c] = yuklenenTip;
                        if ((yuklenenTip == AraziTipi.TekSeritliYol || yuklenenTip == AraziTipi.CiftSeritliYol) && motor.yukseklikHaritasi[r, c] >= 2)
                        {
                            motor.yukseklikHaritasi[r, c] = 0;
                        }
                        if (yuklenenTip == AraziTipi.YikilmisBinaTopragi)
                        {
                            motor.yikintiSayac[r, c] = IKI_DAKIKA_TICK;
                        }
                    }
                }
                else if (motor != null && p[0] == "ARAZI_YON" && p.Length >= 4)
                {
                    int r = int.Parse(p[1]);
                    int c = int.Parse(p[2]);
                    if (r >= 0 && r < Sabitler.HARITA_SATIR && c >= 0 && c < Sabitler.HARITA_SUTUN)
                    {
                        motor.yolYonuHaritasi[r, c] = (YolYonu)int.Parse(p[3]);
                    }
                }
                else if (motor != null && p[0] == "BORU" && p.Length >= 3)
                {
                    int r = int.Parse(p[1]);
                    int c = int.Parse(p[2]);
                    if (r >= 0 && r < Sabitler.HARITA_SATIR && c >= 0 && c < Sabitler.HARITA_SUTUN)
                    {
                        motor.boruHaritasi[r, c] = true;
                    }
                }
                else if (motor != null && p[0] == "YAPI" && p.Length >= 9)
                {
                    string kod = p[1];
                    int r = int.Parse(p[2]);
                    int c = int.Parse(p[3]);
                    int seviye = int.Parse(p[4]);
                    int dayaniklilik = int.Parse(p[5]);
                    bool insaatta = p[6] == "1";
                    double insaatYuzde = double.Parse(p[7], System.Globalization.CultureInfo.InvariantCulture);
                    bool yangin = p[8] == "1";

                    Yapi y = TurKodundanYapiOlustur(kod, r, c);
                    if (y != null && r >= 0 && r < Sabitler.HARITA_SATIR && c >= 0 && c < Sabitler.HARITA_SUTUN)
                    {
                        if (p.Length >= 10)
                        {
                            int yonNo;
                            if (int.TryParse(p[9], out yonNo))
                            {
                                y.YonNo = ((yonNo % 4) + 4) % 4;
                                y.YatayAynaliMi = (y.YonNo == 1 || y.YonNo == 3);
                            }
                        }
                        for (int s = 1; s < seviye; s++) y.SeviyeAtla();
                        if (dayaniklilik < Sabitler.MAKS_DAYANIKLILIK) y.HasarAl(Sabitler.MAKS_DAYANIKLILIK - dayaniklilik);
                        if (insaatta)
                        {
                            y.InsaatSureciniBaslat();
                            y.InsaatIlerlet(Math.Max(0, insaatYuzde - 2.0));
                        }
                        else if (yangin)
                        {
                            y.YanginBaslat();
                        }

                        for (int rr = r; rr < r + y.BoyutSatir && rr < Sabitler.HARITA_SATIR; rr++)
                        {
                            for (int cc = c; cc < c + y.BoyutSutun && cc < Sabitler.HARITA_SUTUN; cc++)
                            {
                                motor.harita[rr, cc] = y;
                                if (motor.yukseklikHaritasi[rr, cc] >= 2) motor.yukseklikHaritasi[rr, cc] = 0;
                            }
                        }
                        motor.BinaIcinGorevAraciKaydet(y);
                    }
                }
                else if (motor != null && p[0] == "FILO" && p.Length >= 3)
                {
                    string aKod = p[1];
                    string marka = p[2];
                    if (aKod == "OTOBUS") motor.filo.Add(new ElektrikliOtobus(marka));
                    else if (aKod == "DRON") motor.filo.Add(new OtonomGuvenlikDronu(marka));
                    else if (aKod == "TRAMVAY") motor.filo.Add(new HidrojenTramvay(marka));
                    else motor.filo.Add(new BisikletPaylasim(marka));
                }
                else if (motor != null && p[0] == "MISYON" && p.Length >= 3)
                {
                    if (p[2] == "1")
                    {
                        foreach (Misyon m in motor.misyonlar)
                        {
                            if (m.Kod == p[1]) m.Tamamla();
                        }
                    }
                }
            }

            if (motor == null)
            {
                throw new InvalidDataException("Kayıt dosyasında şehir durumu bulunamadı.");
            }

            if (!tarihYuklendi)
            {
                motor.TakvimTarihi = new DateTime(2026, 3, 1).AddDays(Math.Max(0, motor.Gun - 1));
                motor.MevcutMevsim = AyToMevsim(motor.TakvimTarihi.Month);
                motor.SicaklikC = motor.SicaklikHesapla();
            }

            motor.YukseklikImzasiGuncelle();
            motor.GunlugeYaz("Kayıtlı şehir başarıyla yüklendi: " + Path.GetFileName(dosyaYolu));
            motor.SuBaglantilariniHesapla();
            motor.MetrikleriGuncelle(true);
            return motor;
        }

        public void RaporuDosyayaYaz(string dosyaYolu)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== METROPOLY 20x20 3D ŞEHİR ANALİZ RAPORU ===");
            sb.AppendLine(baskan.TamKarneOzetiGetir(EkoEndeksOlustur()));
            sb.AppendLine(Yapi.GenelIstatistikOzeti());
            sb.AppendLine(string.Format("Bütçe: {0:N0} EcoTL | Nüfus: {1} | Şebeke Sv.{2} | Güneş: %{3} | Elektrik: %{4} | Su: %{5}",
                Butce, Nufus, SebekeSeviyesi, GunesVerimiYuzde, ElektrikDolulukYuzde, SuDolulukYuzde));
            sb.AppendLine(string.Format("Karbon: {0:F1} | Mutluluk: %{1:F1} | Güvenlik: %{2:F0} | Eko-Notu: {3}",
                KarbonAyakIzi, Mutluluk, GuvenlikPuani, MevcutNot));
            sb.AppendLine(string.Format("En Büyük Yeşil Koridor (Rekürsif): {0} bitişik park", EnBuyukYesilKoridorBul()));
            sb.AppendLine(string.Format("Engellenen Saldırılar: {0} | Gerçekleşen Saldırılar: {1}",
                SehirOlayi.ToplamEngellenenSaldiri, SehirOlayi.ToplamGerceklesenSaldiri));
            sb.AppendLine("\r\n--- AKTİF BİNALAR ---");
            foreach (Yapi y in TumYapilariGetir())
            {
                sb.AppendLine("- " + y.BilgiOzetiGetir());
            }
            File.WriteAllText(dosyaYolu, sb.ToString(), Encoding.UTF8);
        }
    }
}
