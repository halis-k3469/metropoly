using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using EcoGuard.Engine;
using EcoGuard.Models;
using EcoGuard.Models.Araclar;
using EcoGuard.Models.Interfaces;
using EcoGuard.Models.Yapilar;

namespace EcoGuard.Rendering
{
    /// <summary>
    /// Yol çizgilerini takip edip dönemeçlerde/kavşaklarda yön değiştiren sivil trafik aracı.
    /// </summary>
    internal class SivilArac
    {
        public int Satir;
        public int Sutun;
        public int HedefSatir;
        public int HedefSutun;
        public int OncekiSatir;
        public int OncekiSutun;
        public float Ilerleme;
        public float Hiz;
        public string Tip;
    }

    /// <summary>
    /// 20x20 Low-Poly & Voxel 3D İzometrik Şehir Çizim Motoru.
    /// - Referans görsellere birebir uygun: Tek Katlı Müstakil Ev, Çok Katlı Balkonlu Apartman,
    ///   112 Kuleli İtfaiye Merkezi, Helikopter Pistli Polis Merkezi ve 3D Araç Prototipleri.
    /// - Canlı Polis 1 dk yetki sınırı devriyesi ve İtfaiye yangın söndürme animasyonu.
    /// </summary>
    public class IzometrikSehirRenderer
    {
        private const float TEMEL_KARO_YARIM_GEN = 28.0f;
        private const float TEMEL_KARO_YARIM_YUK = 14.0f;

        private static readonly Color[] LowPolyYesilPalet = new Color[]
        {
            Color.FromArgb(124, 142, 92),
            Color.FromArgb(108, 128, 80),
            Color.FromArgb(92, 112, 68),
            Color.FromArgb(76, 96, 56),
            Color.FromArgb(62, 80, 46),
            Color.FromArgb(48, 64, 36)
        };

        private static readonly Color[] LowPolyPembePalet = new Color[]
        {
            Color.FromArgb(252, 205, 221),
            Color.FromArgb(247, 176, 201),
            Color.FromArgb(238, 148, 180),
            Color.FromArgb(222, 122, 158),
            Color.FromArgb(194, 98, 134),
            Color.FromArgb(162, 76, 110)
        };

        // Performans: Ağaç/çalı ve okyanus çizimi için önceden oluşturulmuş önbellekli GDI+ nesneleri
        private static readonly Brush[] LowPolyYesilFircalar = FircaDizisiOlustur(LowPolyYesilPalet);
        private static readonly Pen[] LowPolyYesilKalemler = KalemDizisiOlustur(LowPolyYesilPalet, 0.8f);
        private static readonly Brush[] LowPolyPembeFircalar = FircaDizisiOlustur(LowPolyPembePalet);
        private static readonly Pen[] LowPolyPembeKalemler = KalemDizisiOlustur(LowPolyPembePalet, 0.8f);

        private static readonly Brush AgacGolgeFircasi = new SolidBrush(Color.FromArgb(44, 20, 45, 25));
        private static readonly Brush CaliGolgeFircasi = new SolidBrush(Color.FromArgb(36, 20, 45, 25));
        private static readonly Brush AgacAcikKahveFircasi = new SolidBrush(Color.FromArgb(162, 110, 69));
        private static readonly Brush AgacKoyuKahveFircasi = new SolidBrush(Color.FromArgb(106, 68, 40));
        private static readonly Brush AgacOrtaKahveFircasi = new SolidBrush(Color.FromArgb(136, 89, 54));
        private static readonly Pen DenizDalgaKalemi = new Pen(Color.FromArgb(45, 255, 255, 255), 1.5f);

        private LinearGradientBrush okyanusFircaCache;
        private int okyanusCacheW;
        private int okyanusCacheH;
        private Color okyanusCacheUst;
        private Color okyanusCacheAlt;

        // Performans & Keskinlik: Ekran boyutlu + 256px taşma paylı (Viewport-Culled) Statik Sahne Önbelleği.
        // Her Zoom seviyesinde (0.30x..4.50x) çalışır; dış kara/ağaçlar + 56x56 zemin/ağaç/binaları tek sefer çizer.
        // Boşta, trafik/animasyon akarken ve ±256px sürüklemede sıfır yeniden çizim (<1ms DrawImageUnscaled)!
        private const int CACHE_MARJIN = 256;
        private Bitmap statikSahneCache;
        private readonly ChunkSahneOnbellek chunkOnbellek = new ChunkSahneOnbellek();
        private readonly OverlayRenderer overlayRenderer = new OverlayRenderer();
        public VeriKatmani AktifVeriKatmani { get; set; }
        private bool parselOnizlemeAktif;
        private int parselOnizR0, parselOnizC0, parselOnizR1, parselOnizC1;
        private BolgeTipi parselOnizTip = BolgeTipi.Yok;
        private bool parselOnizUygun = true;

        public void ParselOnizlemeAyarla(bool aktif, int r0, int c0, int r1, int c1, BolgeTipi tip, bool uygun = true)
        {
            parselOnizlemeAktif = aktif;
            parselOnizR0 = r0;
            parselOnizC0 = c0;
            parselOnizR1 = r1;
            parselOnizC1 = c1;
            parselOnizTip = tip;
            parselOnizUygun = uygun;
        }
        private float statikCacheOlcek = -1f;
        private float statikCachePanX;
        private float statikCachePanY;
        private float statikCacheAci = -999f;
        private int statikCacheEkranW;
        private int statikCacheEkranH;
        private bool statikCacheGecerli;
        private float trafikSenkBirikim = 1.0f;

        // Progressive (2 aşamalı) zoom: scroll sırasında hazır önbellek <2ms'de ölçeklenir,
        // scroll durduktan 0.16 sn sonra tek sefer jilet gibi keskin vektörle yeniden çizilir.
        private readonly System.Diagnostics.Stopwatch zoomSaat = System.Diagnostics.Stopwatch.StartNew();
        private double zoomSonHareketSn = -10.0;
        private bool zoomYenilemeBekliyor;
        private const double ZOOM_DEBOUNCE_SN = 0.22;

        // Önbellekli GDI+ fırça/kalemler (binlerce gereksiz allocation önler)
        private static readonly Brush[] YamaFircaIlkbahar = new Brush[]
        {
            new SolidBrush(Color.FromArgb(165, 145, 198, 102)),
            new SolidBrush(Color.FromArgb(165, 176, 216, 126)),
            new SolidBrush(Color.FromArgb(165, 156, 204, 110))
        };
        private static readonly Brush[] YamaFircaYaz = new Brush[]
        {
            new SolidBrush(Color.FromArgb(165, 154, 196, 92)),
            new SolidBrush(Color.FromArgb(165, 186, 218, 118)),
            new SolidBrush(Color.FromArgb(165, 166, 204, 98))
        };
        private static readonly Brush[] YamaFircaSonbahar = new Brush[]
        {
            new SolidBrush(Color.FromArgb(165, 176, 152, 88)),
            new SolidBrush(Color.FromArgb(165, 198, 182, 108)),
            new SolidBrush(Color.FromArgb(165, 164, 168, 96))
        };
        private static readonly Brush[] YamaFircaKis = new Brush[]
        {
            new SolidBrush(Color.FromArgb(165, 162, 186, 182)),
            new SolidBrush(Color.FromArgb(165, 194, 212, 208)),
            new SolidBrush(Color.FromArgb(165, 172, 192, 184))
        };
        private static readonly Brush[] YamaFircaKarli = new Brush[]
        {
            new SolidBrush(Color.FromArgb(165, 212, 224, 236)),
            new SolidBrush(Color.FromArgb(165, 238, 244, 250)),
            new SolidBrush(Color.FromArgb(165, 220, 232, 242))
        };
        private static readonly Pen OtKalemIlkbahar = new Pen(Color.FromArgb(104, 162, 68), 1.3f);
        private static readonly Pen OtKalemYaz = new Pen(Color.FromArgb(116, 158, 56), 1.3f);
        private static readonly Pen OtKalemSonbahar = new Pen(Color.FromArgb(138, 112, 54), 1.3f);
        private static readonly Pen OtKalemKis = new Pen(Color.FromArgb(118, 146, 140), 1.3f);
        private static readonly Pen OtKalemKarli = new Pen(Color.FromArgb(168, 184, 198), 1.3f);

        private Mevsim aktifCizimMevsimi = Mevsim.Ilkbahar;
        private HavaDurumu aktifCizimHavasi = HavaDurumu.Gunesli;
        private readonly Brush[] aktifYamaFircaCache = new Brush[3];
        private Pen aktifOtKalemCache;
        private int aktifYamaAnahtar = -1;

        // Önbellekli yükselti / falez / dağ fırçaları (0 kare başı GC tahsisi)
        private Brush aktifFalezUstFirca;
        private Brush aktifFalezAcikFirca;
        private Brush aktifFalezOrtaFirca;
        private Brush aktifFalezKoyuFirca;
        private Brush aktifDagZeminKayaFirca;
        private Brush aktifDagZeminKarFirca;
        private readonly Brush[] aktifDagKayaFircalar = new Brush[5];
        private readonly Brush[] aktifDagKarFircalar = new Brush[4];
        private readonly Brush[] aktifDagEtekFircalar = new Brush[3];
        private Pen aktifDagKenarKalemi;
        private Pen aktifFalezKenarKalemi;
        private static readonly Brush DagGolgeFircasi = new SolidBrush(Color.FromArgb(46, 18, 28, 36));
        private static readonly Brush DagCamAcikFirca = new SolidBrush(Color.FromArgb(62, 114, 72));
        private static readonly Brush DagCamKoyuFirca = new SolidBrush(Color.FromArgb(38, 78, 52));
        private static readonly Brush DagCamKarFirca = new SolidBrush(Color.FromArgb(228, 238, 248));

        private float aktifZOfset;

        // =========================================================================
        // SÜREKLİ ÜÇGEN-AĞLI (HEIGHTFIELD) ARAZİ & RIDGED ALP SIRADAĞLARI SİSTEMİ
        // =========================================================================
        private const int DIS_MENZIL = 52;
        private const int DIS_ADIM = 2;

        private struct AraziUcgen
        {
            public float R0, C0, Z0;
            public float R1, C1, Z1;
            public float R2, C2, Z2;
            public float Nr, Nc, Nz;
            public float OrtZ;
            public float Derinlik;
            public float MerkezUzak;
            public float Varyasyon;
            public bool IcAraziMi;
        }

        private float[,] icKoseYuk;
        private float[,] disKoseYuk;
        private int disBoyut;
        private int araziYukImza = int.MinValue;
        private List<AraziUcgen> disUcgenOnbellek;
        private readonly Dictionary<int, SolidBrush> araziFircaHavuzu = new Dictionary<int, SolidBrush>(256);
        private readonly Dictionary<int, Pen> araziKalemHavuzu = new Dictionary<int, Pen>(256);
        private int araziHavuzAnahtar = -1;

        private static float DegerNoise2D(int tohum, int gx, int gy)
        {
            unchecked
            {
                int h = tohum * 374761393 + gx * 668265263 + gy * 2147483647;
                h = (h ^ (h >> 13)) * 1274126177;
                h = h ^ (h >> 16);
                return (h & 0x7FFFFFFF) / 2147483647.0f;
            }
        }

        private static float YumusakNoise(int tohum, float x, float y)
        {
            int ix = (int)Math.Floor(x);
            int iy = (int)Math.Floor(y);
            float fx = x - ix;
            float fy = y - iy;
            // Quintic fade (C2 sürekli — üçgen sırt izi bırakmaz!)
            float ux = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
            float uy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);

            float v00 = DegerNoise2D(tohum, ix, iy);
            float v10 = DegerNoise2D(tohum, ix + 1, iy);
            float v01 = DegerNoise2D(tohum, ix, iy + 1);
            float v11 = DegerNoise2D(tohum, ix + 1, iy + 1);

            float nx0 = v00 + (v10 - v00) * ux;
            float nx1 = v01 + (v11 - v01) * ux;
            return nx0 + (nx1 - nx0) * uy;
        }

        private static float FbmNoise(int tohum, float x, float y, int oktav)
        {
            float toplam = 0f;
            float genlik = 0.5f;
            float frekans = 1f;
            float norm = 0f;
            for (int i = 0; i < oktav; i++)
            {
                toplam += YumusakNoise(tohum + i * 71, x * frekans, y * frekans) * genlik;
                norm += genlik;
                frekans *= 2.03f;
                genlik *= 0.5f;
            }
            return norm > 0f ? toplam / norm : 0f;
        }

        private static float RidgedFbm(int tohum, float x, float y, int oktav)
        {
            float toplam = 0f;
            float genlik = 0.55f;
            float frekans = 1f;
            float norm = 0f;
            float agirlik = 1f;
            for (int i = 0; i < oktav; i++)
            {
                float n = YumusakNoise(tohum + i * 97, x * frekans, y * frekans);
                float ridge = 1f - Math.Abs(n * 2f - 1f);
                ridge = ridge * ridge;
                ridge *= agirlik;
                agirlik = Math.Max(0.25f, Math.Min(1f, ridge * 1.45f));
                toplam += ridge * genlik;
                norm += genlik;
                frekans *= 2.08f;
                genlik *= 0.5f;
            }
            return norm > 0f ? toplam / norm : 0f;
        }

        private static float LerpF(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        private static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }

        private static float Smoothstep(float e0, float e1, float x)
        {
            float t = Clamp01((x - e0) / Math.Max(0.0001f, e1 - e0));
            return t * t * (3f - 2f * t);
        }

        private void AraziHavuzuTemizle()
        {
            foreach (SolidBrush b in araziFircaHavuzu.Values) b.Dispose();
            araziFircaHavuzu.Clear();
            foreach (Pen p in araziKalemHavuzu.Values) p.Dispose();
            araziKalemHavuzu.Clear();
        }

        private void AraziUcgenCiz(Graphics g, PointF[] buf, Color c)
        {
            // Renkleri 4'lü adımla kuantize et: görsel olarak kayıpsız, en fazla ~250 Brush/Pen önbellekte!
            int qr = c.R & 0xFC;
            int qg = c.G & 0xFC;
            int qb = c.B & 0xFC;
            int key = (qr << 16) | (qg << 8) | qb;

            SolidBrush br;
            if (!araziFircaHavuzu.TryGetValue(key, out br))
            {
                Color qc = Color.FromArgb(255, qr, qg, qb);
                br = new SolidBrush(qc);
                araziFircaHavuzu[key] = br;
            }

            Pen pen;
            if (!araziKalemHavuzu.TryGetValue(key, out pen))
            {
                Color qc = Color.FromArgb(255, qr, qg, qb);
                pen = new Pen(qc, 0.9f);
                pen.LineJoin = LineJoin.Round;
                araziKalemHavuzu[key] = pen;
            }

            g.FillPolygon(br, buf);
            g.DrawPolygon(pen, buf);
        }

        private float IcKoseYukGetirGuvenli(int r, int c, int n)
        {
            if (icKoseYuk == null) return 0f;
            if (r < 0) r = 0;
            else if (r > n) r = n;
            if (c < 0) c = 0;
            else if (c > n) c = n;
            return icKoseYuk[r, c];
        }

        private float SurekliYukseklikGetir(float r, float c)
        {
            int n = Sabitler.HARITA_SATIR;
            if (icKoseYuk == null) return 0f;

            if (r >= 0f && r <= n && c >= 0f && c <= n)
            {
                int r0 = (int)Math.Floor(r);
                int c0 = (int)Math.Floor(c);
                if (r0 >= n) r0 = n - 1;
                if (c0 >= n) c0 = n - 1;
                float fr = r - r0;
                float fc = c - c0;

                float z00 = icKoseYuk[r0, c0];
                float z01 = icKoseYuk[r0, c0 + 1];
                float z10 = icKoseYuk[r0 + 1, c0];
                float z11 = icKoseYuk[r0 + 1, c0 + 1];

                float z0 = z00 + (z01 - z00) * fc;
                float z1 = z10 + (z11 - z10) * fc;
                return z0 + (z1 - z0) * fr;
            }

            if (disKoseYuk != null)
            {
                float gx = (r + DIS_MENZIL) / DIS_ADIM;
                float gy = (c + DIS_MENZIL) / DIS_ADIM;
                int i0 = (int)Math.Floor(gx);
                int j0 = (int)Math.Floor(gy);
                if (i0 < 0 || j0 < 0 || i0 >= disBoyut - 1 || j0 >= disBoyut - 1) return 0f;
                float fi = gx - i0;
                float fj = gy - j0;
                float z00 = disKoseYuk[i0, j0];
                float z01 = disKoseYuk[i0, j0 + 1];
                float z10 = disKoseYuk[i0 + 1, j0];
                float z11 = disKoseYuk[i0 + 1, j0 + 1];
                return (z00 + (z01 - z00) * fj) * (1f - fi) + (z10 + (z11 - z10) * fj) * fi;
            }
            return 0f;
        }

        private float SurekliEgimTahmin(float r, float c)
        {
            float dx = SurekliYukseklikGetir(r + 0.6f, c) - SurekliYukseklikGetir(r - 0.6f, c);
            float dy = SurekliYukseklikGetir(r, c + 0.6f) - SurekliYukseklikGetir(r, c - 0.6f);
            float g = (float)Math.Sqrt(dx * dx + dy * dy) * 0.042f;
            return Clamp01(g / (float)Math.Sqrt(1f + g * g));
        }

        /// <summary>
        /// SehirMotoru'nun 80x80 yükselti verisiyle %100 uyumlu, iç ve dış araziyi
        /// dikişsiz birleştiren sürekli Ridged Multifractal yükseklik ağını oluşturur.
        /// </summary>
        private void AraziAgiVerileriniHazirla(SehirMotoru motor)
        {
            int imza = motor.HaritaTohmu * 397 ^ motor.YukseklikImzasi;
            if (icKoseYuk != null && disKoseYuk != null && araziYukImza == imza) return;

            int n = Sabitler.HARITA_SATIR;
            int tohum = motor.HaritaTohmu;
            icKoseYuk = new float[n + 1, n + 1];
            bool[,] kilitli = new bool[n + 1, n + 1];

            // 1) İç köşe yükseklikleri (merkez vadi ve bina/yol kareleri kesinlikle 0!)
            for (int r = 0; r <= n; r++)
            {
                for (int c = 0; c <= n; c++)
                {
                    int maks = 0;
                    int top = 0;
                    int adet = 0;
                    bool yapiVeyaYol = false;

                    for (int dr = -1; dr <= 0; dr++)
                    {
                        for (int dc = -1; dc <= 0; dc++)
                        {
                            int kr = r + dr;
                            int kc = c + dc;
                            if (kr >= 0 && kr < n && kc >= 0 && kc < n)
                            {
                                int y = motor.YukseklikGetir(kr, kc);
                                if (y > maks) maks = y;
                                top += y;
                                adet++;
                                if (motor.HaritaHucresiGetir(kr, kc) != null || motor.YolVarMi(kr, kc))
                                {
                                    yapiVeyaYol = true;
                                }
                            }
                        }
                    }

                    if (maks == 0)
                    {
                        icKoseYuk[r, c] = 0f;
                        kilitli[r, c] = true;
                        continue;
                    }

                    if (yapiVeyaYol && maks < 2)
                    {
                        icKoseYuk[r, c] = 0f;
                        kilitli[r, c] = true;
                        continue;
                    }

                    float ort = adet > 0 ? (top / (float)adet) : 0f;
                    float fbm = FbmNoise(tohum + 17, r * 0.085f, c * 0.085f, 3);
                    float ridge = RidgedFbm(tohum + 91, r * 0.092f, c * 0.092f, 4);
                    float ikincilRidge = RidgedFbm(tohum + 223, r * 0.165f, c * 0.165f, 3);
                    float keskinRidge = (float)Math.Pow(Clamp01(ridge), 1.35);

                    float yuk;
                    if (ort <= 1.0f)
                    {
                        // Yumuşak kıvrımlı yeşil tepeler (asla basamaklı kutu veya koyu kaya tümseği değil!)
                        float t = Clamp01(ort);
                        yuk = t * (6f + fbm * 14f + ridge * 7f);
                    }
                    else if (ort <= 2.0f)
                    {
                        // Ormanlık yamaçtan keskin kayalık sırta organik geçiş
                        float t = ort - 1.0f;
                        float tepeBaz = 14f + fbm * 14f + ridge * 10f;
                        float yamacBaz = 24f + keskinRidge * 78f + ikincilRidge * 22f;
                        yuk = LerpF(tepeBaz, yamacBaz, Smoothstep(0f, 1f, t));
                    }
                    else
                    {
                        // Heybetli, keskin sırtlı Alp Zirvesi Silsilesi
                        float t = Clamp01(ort - 2.0f);
                        float yamacBaz = 40f + keskinRidge * 88f + ikincilRidge * 26f;
                        float zirveBaz = 60f + keskinRidge * 142f + ikincilRidge * 34f;
                        yuk = LerpF(yamacBaz, zirveBaz, Smoothstep(0f, 1f, t));
                    }

                    // Vadi sınırından hemen dışarıda sıfırdan yumuşak çıkış (düzlüğe bıçak gibi düşmesin!)
                    if (maks == 1 && ort < 0.78f)
                    {
                        yuk *= Smoothstep(0.16f, 0.78f, ort);
                    }

                    icKoseYuk[r, c] = Math.Max(0f, yuk);
                }
            }

            // 2) Yalnızca alçak tepeleri yumuşat; yüksek dağ sırtlarını keskin ve dramatik tut!
            float[,] buf = new float[n + 1, n + 1];
            for (int iter = 0; iter < 1; iter++)
            {
                for (int r = 0; r <= n; r++)
                {
                    for (int c = 0; c <= n; c++)
                    {
                        if (kilitli[r, c])
                        {
                            buf[r, c] = 0f;
                            continue;
                        }
                        float kendi = icKoseYuk[r, c];
                        float sum = kendi * 2.2f;
                        float w = 2.2f;
                        if (r > 0) { sum += icKoseYuk[r - 1, c]; w += 1f; }
                        if (r < n) { sum += icKoseYuk[r + 1, c]; w += 1f; }
                        if (c > 0) { sum += icKoseYuk[r, c - 1]; w += 1f; }
                        if (c < n) { sum += icKoseYuk[r, c + 1]; w += 1f; }
                        float yumusak = sum / w;
                        // Yüksek zirvelerde (%82 ham keskin sırt, %18 yumuşatma) — kubbeleşme engellenir!
                        float yumusatmaOrani = kendi > 55f ? 0.18f : (kendi > 28f ? 0.42f : 0.78f);
                        buf[r, c] = LerpF(kendi, yumusak, yumusatmaOrani);
                    }
                }
                float[,] tmp = icKoseYuk;
                icKoseYuk = buf;
                buf = tmp;
            }

            // 3) Dış sürekli Alp sıradağ halkası (sınırda icKoseYuk ile %100 aynı yükseklik -> SIFIR DİKİŞ!)
            disBoyut = (n + DIS_MENZIL * 2) / DIS_ADIM + 1;
            disKoseYuk = new float[disBoyut, disBoyut];
            float merkez = n * 0.5f;

            for (int i = 0; i < disBoyut; i++)
            {
                float r = -DIS_MENZIL + i * DIS_ADIM;
                for (int j = 0; j < disBoyut; j++)
                {
                    float c = -DIS_MENZIL + j * DIS_ADIM;

                    if (r >= 0f && r <= n && c >= 0f && c <= n)
                    {
                        disKoseYuk[i, j] = icKoseYuk[(int)r, (int)c];
                        continue;
                    }

                    // En yakın iç sınır noktasındaki yükseklik (birebir süreklilik!)
                    float cr = Math.Max(0f, Math.Min(n, r));
                    float cc = Math.Max(0f, Math.Min(n, c));
                    float dr = r - cr;
                    float dc = c - cc;
                    float sinirMesafe = (float)Math.Sqrt(dr * dr + dc * dc);
                    float kenarYuk = icKoseYuk[(int)cr, (int)cc];

                    // Dış sıradağ silsilesi: doğal vadiler ve büyük zirve zincirleri
                    float fbm = FbmNoise(tohum + 41, r * 0.048f, c * 0.048f, 3);
                    float ridgeAna = RidgedFbm(tohum + 173, r * 0.040f, c * 0.040f, 4);
                    float ridgeDetay = RidgedFbm(tohum + 281, r * 0.090f, c * 0.090f, 3);

                    // Köşelerde daha heybetli masifler, kenarlarda geçiş vadileri
                    float aci = (float)Math.Atan2(r - merkez, c - merkez);
                    float sirtDalgasi = 0.62f + 0.38f * (float)Math.Abs(Math.Sin(aci * 2.0f + 0.35f));
                    float bolgeMask = Smoothstep(3f, 18f, sinirMesafe) * (1f - Smoothstep(36f, DIS_MENZIL - 1f, sinirMesafe));

                    float disYuk = bolgeMask * sirtDalgasi * (
                        (float)Math.Pow(Clamp01(ridgeAna), 1.6) * 185f +
                        ridgeAna * 36f +
                        ridgeDetay * 32f +
                        fbm * 14f - 10f);
                    if (disYuk < 0f) disYuk = 0f;

                    // İç kenar yüksekliğini dışa doğru yumuşakça sündür
                    float miras = kenarYuk * (float)Math.Exp(-sinirMesafe * 0.095f);
                    float toplam = Math.Max(miras, disYuk + miras * 0.45f);

                    // Sınırda gerçek yol uzantısı varsa o koridorda doğal dağ geçidi aç!
                    int kr = Math.Max(0, Math.Min(n - 1, (int)cr));
                    int kc = Math.Max(0, Math.Min(n - 1, (int)cc));
                    if (motor.YolVarMi(kr, kc))
                    {
                        toplam *= Smoothstep(0f, 5f, sinirMesafe);
                    }

                    // Çok alçak düz dalgalanmaları sıfırla ki çayır düzlüğüyle kaynaşsın
                    if (toplam < 1.2f) toplam = 0f;
                    disKoseYuk[i, j] = toplam;
                }
            }

            // Dış ağ üçgen geometrisini tek sefer önceden oluştur
            disUcgenOnbellek = new List<AraziUcgen>(disBoyut * disBoyut * 2);
            for (int i = 0; i < disBoyut - 1; i++)
            {
                float r0 = -DIS_MENZIL + i * DIS_ADIM;
                float r1 = r0 + DIS_ADIM;
                for (int j = 0; j < disBoyut - 1; j++)
                {
                    float c0 = -DIS_MENZIL + j * DIS_ADIM;
                    float c1 = c0 + DIS_ADIM;

                    // Oynanabilir 80x80 iç bölgeyi dış ağda atla (iç ağ yüksek çözünürlükte çizer)
                    if (r0 >= 0f && r1 <= n && c0 >= 0f && c1 <= n) continue;

                    float z00 = disKoseYuk[i, j];
                    float z01 = disKoseYuk[i, j + 1];
                    float z10 = disKoseYuk[i + 1, j];
                    float z11 = disKoseYuk[i + 1, j + 1];

                    // Tamamen düz (0) dış üçgenler arka plan + çayır yamalarıyla zaten çizili
                    if (z00 <= 0.1f && z01 <= 0.1f && z10 <= 0.1f && z11 <= 0.1f) continue;

                    bool flip = (((i + j) & 1) == 1);
                    if (!flip)
                    {
                        AraziUcgenEkle(disUcgenOnbellek, r0, c0, z00, r0, c1, z01, r1, c1, z11, n, tohum, false);
                        AraziUcgenEkle(disUcgenOnbellek, r0, c0, z00, r1, c1, z11, r1, c0, z10, n, tohum, false);
                    }
                    else
                    {
                        AraziUcgenEkle(disUcgenOnbellek, r0, c0, z00, r0, c1, z01, r1, c0, z10, n, tohum, false);
                        AraziUcgenEkle(disUcgenOnbellek, r0, c1, z01, r1, c1, z11, r1, c0, z10, n, tohum, false);
                    }
                }
            }

            araziYukImza = imza;
        }

        private static void AraziUcgenEkle(List<AraziUcgen> liste,
            float r0, float c0, float z0,
            float r1, float c1, float z1,
            float r2, float c2, float z2,
            int n, int tohum, bool icMi)
        {
            // Dünya normali: (P1 - P0) x (P2 - P0), yukarı bakan (+z) normal
            const float zOlcek = 0.056f;
            float ax = r1 - r0, ay = c1 - c0, az = (z1 - z0) * zOlcek;
            float bx = r2 - r0, by = c2 - c0, bz = (z2 - z0) * zOlcek;
            float nr = ay * bz - az * by;
            float nc = az * bx - ax * bz;
            float nz = ax * by - ay * bx;
            if (nz < 0f) { nr = -nr; nc = -nc; nz = -nz; }
            float len = (float)Math.Sqrt(nr * nr + nc * nc + nz * nz);
            if (len < 0.0001f) { nr = 0f; nc = 0f; nz = 1f; }
            else { nr /= len; nc /= len; nz /= len; }

            float mr = (r0 + r1 + r2) * 0.333333f;
            float mc = (c0 + c1 + c2) * 0.333333f;
            float merkez = n * 0.5f;
            float uzak = (float)Math.Sqrt((mr - merkez) * (mr - merkez) + (mc - merkez) * (mc - merkez));
            float var = DegerNoise2D(tohum + 409, (int)Math.Round(mr * 2f), (int)Math.Round(mc * 2f)) - 0.5f;

            liste.Add(new AraziUcgen
            {
                R0 = r0, C0 = c0, Z0 = z0,
                R1 = r1, C1 = c1, Z1 = z1,
                R2 = r2, C2 = c2, Z2 = z2,
                Nr = nr, Nc = nc, Nz = nz,
                OrtZ = (z0 + z1 + z2) * 0.333333f,
                Derinlik = 0f,
                MerkezUzak = uzak,
                Varyasyon = var,
                IcAraziMi = icMi
            });
        }

        private Color AraziUcgenRengiHesapla(AraziUcgen u, Mevsim mevsim, HavaDurumu hava, GunZamani gunZamani)
        {
            float ortZ = u.OrtZ;
            float egim = Clamp01(1f - u.Nz); // 0 = düz, 1 = dik uçurum

            // 1) Güneş yönü ve yumuşak gökyüzü dolgu ışığı (asla düz siyah gölge olmaz!)
            float Lr, Lc, Lz;
            float gunesGucu, golgeR, golgeG, golgeB;
            if (gunZamani == GunZamani.Aksam)
            {
                Lr = -0.78f; Lc = -0.34f; Lz = 0.44f;
                gunesGucu = 1.0f;
                golgeR = 0.44f; golgeG = 0.42f; golgeB = 0.62f;
            }
            else if (gunZamani == GunZamani.Gece)
            {
                Lr = -0.45f; Lc = -0.55f; Lz = 0.70f;
                gunesGucu = 0.75f;
                golgeR = 0.30f; golgeG = 0.36f; golgeB = 0.54f;
            }
            else
            {
                Lr = -0.64f; Lc = -0.44f; Lz = 0.63f;
                gunesGucu = 1.0f;
                golgeR = 0.52f; golgeG = 0.60f; golgeB = 0.74f; // Soğuk atmosferik gökyüzü yansıması!
            }

            float ndl = u.Nr * Lr + u.Nc * Lc + u.Nz * Lz;
            float diff = Clamp01((ndl + 0.16f) / 1.12f) * gunesGucu;

            // 2) Mevsimsel biyom taban renkleri
            Color cayirBaz = MevsimAnaKaraRengi(mevsim, hava);
            Color ormanBaz, kayaAcikBaz, kayaKoyuBaz, karBaz;
            float karCizgisi;

            if (hava == HavaDurumu.Karli)
            {
                ormanBaz = Color.FromArgb(148, 174, 176);
                kayaAcikBaz = Color.FromArgb(132, 146, 162);
                kayaKoyuBaz = Color.FromArgb(72, 86, 108);
                karBaz = Color.FromArgb(242, 248, 254);
                karCizgisi = 18f;
            }
            else if (mevsim == Mevsim.Sonbahar)
            {
                ormanBaz = Color.FromArgb(164, 128, 66);
                kayaAcikBaz = Color.FromArgb(156, 138, 118);
                kayaKoyuBaz = Color.FromArgb(88, 82, 82);
                karBaz = Color.FromArgb(244, 246, 250);
                karCizgisi = 88f;
            }
            else if (mevsim == Mevsim.Kis)
            {
                ormanBaz = Color.FromArgb(108, 134, 126);
                kayaAcikBaz = Color.FromArgb(138, 148, 160);
                kayaKoyuBaz = Color.FromArgb(76, 86, 104);
                karBaz = Color.FromArgb(244, 248, 252);
                karCizgisi = 56f;
            }
            else if (mevsim == Mevsim.Yaz)
            {
                ormanBaz = Color.FromArgb(98, 148, 68);
                kayaAcikBaz = Color.FromArgb(158, 148, 134);
                kayaKoyuBaz = Color.FromArgb(90, 88, 92);
                karBaz = Color.FromArgb(246, 249, 252);
                karCizgisi = 98f;
            }
            else
            {
                // İlkbahar
                ormanBaz = Color.FromArgb(96, 152, 74);
                kayaAcikBaz = Color.FromArgb(150, 146, 138);
                kayaKoyuBaz = Color.FromArgb(84, 88, 98);
                karBaz = Color.FromArgb(246, 249, 254);
                karCizgisi = 90f;
            }

            // İnce doğal kaya/toprak renk varyasyonu
            float v = u.Varyasyon * 18f;

            // 3) Yükseklik & Eğim bazlı doğal biyom geçişi (Splatting)
            //    Alçak tepeler (< 44px) taze yeşil/sonbahar altın kalır; kaya sadece yüksekte veya ÇOK dik uçurumda!
            float ormanOran = Smoothstep(6f, 34f, ortZ);
            float kayaYukOran = Smoothstep(46f, 92f, ortZ);
            float kayaEgimOran = Smoothstep(0.32f, 0.56f, egim);
            float kayaOran = Math.Max(kayaYukOran * 0.94f, kayaEgimOran * Smoothstep(20f, 44f, ortZ));

            // Alçak çayır renginden ormanlık eteğe
            float r = LerpF(cayirBaz.R, ormanBaz.R + v * 0.6f, ormanOran);
            float gr = LerpF(cayirBaz.G, ormanBaz.G + v * 0.45f, ormanOran);
            float b = LerpF(cayirBaz.B, ormanBaz.B + v * 0.25f, ormanOran);

            // Kaya katmanı (sırtta ve dik yamaçlarda granit/arduvaz dokusu)
            float kTon = Clamp01(0.42f + u.Varyasyon * 0.72f + Smoothstep(48f, 138f, ortZ) * 0.30f);
            float kR = LerpF(kayaKoyuBaz.R, kayaAcikBaz.R, kTon);
            float kG = LerpF(kayaKoyuBaz.G, kayaAcikBaz.G, kTon);
            float kB = LerpF(kayaKoyuBaz.B, kayaAcikBaz.B, kTon);
            r = LerpF(r, kR, kayaOran);
            gr = LerpF(gr, kG, kayaOran);
            b = LerpF(b, kB, kayaOran);

            // Kar şapkası: yükseklikten beslenir ama dik uçurumlarda kar tutmaz -> gerçekçi kaya çıkıntıları!
            float karEgimEngel = Smoothstep(0.28f, 0.56f, egim) * (hava == HavaDurumu.Karli ? 0.58f : 0.86f);
            float karHam = Smoothstep(karCizgisi - 14f, karCizgisi + 24f, ortZ + u.Varyasyon * 18f);
            float karOran = Clamp01(karHam * (1f - karEgimEngel));
            if (hava == HavaDurumu.Karli)
            {
                karOran = Math.Max(karOran, Smoothstep(0f, 14f, ortZ) * (1f - Smoothstep(0.32f, 0.56f, egim) * 0.78f));
            }
            r = LerpF(r, karBaz.R, karOran);
            gr = LerpF(gr, karBaz.G, karOran);
            b = LerpF(b, karBaz.B, karOran);

            // 4) Işıklandırma: Düz vadi kenarında (ortZ < 4px) dış çayırla birebir aynı parlaklık (SIFIR DİKİŞ!)
            //    Yüksek sırtlarda güneşli/gölgeli yüz kontrastı belirgin -> bıçak gibi net 3D Alp hacmi!
            float isikUygulama = Smoothstep(0.5f, 14f, ortZ);
            float aydR = LerpF(golgeR * 0.94f, gunZamani == GunZamani.Aksam ? 1.24f : 1.12f, diff);
            float aydG = LerpF(golgeG * 0.94f, gunZamani == GunZamani.Aksam ? 0.98f : 1.09f, diff);
            float aydB = LerpF(golgeB * 0.98f, gunZamani == GunZamani.Aksam ? 0.86f : 1.03f, diff);

            r *= LerpF(1f, aydR, isikUygulama);
            gr *= LerpF(1f, aydG, isikUygulama);
            b *= LerpF(1f, aydB, isikUygulama);

            // 5) Atmosferik perspektif (uzaktaki dış sıradağlar yumuşak ufuk tonuna karışır -> derinlik!)
            if (!u.IcAraziMi && u.MerkezUzak > 48f)
            {
                float pus = Clamp01((u.MerkezUzak - 48f) / 48f) * 0.34f * Smoothstep(6f, 40f, ortZ);
                Color ufukBaz = (hava == HavaDurumu.Karli)
                    ? Color.FromArgb(214, 228, 240)
                    : (gunZamani == GunZamani.Aksam
                        ? Color.FromArgb(148, 132, 168)
                        : (gunZamani == GunZamani.Gece
                            ? Color.FromArgb(38, 56, 82)
                            : Color.FromArgb(176, 206, 224)));
                r = LerpF(r, ufukBaz.R, pus);
                gr = LerpF(gr, ufukBaz.G, pus);
                b = LerpF(b, ufukBaz.B, pus);
            }

            Color hamRenk = Color.FromArgb(
                Math.Max(0, Math.Min(255, (int)r)),
                Math.Max(0, Math.Min(255, (int)gr)),
                Math.Max(0, Math.Min(255, (int)b)));

            // Atmosfer filtresi (gece/akşam/yağmur/fırtına) — düz zeminle aynı ton uyumu!
            if (ortZ < 4f)
            {
                return AtmosferliKaraRengi(hamRenk, hava, gunZamani);
            }
            if (gunZamani == GunZamani.Gece)
            {
                return Color.FromArgb(
                    Math.Max(0, Math.Min(255, (int)(hamRenk.R * 0.30f))),
                    Math.Max(0, Math.Min(255, (int)(hamRenk.G * 0.36f))),
                    Math.Max(0, Math.Min(255, (int)(hamRenk.B * 0.48f))));
            }
            if (gunZamani == GunZamani.Aksam)
            {
                return Color.FromArgb(
                    Math.Max(0, Math.Min(255, (int)(hamRenk.R * 0.80f))),
                    Math.Max(0, Math.Min(255, (int)(hamRenk.G * 0.68f))),
                    Math.Max(0, Math.Min(255, (int)(hamRenk.B * 0.68f))));
            }
            if (hava == HavaDurumu.Firtinali)
            {
                return Color.FromArgb(
                    Math.Max(0, Math.Min(255, (int)(hamRenk.R * 0.74f))),
                    Math.Max(0, Math.Min(255, (int)(hamRenk.G * 0.78f))),
                    Math.Max(0, Math.Min(255, (int)(hamRenk.B * 0.82f))));
            }
            if (hava == HavaDurumu.Yagmurlu)
            {
                return Color.FromArgb(
                    Math.Max(0, Math.Min(255, (int)(hamRenk.R * 0.84f))),
                    Math.Max(0, Math.Min(255, (int)(hamRenk.G * 0.88f))),
                    Math.Max(0, Math.Min(255, (int)(hamRenk.B * 0.90f))));
            }
            return hamRenk;
        }

        private static float ZeminYukPx(int yukseklik)
        {
            if (yukseklik <= 0) return 0f;
            if (yukseklik == 1) return 9f;
            if (yukseklik == 2) return 21f;
            return 36f;
        }

        // Mevsim ve gece/gündüz atmosferine uyumlu önbellekli ağaç/çalı taç fırçaları
        private readonly Brush[] aktifAgacYesilFircalar = new Brush[6];
        private readonly Pen[] aktifAgacYesilKalemler = new Pen[6];
        private readonly Brush[] aktifAgacPembeFircalar = new Brush[6];
        private readonly Pen[] aktifAgacPembeKalemler = new Pen[6];
        private Brush aktifAgacGovdeAcikFirca;
        private Brush aktifAgacGovdeOrtaFirca;
        private Brush aktifAgacGovdeKoyuFirca;
        private Brush aktifAgacGolgeFircasi;
        private Brush aktifDagCamAcikFirca;
        private Brush aktifDagCamKoyuFirca;
        private Brush aktifTepeYuzAcikFirca;
        private Brush aktifTepeYuzOrtaFirca;
        private Brush aktifTepeYuzKoyuFirca;
        private Brush aktifDagZeminEtekFirca;

        private static Color RenkAyarla(Color c, float carpan)
        {
            return Color.FromArgb(
                c.A,
                Math.Max(0, Math.Min(255, (int)(c.R * carpan))),
                Math.Max(0, Math.Min(255, (int)(c.G * carpan))),
                Math.Max(0, Math.Min(255, (int)(c.B * carpan))));
        }

        private void FircaYenile(ref Brush hedef, Color yeniRenk)
        {
            if (hedef != null) hedef.Dispose();
            hedef = new SolidBrush(yeniRenk);
        }

        private void AktifZeminFircalariniGuncelle(Mevsim mevsim, HavaDurumu hava, GunZamani gunZamani)
        {
            int anahtar = ((int)mevsim * 100) + ((int)hava * 10) + (int)gunZamani;
            if (aktifYamaAnahtar == anahtar && aktifOtKalemCache != null && aktifFalezUstFirca != null) return;

            Color[] bazYamalar = MevsimYamaRenkleri(mevsim, hava);
            for (int i = 0; i < 3; i++)
            {
                if (aktifYamaFircaCache[i] != null) aktifYamaFircaCache[i].Dispose();
                Color c = AtmosferliKaraRengi(bazYamalar[i], hava, gunZamani);
                aktifYamaFircaCache[i] = new SolidBrush(Color.FromArgb(165, c));
            }

            Color otBaz = Color.FromArgb(104, 162, 68);
            if (hava == HavaDurumu.Karli) otBaz = Color.FromArgb(168, 184, 198);
            else if (mevsim == Mevsim.Yaz) otBaz = Color.FromArgb(116, 158, 56);
            else if (mevsim == Mevsim.Sonbahar) otBaz = Color.FromArgb(138, 112, 54);
            else if (mevsim == Mevsim.Kis) otBaz = Color.FromArgb(118, 146, 140);

            if (aktifOtKalemCache != null) aktifOtKalemCache.Dispose();
            aktifOtKalemCache = new Pen(AtmosferliKaraRengi(otBaz, hava, gunZamani), 1.3f);

            // Mevsimsel falez / yamaç & dağ renk paletleri (tümü atmosferle dikişsiz!)
            Color ustBandBaz = MevsimAnaKaraRengi(mevsim, hava);
            Color kayaAcikBaz, kayaKoyuBaz, etekBaz;
            if (hava == HavaDurumu.Karli)
            {
                ustBandBaz = Color.FromArgb(228, 238, 246);
                kayaAcikBaz = Color.FromArgb(156, 166, 178);
                kayaKoyuBaz = Color.FromArgb(92, 104, 120);
                etekBaz = Color.FromArgb(196, 212, 224);
            }
            else if (mevsim == Mevsim.Sonbahar)
            {
                kayaAcikBaz = Color.FromArgb(154, 134, 112);
                kayaKoyuBaz = Color.FromArgb(96, 80, 68);
                etekBaz = Color.FromArgb(158, 138, 82);
            }
            else if (mevsim == Mevsim.Kis)
            {
                kayaAcikBaz = Color.FromArgb(142, 150, 162);
                kayaKoyuBaz = Color.FromArgb(82, 92, 106);
                etekBaz = Color.FromArgb(132, 148, 140);
            }
            else if (mevsim == Mevsim.Yaz)
            {
                kayaAcikBaz = Color.FromArgb(158, 146, 128);
                kayaKoyuBaz = Color.FromArgb(96, 88, 78);
                etekBaz = Color.FromArgb(128, 166, 82);
            }
            else
            {
                // İlkbahar
                kayaAcikBaz = Color.FromArgb(150, 144, 132);
                kayaKoyuBaz = Color.FromArgb(88, 86, 82);
                etekBaz = Color.FromArgb(120, 168, 88);
            }

            Color ustBand = AtmosferliKaraRengi(RenkAyarla(ustBandBaz, 0.94f), hava, gunZamani);
            Color kayaAcik = AtmosferliKaraRengi(kayaAcikBaz, hava, gunZamani);
            Color kayaOrta = AtmosferliKaraRengi(Color.FromArgb(
                (kayaAcikBaz.R + kayaKoyuBaz.R) / 2,
                (kayaAcikBaz.G + kayaKoyuBaz.G) / 2,
                (kayaAcikBaz.B + kayaKoyuBaz.B) / 2), hava, gunZamani);
            Color kayaKoyu = AtmosferliKaraRengi(kayaKoyuBaz, hava, gunZamani);

            FircaYenile(ref aktifFalezUstFirca, ustBand);
            FircaYenile(ref aktifFalezAcikFirca, kayaAcik);
            FircaYenile(ref aktifFalezOrtaFirca, kayaOrta);
            FircaYenile(ref aktifFalezKoyuFirca, kayaKoyu);
            FircaYenile(ref aktifDagZeminKayaFirca, AtmosferliKaraRengi(RenkAyarla(kayaAcikBaz, 0.92f), hava, gunZamani));
            FircaYenile(ref aktifDagZeminKarFirca, AtmosferliKaraRengi(Color.FromArgb(232, 240, 248), hava, gunZamani));

            float[] kayaTonlar = new float[] { 1.12f, 1.00f, 0.87f, 0.74f, 0.62f };
            for (int i = 0; i < 5; i++)
            {
                Color c = AtmosferliKaraRengi(RenkAyarla(kayaAcikBaz, kayaTonlar[i]), hava, gunZamani);
                FircaYenile(ref aktifDagKayaFircalar[i], c);
            }

            Color karBaz = Color.FromArgb(244, 248, 252);
            float[] karTonlar = new float[] { 1.02f, 0.93f, 0.84f, 0.74f };
            for (int i = 0; i < 4; i++)
            {
                Color c = AtmosferliKaraRengi(RenkAyarla(karBaz, karTonlar[i]), hava, gunZamani);
                FircaYenile(ref aktifDagKarFircalar[i], c);
            }

            float[] etekTonlar = new float[] { 1.06f, 0.92f, 0.78f };
            for (int i = 0; i < 3; i++)
            {
                Color c = AtmosferliKaraRengi(RenkAyarla(etekBaz, etekTonlar[i]), hava, gunZamani);
                FircaYenile(ref aktifDagEtekFircalar[i], c);
            }

            if (aktifDagKenarKalemi != null) aktifDagKenarKalemi.Dispose();
            aktifDagKenarKalemi = new Pen(Color.FromArgb(30, kayaKoyu), 0.65f);
            if (aktifFalezKenarKalemi != null) aktifFalezKenarKalemi.Dispose();
            aktifFalezKenarKalemi = new Pen(Color.FromArgb(26, kayaKoyu), 0.7f);

            // Alçak yeşil tepe (yuk==1) yumuşak çim/kar yamaç tonları — sert kaya duvarı yerine organik yükselti!
            Color tepeBaz = MevsimAnaKaraRengi(mevsim, hava);
            FircaYenile(ref aktifTepeYuzAcikFirca, AtmosferliKaraRengi(RenkAyarla(tepeBaz, 0.96f), hava, gunZamani));
            FircaYenile(ref aktifTepeYuzOrtaFirca, AtmosferliKaraRengi(RenkAyarla(tepeBaz, 0.88f), hava, gunZamani));
            FircaYenile(ref aktifTepeYuzKoyuFirca, AtmosferliKaraRengi(RenkAyarla(tepeBaz, 0.80f), hava, gunZamani));
            FircaYenile(ref aktifDagZeminEtekFirca, AtmosferliKaraRengi(RenkAyarla(etekBaz, 0.98f), hava, gunZamani));

            // Mevsimsel ve atmosferik (gece/akşam/yağmur/karlı) ağaç taç ve gövde paletleri
            Color[] kaynakYesil;
            if (hava == HavaDurumu.Karli)
            {
                kaynakYesil = new Color[]
                {
                    Color.FromArgb(238, 244, 250),
                    Color.FromArgb(212, 226, 236),
                    Color.FromArgb(168, 192, 190),
                    Color.FromArgb(118, 148, 142),
                    Color.FromArgb(84, 112, 108),
                    Color.FromArgb(62, 86, 84)
                };
            }
            else if (mevsim == Mevsim.Sonbahar)
            {
                kaynakYesil = new Color[]
                {
                    Color.FromArgb(236, 186, 88),
                    Color.FromArgb(216, 154, 68),
                    Color.FromArgb(188, 134, 64),
                    Color.FromArgb(148, 128, 62),
                    Color.FromArgb(112, 108, 56),
                    Color.FromArgb(84, 82, 44)
                };
            }
            else if (mevsim == Mevsim.Kis)
            {
                kaynakYesil = new Color[]
                {
                    Color.FromArgb(174, 196, 186),
                    Color.FromArgb(146, 174, 162),
                    Color.FromArgb(118, 148, 136),
                    Color.FromArgb(92, 122, 112),
                    Color.FromArgb(72, 98, 90),
                    Color.FromArgb(54, 76, 70)
                };
            }
            else
            {
                kaynakYesil = LowPolyYesilPalet;
            }

            for (int i = 0; i < 6; i++)
            {
                Color cy = AtmosferliKaraRengi(kaynakYesil[i], hava, gunZamani);
                if (aktifAgacYesilFircalar[i] != null) aktifAgacYesilFircalar[i].Dispose();
                aktifAgacYesilFircalar[i] = new SolidBrush(cy);
                if (aktifAgacYesilKalemler[i] != null) aktifAgacYesilKalemler[i].Dispose();
                aktifAgacYesilKalemler[i] = new Pen(cy, 0.7f);

                Color cp = AtmosferliKaraRengi(LowPolyPembePalet[i], hava, gunZamani);
                if (aktifAgacPembeFircalar[i] != null) aktifAgacPembeFircalar[i].Dispose();
                aktifAgacPembeFircalar[i] = new SolidBrush(cp);
                if (aktifAgacPembeKalemler[i] != null) aktifAgacPembeKalemler[i].Dispose();
                aktifAgacPembeKalemler[i] = new Pen(cp, 0.7f);
            }

            FircaYenile(ref aktifAgacGovdeAcikFirca, AtmosferliKaraRengi(Color.FromArgb(162, 110, 69), hava, gunZamani));
            FircaYenile(ref aktifAgacGovdeOrtaFirca, AtmosferliKaraRengi(Color.FromArgb(136, 89, 54), hava, gunZamani));
            FircaYenile(ref aktifAgacGovdeKoyuFirca, AtmosferliKaraRengi(Color.FromArgb(106, 68, 40), hava, gunZamani));
            int golgeAlpha = (gunZamani == GunZamani.Gece) ? 28 : 42;
            FircaYenile(ref aktifAgacGolgeFircasi, Color.FromArgb(golgeAlpha, 16, 32, 20));
            FircaYenile(ref aktifDagCamAcikFirca, AtmosferliKaraRengi(hava == HavaDurumu.Karli ? Color.FromArgb(228, 238, 248) : Color.FromArgb(62, 114, 72), hava, gunZamani));
            FircaYenile(ref aktifDagCamKoyuFirca, AtmosferliKaraRengi(Color.FromArgb(38, 78, 52), hava, gunZamani));

            aktifYamaAnahtar = anahtar;
        }

        // Gerçek sürekli 360° kamera yörüngesi (radyan) ve sıfır tahsisli derinlik sıralama tamponları
        private float kameraAcisi;
        private float hedefKameraAcisi;
        private float camCos = 1.0f;
        private float camSin = 0.0f;
        private readonly int[] siraIndeks = new int[Sabitler.HARITA_SATIR * Sabitler.HARITA_SUTUN];
        private readonly float[] siraDerinlik = new float[Sabitler.HARITA_SATIR * Sabitler.HARITA_SUTUN];

        // Çoklu-kare bina çizimi için yerel ölçek dönüşümü (1x1, 2x1, 2x2, 3x2, 3x3)
        private bool binaOlcekAktif;
        private float binaKokR;
        private float binaKokC;
        private float binaOlcekR = 1.0f;
        private float binaOlcekC = 1.0f;
        private float binaOlcekZ = 1.0f;

        private enum DerinlikNesneTuru
        {
            Agac = 0,
            Bina = 1,
            SivilArac = 2,
            GorevAraci = 3,
            SokakLambasi = 4,
            Dag = 5
        }

        private struct DerinlikNesne
        {
            public DerinlikNesneTuru Tur;
            public float Derinlik;
            public int Satir;
            public int Sutun;
            public Yapi Bina;
            public SivilArac SivilAracRef;
            public GorevAraci GorevAraciRef;
            public float AracR;
            public float AracC;
            public int DirR;
            public int DirC;
            public float DagZTaban;
        }

        private static float BinaYukseklikCarpani(Yapi y)
        {
            if (y == null) return 1.0f;
            return (y.BoyutSatir + y.BoyutSutun) * 0.42f;
        }

        private float BinaEfektifYuksekligi(Yapi y)
        {
            return BinaYuksekligiGetir(y) * BinaYukseklikCarpani(y);
        }

        private float IzometrikDerinlik(float r, float c, int n)
        {
            float merkez = n * 0.5f;
            float dr = r - merkez;
            float dc = c - merkez;
            return dr * (camCos - camSin) + dc * (camCos + camSin);
        }

        private static Brush[] FircaDizisiOlustur(Color[] palet)
        {
            Brush[] dizi = new Brush[palet.Length];
            for (int i = 0; i < palet.Length; i++)
            {
                dizi[i] = new SolidBrush(palet[i]);
            }
            return dizi;
        }

        private static Pen[] KalemDizisiOlustur(Color[] palet, float kalinlik)
        {
            Pen[] dizi = new Pen[palet.Length];
            for (int i = 0; i < palet.Length; i++)
            {
                dizi[i] = new Pen(palet[i], kalinlik);
            }
            return dizi;
        }

        public float PanX { get; set; }
        public float PanY { get; set; }
        public float Zoom { get; private set; }
        public float KameraAcisi { get { return kameraAcisi; } }
        public int KameraAcisiDerece
        {
            get
            {
                int deg = (int)Math.Round(kameraAcisi * 180.0 / Math.PI) % 360;
                if (deg < 0) deg += 360;
                return deg;
            }
        }
        public int Rotasyon
        {
            get
            {
                int q = (int)Math.Round(kameraAcisi / (Math.PI * 0.5)) % 4;
                if (q < 0) q += 4;
                return q;
            }
        }
        public bool KameraDonuyorMu { get; set; }
        public int AnimasyonAdimi { get; private set; }

        public Rectangle RectSolDondur { get; private set; }
        public Rectangle RectSagDondur { get; private set; }
        public Rectangle RectKameraSifirla { get; private set; }
        public Rectangle RectMiniHarita { get; private set; }

        private List<SivilArac> sivilAraclar;
        private Random trafikRnd;
        private GunZamani aktifGunZamani;

        public IzometrikSehirRenderer()
        {
            sivilAraclar = new List<SivilArac>();
            trafikRnd = new Random(2026);
            aktifGunZamani = GunZamani.Gunduz;
            KamerayiSifirla();
            AnimasyonAdimi = 0;
        }

        public void TrafikSifirla()
        {
            sivilAraclar.Clear();
        }

        public void KamerayiSifirla()
        {
            PanX = 0f;
            Zoom = 0.84f;
            PanY = -Sabitler.HARITA_SATIR * TEMEL_KARO_YARIM_YUK * Zoom;
            kameraAcisi = 0f;
            hedefKameraAcisi = 0f;
            KameraDonuyorMu = false;
            CamTrigGuncelle();
        }

        private void CamTrigGuncelle()
        {
            camCos = (float)Math.Cos(kameraAcisi);
            camSin = (float)Math.Sin(kameraAcisi);
        }

        public void AnimasyonIlerlet()
        {
            AnimasyonAdimi = (AnimasyonAdimi + 1) % 3600;
        }

        public void HaritayiDondur(int yonFarki)
        {
            // Tek sabit izometrik perspektif: kamera döndürme devre dışı.
        }

        public void KamerayiDondurRadyan(float deltaRadyan)
        {
            // Tek sabit izometrik perspektif: kamera döndürme devre dışı.
        }

        public bool KamerayiGuncelle(float deltaTime)
        {
            float fark = hedefKameraAcisi - kameraAcisi;
            if (Math.Abs(fark) <= 0.0008f)
            {
                if (kameraAcisi != hedefKameraAcisi)
                {
                    kameraAcisi = hedefKameraAcisi;
                    CamTrigGuncelle();
                    return true;
                }
                return false;
            }

            float yumusak = 1.0f - (float)Math.Exp(-12.0 * Math.Max(0.001, deltaTime));
            kameraAcisi += fark * yumusak;
            CamTrigGuncelle();
            return true;
        }

        private const float MIN_ZOOM = 0.30f;
        private const float MAX_ZOOM = 4.50f;

        public void KamerayiSinirla()
        {
            if (Zoom < MIN_ZOOM) Zoom = MIN_ZOOM;
            if (Zoom > MAX_ZOOM) Zoom = MAX_ZOOM;

            int n = Sabitler.HARITA_SATIR;
            float merkezPanY = -n * TEMEL_KARO_YARIM_YUK * Zoom;
            // Merkezden her yöne güvenli kaydırma -> tüm 80x80 arazi ve köşe dağları erişilebilir ama dış boşluk görünmez
            float maksPanX = n * 0.44f * TEMEL_KARO_YARIM_GEN * Zoom;
            float maksPanY = n * 0.44f * TEMEL_KARO_YARIM_YUK * Zoom;

            if (PanX < -maksPanX) PanX = -maksPanX;
            if (PanX > maksPanX) PanX = maksPanX;
            if (PanY < merkezPanY - maksPanY) PanY = merkezPanY - maksPanY;
            if (PanY > merkezPanY + maksPanY) PanY = merkezPanY + maksPanY;
        }

        public void ZoomUygula(int ekranGenislik, int ekranYukseklik, Point fareKonumu, int wheelDelta)
        {
            float eskiZoom = Zoom;
            float carpan = wheelDelta > 0 ? 1.13f : 0.885f;
            float yeniZoom = eskiZoom * carpan;
            if (yeniZoom < MIN_ZOOM) yeniZoom = MIN_ZOOM;
            if (yeniZoom > MAX_ZOOM) yeniZoom = MAX_ZOOM;

            if (Math.Abs(yeniZoom - eskiZoom) < 0.001f) return;

            float merkezX = ekranGenislik * 0.5f + PanX;
            float merkezY = ekranYukseklik * 0.5f + PanY;
            float dx = fareKonumu.X - merkezX;
            float dy = fareKonumu.Y - merkezY;

            float oran = yeniZoom / eskiZoom;
            PanX -= dx * (oran - 1.0f);
            PanY -= dy * (oran - 1.0f);
            Zoom = yeniZoom;
            zoomSonHareketSn = zoomSaat.Elapsed.TotalSeconds;
            zoomYenilemeBekliyor = true;
            KamerayiSinirla();
        }

        /// <summary>
        /// Kullanıcı zoom yapmayı bıraktıktan kısa süre sonra keskin vektör önbelleğini
        /// tek sefer yenilemek için FormAnaSehir animasyon döngüsünden sorgulanır.
        /// </summary>
        public bool ZoomYenilemeHazirMi()
        {
            if (!zoomYenilemeBekliyor) return false;
            return (zoomSaat.Elapsed.TotalSeconds - zoomSonHareketSn) >= ZOOM_DEBOUNCE_SN;
        }

        private int ParselHash(int r, int c, int tuz)
        {
            int h = (r * 374761393) ^ (c * 668265263) ^ (tuz * 1274126177);
            h = (h ^ (h >> 13)) * 1103515245;
            return h & 0x7FFFFFFF;
        }

        private void KareleriDerinligeGoreSirala(int n)
        {
            float merkez = n * 0.5f;
            float katsR = camCos - camSin;
            float katsC = camCos + camSin;
            int idx = 0;
            for (int r = 0; r < n; r++)
            {
                float dr = (r + 0.5f) - merkez;
                float taban = dr * katsR;
                for (int c = 0; c < n; c++)
                {
                    float dc = (c + 0.5f) - merkez;
                    siraIndeks[idx] = r * n + c;
                    siraDerinlik[idx] = taban + dc * katsC;
                    idx++;
                }
            }

            Array.Sort(siraDerinlik, siraIndeks, 0, idx);
        }

        private PointF IzometrikNokta(float r, float c, float z, float kokX, float kokY)
        {
            if (binaOlcekAktif)
            {
                r = binaKokR + (r - binaKokR) * binaOlcekR;
                c = binaKokC + (c - binaKokC) * binaOlcekC;
                z = z * binaOlcekZ;
            }

            float tw = TEMEL_KARO_YARIM_GEN * Zoom;
            float th = TEMEL_KARO_YARIM_YUK * Zoom;
            float merkez = Sabitler.HARITA_SATIR * 0.5f;

            float dr = r - merkez;
            float dc = c - merkez;
            float bX = dc - dr;
            float bY = dc + dr;
            float rotX = bX * camCos - bY * camSin;
            float rotY = bX * camSin + bY * camCos;

            float merkezEkranY = kokY + Sabitler.HARITA_SATIR * th;
            float sx = kokX + rotX * tw;
            float sy = merkezEkranY + rotY * th - ((z + aktifZOfset) * Zoom);
            return new PointF(sx, sy);
        }

        private bool EkranIcindeMi(PointF merkez, int w, int h)
        {
            float payX = 180f * Zoom + 95f;
            float payYust = 280f * Zoom + 115f;
            float payYalt = 180f * Zoom + 100f;
            return merkez.X >= -payX && merkez.X <= w + payX &&
                   merkez.Y >= -payYust && merkez.Y <= h + payYalt;
        }

        public bool EkrandanHaritaKaresiBul(int ekranW, int ekranH, Point fare, SehirMotoru motor, out int satir, out int sutun)
        {
            float kokX = ekranW * 0.5f + PanX;
            float kokY = ekranH * 0.5f + PanY;
            int n = Sabitler.HARITA_SATIR;

            // Benzersiz binaları önden arkaya (derinlik büyükten küçüğe) kontrol et
            List<Yapi> yapilar = motor.TumYapilariGetir();
            List<DerinlikNesne> binaListesi = new List<DerinlikNesne>(yapilar.Count);
            for (int i = 0; i < yapilar.Count; i++)
            {
                Yapi b = yapilar[i];
                binaListesi.Add(new DerinlikNesne
                {
                    Bina = b,
                    Satir = b.Satir,
                    Sutun = b.Sutun,
                    Derinlik = IzometrikDerinlik(b.Satir + b.BoyutSatir * 0.5f, b.Sutun + b.BoyutSutun * 0.5f, n)
                });
            }
            binaListesi.Sort((a, b) => b.Derinlik.CompareTo(a.Derinlik));

            for (int i = 0; i < binaListesi.Count; i++)
            {
                Yapi b = binaListesi[i].Bina;
                float r0 = b.Satir;
                float c0 = b.Sutun;
                float r1 = r0 + b.BoyutSatir;
                float c1 = c0 + b.BoyutSutun;

                float binaTabanZ = ZeminYukPx(motor.YukseklikGetir(b.Satir, b.Sutun));
                float binaYuk = binaTabanZ + BinaEfektifYuksekligi(b);
                if (b.InsaatHalindeMi) binaYuk = binaTabanZ + Math.Max(14f, BinaEfektifYuksekligi(b) * (float)(b.InsaatYuzdesi / 100.0));

                PointF p00u = IzometrikNokta(r0, c0, binaYuk, kokX, kokY);
                PointF p01u = IzometrikNokta(r0, c1, binaYuk, kokX, kokY);
                PointF p11u = IzometrikNokta(r1, c1, binaYuk, kokX, kokY);
                PointF p10u = IzometrikNokta(r1, c0, binaYuk, kokX, kokY);

                PointF p00a = IzometrikNokta(r0, c0, binaTabanZ, kokX, kokY);
                PointF p01a = IzometrikNokta(r0, c1, binaTabanZ, kokX, kokY);
                PointF p11a = IzometrikNokta(r1, c1, binaTabanZ, kokX, kokY);
                PointF p10a = IzometrikNokta(r1, c0, binaTabanZ, kokX, kokY);

                float minX = Math.Min(Math.Min(p00a.X, p01a.X), Math.Min(p11a.X, p10a.X));
                float maxX = Math.Max(Math.Max(p00a.X, p01a.X), Math.Max(p11a.X, p10a.X));
                float minY = Math.Min(Math.Min(p00u.Y, p01u.Y), Math.Min(p11u.Y, p10u.Y));
                float maxY = Math.Max(Math.Max(p00a.Y, p01a.Y), Math.Max(p11a.Y, p10a.Y));

                if (fare.X >= minX && fare.X <= maxX && fare.Y >= minY && fare.Y <= maxY)
                {
                    satir = b.Satir;
                    sutun = b.Sutun;
                    return true;
                }
            }

            return EkrandanZeminKaresiBul(ekranW, ekranH, fare, motor, out satir, out sutun);
        }

        public bool EkrandanZeminKaresiBul(int ekranW, int ekranH, Point fare, out int satir, out int sutun)
        {
            return EkrandanZeminKaresiBul(ekranW, ekranH, fare, null, out satir, out sutun);
        }

        public bool EkrandanZeminKaresiBul(int ekranW, int ekranH, Point fare, SehirMotoru motor, out int satir, out int sutun)
        {
            float kokX = ekranW * 0.5f + PanX;
            float kokY = ekranH * 0.5f + PanY;
            float tw = TEMEL_KARO_YARIM_GEN * Zoom;
            float th = TEMEL_KARO_YARIM_YUK * Zoom;
            int n = Sabitler.HARITA_SATIR;
            float merkez = n * 0.5f;
            float merkezEkranY = kokY + n * th;

            int minSeviye = 0;
            int maxSeviye = (motor != null) ? SehirMotoru.MAKS_YUKSEKLIK : 0;

            for (int seviye = maxSeviye; seviye >= minSeviye; seviye--)
            {
                float zPx = ZeminYukPx(seviye) * Zoom;
                float rotX = (fare.X - kokX) / tw;
                float rotY = ((fare.Y + zPx) - merkezEkranY) / th;
                float bX = rotX * camCos + rotY * camSin;
                float bY = -rotX * camSin + rotY * camCos;

                float dc = (bY + bX) * 0.5f;
                float dr = (bY - bX) * 0.5f;

                int r = (int)Math.Floor(dr + merkez);
                int c = (int)Math.Floor(dc + merkez);

                if (r >= 0 && r < n && c >= 0 && c < n)
                {
                    if (motor == null || motor.YukseklikGetir(r, c) == seviye || seviye == 0)
                    {
                        satir = r;
                        sutun = c;
                        return true;
                    }
                }
            }

            satir = -1;
            sutun = -1;
            return false;
        }

        public bool MiniHaritadanOdakla(Point fare, int ekranW, int ekranH)
        {
            if (!RectMiniHarita.Contains(fare)) return false;

            int icPad = 10;
            int haritaBoy = RectMiniHarita.Width - icPad * 2;
            float oranX = (fare.X - (RectMiniHarita.X + icPad)) / (float)haritaBoy;
            float oranY = (fare.Y - (RectMiniHarita.Y + 24)) / (float)haritaBoy;
            if (oranX < 0f || oranX > 1f || oranY < 0f || oranY > 1f) return true;

            float hedefGr = oranY * Sabitler.HARITA_SATIR;
            float hedefGc = oranX * Sabitler.HARITA_SUTUN;
            float tw = TEMEL_KARO_YARIM_GEN * Zoom;
            float th = TEMEL_KARO_YARIM_YUK * Zoom;

            PanX = -((hedefGc - hedefGr) * tw);
            PanY = -((hedefGc + hedefGr) * th);
            return true;
        }

        private float BinaYuksekligiGetir(Yapi y)
        {
            if (y is Gokdelen) return 72f + (y.Seviye - 1) * 10f;
            if (y is EkoApartman) return 38f + (y.Seviye - 1) * 6f;
            if (y is ItfaiyeMerkezi) return 34f;
            if (y is AskeriKomutanlik) return 28f + y.Seviye * 6f;
            if (y is PolisMerkezi) return 30f + (y.Seviye - 1) * 5f;
            if (y is SaglikVeEgitimMerkezi) return 34f + (y.Seviye - 1) * 6f;
            if (y is IsMerkezi) return 44f + (y.Seviye - 1) * 7f;
            if (y is Ticarethane) return 22f + (y.Seviye - 1) * 4f;
            if (y is SanayiAtolyesi) return 20f + (y.Seviye - 1) * 4f;
            if (y is SanayiTesisi) return 24f + y.Seviye * 5f;
            if (y is GeriDonusumMerkezi) return 20f + y.Seviye * 4f;
            if (y is SuPompasi) return 20f + y.Seviye * 4f;
            if (y is TrafoMerkezi) return 26f + (y.Seviye - 1) * 4f;
            if (y is PeyzajSusu) return 18f;
            if (y is RuzgarTurbini) return 46f + y.Seviye * 6f;
            if (y is MustakilEv) return 22f + (y.Seviye - 1) * 4f;
            if (y is AlisverisMerkezi) return 30f + (y.Seviye - 1) * 5f;
            return 8f;
        }

        // === ANA 3D SAHNE ÇİZİMİ ===

        private int SahneImzasiHesapla(SehirMotoru motor)
        {
            unchecked
            {
                int hash = 17;
                // Rotasyon, binaların görünen yüzlerini ve derinlik sıralamasını değiştirdiği için imzada tutulur.
                // PanX/PanY, Zoom, ekran boyutu ve fare/seçim vurguları imzaya dahil edilmez.
                hash = hash * 31 + (int)Math.Round(kameraAcisi * 1000.0);
                hash = hash * 31 + (int)motor.MevcutMevsim;
                hash = hash * 31 + (int)motor.MevcutHava;
                hash = hash * 31 + (int)motor.MevcutGunZamani;
                hash = hash * 31 + (int)OyunAyarlari.Grafik;
                hash = hash * 31 + motor.HaritaTohmu;
                hash = hash * 31 + motor.YukseklikImzasi;
                hash = hash * 31 + (motor.KuzeyDenizMi ? 1 : 0);
                hash = hash * 31 + (motor.GuneyDenizMi ? 2 : 0);
                hash = hash * 31 + (motor.BatiDenizMi ? 4 : 0);
                hash = hash * 31 + (motor.DoguDenizMi ? 8 : 0);

                int n = Sabitler.HARITA_SATIR;
                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++)
                    {
                        AraziTipi ar = motor.AraziTipiGetir(r, c);
                        Yapi b = motor.HaritaHucresiGetir(r, c);
                        hash = hash * 31 + (int)ar;
                        hash = hash * 31 + (int)motor.YolYonuGetir(r, c);
                        if (b != null && b.AnaHucreMi(r, c))
                        {
                            hash = hash * 31 + b.Kod.GetHashCode();
                            hash = hash * 31 + b.Seviye;
                            hash = hash * 31 + b.Dayaniklilik;
                            hash = hash * 31 + (b.InsaatHalindeMi ? 1 : 0);
                            hash = hash * 31 + (b.YanginVarMi ? 2 : 0);
                            if (b is PolisMerkezi || b is ItfaiyeMerkezi)
                            {
                                hash = hash * 31 + (motor.MerkezAraciGarajdaMi(b) ? 4 : 8);
                            }
                        }
                    }
                }
                return hash;
            }
        }

        private void StatikSahneKatmaniniCiz(Graphics sg, SehirMotoru motor, float kokX, float kokY, int gorunumW, int gorunumH, bool kirp)
        {
            int n = Sabitler.HARITA_SATIR;
            aktifCizimMevsimi = motor.MevcutMevsim;
            aktifCizimHavasi = motor.MevcutHava;
            AktifZeminFircalariniGuncelle(motor.MevcutMevsim, motor.MevcutHava, motor.MevcutGunZamani);
            AraziAgiVerileriniHazirla(motor);

            int havuzKey = ((int)motor.MevcutMevsim * 100) + ((int)motor.MevcutHava * 10) + (int)motor.MevcutGunZamani;
            if (araziHavuzAnahtar != havuzKey)
            {
                AraziHavuzuTemizle();
                araziHavuzAnahtar = havuzKey;
            }

            // 1) Oynanabilir bölgenin temel düz mevsimsel zemini (dış kara ile %100 aynı ton)
            AnaOyunZeminiCiz(sg, motor, n, kokX, kokY);

            float eskiZ = aktifZOfset;
            aktifZOfset = 0f;

            // 2) Tüm düz (koseYuk == 0) iç karoları hızlıca çiz (şehir, yollar, çayır yamaları, otlar)
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    float z00 = icKoseYuk[r, c];
                    float z01 = icKoseYuk[r, c + 1];
                    float z10 = icKoseYuk[r + 1, c];
                    float z11 = icKoseYuk[r + 1, c + 1];
                    if (z00 > 0.05f || z01 > 0.05f || z10 > 0.05f || z11 > 0.05f) continue;

                    if (kirp)
                    {
                        PointF merkez = IzometrikNokta(r + 0.5f, c + 0.5f, 0f, kokX, kokY);
                        if (!EkranIcindeMi(merkez, gorunumW, gorunumH)) continue;
                    }
                    ZeminKarosuCiz(sg, motor, r, c, r, c, 0, kokX, kokY);
                }
            }

            // 3) Hem dış sürekli Alp sıradağları hem yükseltili iç tepeler/dağları
            //    tek bir derinlik sıralı listede çiz (SIFIR dikiş, SIFIR karton basamak, %100 doğru örtüşme!)
            List<AraziUcgen> cizimUcgenleri = new List<AraziUcgen>(3200);
            float marjX = 240f * Zoom + 140f;
            float marjY = 260f * Zoom + 180f;

            if (disUcgenOnbellek != null)
            {
                for (int i = 0; i < disUcgenOnbellek.Count; i++)
                {
                    AraziUcgen u = disUcgenOnbellek[i];
                    if (kirp)
                    {
                        float mr = (u.R0 + u.R1 + u.R2) * 0.333333f;
                        float mc = (u.C0 + u.C1 + u.C2) * 0.333333f;
                        PointF sp = IzometrikNokta(mr, mc, u.OrtZ, kokX, kokY);
                        if (sp.X < -marjX || sp.X > gorunumW + marjX || sp.Y < -marjY || sp.Y > gorunumH + marjY)
                        {
                            continue;
                        }
                    }
                    u.Derinlik = IzometrikDerinlik(
                        (u.R0 + u.R1 + u.R2) * 0.333333f,
                        (u.C0 + u.C1 + u.C2) * 0.333333f,
                        n);
                    cizimUcgenleri.Add(u);
                }
            }

            int tohum = motor.HaritaTohmu;
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    float z00 = icKoseYuk[r, c];
                    float z01 = icKoseYuk[r, c + 1];
                    float z10 = icKoseYuk[r + 1, c];
                    float z11 = icKoseYuk[r + 1, c + 1];
                    if (z00 <= 0.05f && z01 <= 0.05f && z10 <= 0.05f && z11 <= 0.05f) continue;

                    if (kirp)
                    {
                        float ortZ = (z00 + z01 + z10 + z11) * 0.25f;
                        PointF sp = IzometrikNokta(r + 0.5f, c + 0.5f, ortZ, kokX, kokY);
                        if (sp.X < -marjX || sp.X > gorunumW + marjX || sp.Y < -marjY || sp.Y > gorunumH + marjY)
                        {
                            continue;
                        }
                    }

                    bool flip = (((r + c) & 1) == 1);
                    int bas = cizimUcgenleri.Count;
                    if (!flip)
                    {
                        AraziUcgenEkle(cizimUcgenleri, r, c, z00, r, c + 1f, z01, r + 1f, c + 1f, z11, n, tohum, true);
                        AraziUcgenEkle(cizimUcgenleri, r, c, z00, r + 1f, c + 1f, z11, r + 1f, c, z10, n, tohum, true);
                    }
                    else
                    {
                        AraziUcgenEkle(cizimUcgenleri, r, c, z00, r, c + 1f, z01, r + 1f, c, z10, n, tohum, true);
                        AraziUcgenEkle(cizimUcgenleri, r, c + 1f, z01, r + 1f, c + 1f, z11, r + 1f, c, z10, n, tohum, true);
                    }

                    for (int k = bas; k < cizimUcgenleri.Count; k++)
                    {
                        AraziUcgen u = cizimUcgenleri[k];
                        u.Derinlik = IzometrikDerinlik(
                            (u.R0 + u.R1 + u.R2) * 0.333333f,
                            (u.C0 + u.C1 + u.C2) * 0.333333f,
                            n);
                        cizimUcgenleri[k] = u;
                    }
                }
            }

            cizimUcgenleri.Sort((a, b) => a.Derinlik.CompareTo(b.Derinlik));

            bool karliMi = (motor.MevcutHava == HavaDurumu.Karli);
            for (int i = 0; i < cizimUcgenleri.Count; i++)
            {
                AraziUcgen u = cizimUcgenleri[i];
                kureUcgenBuf[0] = IzometrikNokta(u.R0, u.C0, u.Z0, kokX, kokY);
                kureUcgenBuf[1] = IzometrikNokta(u.R1, u.C1, u.Z1, kokX, kokY);
                kureUcgenBuf[2] = IzometrikNokta(u.R2, u.C2, u.Z2, kokX, kokY);

                Color renk = AraziUcgenRengiHesapla(u, motor.MevcutMevsim, motor.MevcutHava, motor.MevcutGunZamani);
                AraziUcgenCiz(sg, kureUcgenBuf, renk);

                // Dağ eteğindeki yumuşak eğimli üçgenlerde (treeline altında) doğal çam kümeleri!
                float egim = 1f - u.Nz;
                if (u.OrtZ >= 10f && u.OrtZ <= 68f && egim <= 0.33f && Zoom >= 0.30f)
                {
                    float mr = (u.R0 + u.R1 + u.R2) * 0.333333f;
                    float mc = (u.C0 + u.C1 + u.C2) * 0.333333f;
                    int h = ParselHash((int)Math.Floor(mr * 2f), (int)Math.Floor(mc * 2f), u.IcAraziMi ? 521 : 613);
                    int sans = u.IcAraziMi ? 38 : 28;
                    if ((h % 100) < sans)
                    {
                        float tz = u.OrtZ;
                        PointF tp = IzometrikNokta(mr, mc, tz, kokX, kokY);
                        if (!kirp || (tp.X >= -40 && tp.X <= gorunumW + 40 && tp.Y >= -60 && tp.Y <= gorunumH + 40))
                        {
                            float olcek = (u.IcAraziMi ? 0.72f : 0.85f) + (h % 32) / 100f;
                            aktifZOfset = tz;
                            DagCamiCiz(sg, kokX, kokY, mr, mc, olcek, karliMi);
                            aktifZOfset = 0f;
                        }
                    }
                }
            }

            aktifZOfset = eskiZ;
        }

        private void StatikSahneOnbelleginiGuncelle(SehirMotoru motor, int ekranW, int ekranH)
        {
            bool zoomAyni = Math.Abs(statikCacheOlcek - Zoom) < 0.001f;
            bool aciAyni = Math.Abs(statikCacheAci - kameraAcisi) < 0.0005f;
            bool boyutAyni = (statikCacheEkranW == ekranW && statikCacheEkranH == ekranH);
            bool panIcinde = (Math.Abs(PanX - statikCachePanX) <= CACHE_MARJIN &&
                              Math.Abs(PanY - statikCachePanY) <= CACHE_MARJIN);

            bool kaynakDegisti = !statikCacheGecerli || statikSahneCache == null ||
                !zoomAyni || !aciAyni || !boyutAyni || !panIcinde;

            if (kaynakDegisti)
            {
                chunkOnbellek.Sifirla();
            }

            bool tamYenileme;
            List<Point> kirliChunklar = chunkOnbellek.KirliChunklariBulVeGuncelle(motor, kameraAcisi, out tamYenileme);

            if (!kaynakDegisti && !tamYenileme && kirliChunklar.Count == 0)
            {
                return;
            }

            int cw = Math.Max(1, ekranW + CACHE_MARJIN * 2);
            int ch = Math.Max(1, ekranH + CACHE_MARJIN * 2);

            if (statikSahneCache == null || statikSahneCache.Width != cw || statikSahneCache.Height != ch)
            {
                if (statikSahneCache != null)
                {
                    statikSahneCache.Dispose();
                }
                statikSahneCache = new Bitmap(cw, ch, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                tamYenileme = true;
            }

            float aktifCachePanX = (tamYenileme || kaynakDegisti) ? PanX : statikCachePanX;
            float aktifCachePanY = (tamYenileme || kaynakDegisti) ? PanY : statikCachePanY;

            using (Graphics sg = Graphics.FromImage(statikSahneCache))
            {
                GrafikKalitesi gk = OyunAyarlari.Grafik;
                sg.SmoothingMode = (gk == GrafikKalitesi.Dusuk) ? SmoothingMode.HighSpeed : SmoothingMode.AntiAlias;
                sg.PixelOffsetMode = (gk == GrafikKalitesi.Yuksek) ? PixelOffsetMode.HighQuality : PixelOffsetMode.Default;
                sg.TextRenderingHint = (gk == GrafikKalitesi.Dusuk)
                    ? System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit
                    : System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                float cacheKokX = ekranW * 0.5f + aktifCachePanX + CACHE_MARJIN;
                float cacheKokY = ekranH * 0.5f + aktifCachePanY + CACHE_MARJIN;
                int n = Sabitler.HARITA_SATIR;

                // Yalnızca birkaç 16x16 chunk değiştiyse tüm ekranı değil sadece o chunk bölgelerini yeniden çiz!
                bool kismiYenileme = !tamYenileme && !kaynakDegisti && kirliChunklar.Count > 0 && kirliChunklar.Count <= 6;
                if (kismiYenileme)
                {
                    using (Region kirliBolge = new Region())
                    {
                        kirliBolge.MakeEmpty();
                        for (int i = 0; i < kirliChunklar.Count; i++)
                        {
                            Point chPt = kirliChunklar[i];
                            Rectangle alan = chunkOnbellek.ChunkEkranAlaniHesapla(
                                chPt.X, chPt.Y, cacheKokX, cacheKokY, Zoom, IzometrikNokta, 160);
                            alan.Intersect(new Rectangle(0, 0, cw, ch));
                            if (!alan.IsEmpty)
                            {
                                kirliBolge.Union(alan);
                            }
                        }

                        if (!kirliBolge.IsEmpty(sg))
                        {
                            sg.SetClip(kirliBolge, CombineMode.Replace);
                            if (motor.DenizKenarSayisi == 0)
                            {
                                KarasalArkaPlaniCiz(sg, cw, ch, motor.MevcutMevsim, motor.MevcutHava, motor.MevcutGunZamani);
                            }
                            else
                            {
                                OkyanusArkaPlaniCiz(sg, cw, ch, motor.MevcutHava, motor.MevcutGunZamani);
                            }
                            DisKaraSektorleriniCiz(sg, motor, n, cacheKokX, cacheKokY);
                            KiyiVeSinirCiz(sg, motor, n, cacheKokX, cacheKokY);
                            StatikSahneKatmaniniCiz(sg, motor, cacheKokX, cacheKokY, cw, ch, true);
                            sg.ResetClip();
                        }
                    }
                }
                else
                {
                    // Arka plan, dış kara/ağaçlar ve tüm 80x80 statik sahne tek önbellek karesine kırpılarak çizilir
                    if (motor.DenizKenarSayisi == 0)
                    {
                        KarasalArkaPlaniCiz(sg, cw, ch, motor.MevcutMevsim, motor.MevcutHava, motor.MevcutGunZamani);
                    }
                    else
                    {
                        OkyanusArkaPlaniCiz(sg, cw, ch, motor.MevcutHava, motor.MevcutGunZamani);
                    }
                    DisKaraSektorleriniCiz(sg, motor, n, cacheKokX, cacheKokY);
                    KiyiVeSinirCiz(sg, motor, n, cacheKokX, cacheKokY);
                    StatikSahneKatmaniniCiz(sg, motor, cacheKokX, cacheKokY, cw, ch, true);
                }
            }

            statikCacheOlcek = Zoom;
            statikCachePanX = aktifCachePanX;
            statikCachePanY = aktifCachePanY;
            statikCacheAci = kameraAcisi;
            statikCacheEkranW = ekranW;
            statikCacheEkranH = ekranH;
            statikCacheGecerli = true;
            zoomYenilemeBekliyor = false;
        }

        private void SecimVeHoverVurgulariniCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY,
            int seciliSatir, int seciliSutun, int fareSatir, int fareSutun, bool insaModuAktif, string aktifInsaTuru)
        {
            Yapi seciliYapi = (seciliSatir >= 0 && seciliSutun >= 0)
                ? motor.HaritaHucresiGetir(seciliSatir, seciliSutun)
                : null;

            bool alanGoster = seciliYapi != null && !seciliYapi.InsaatHalindeMi &&
                (seciliYapi is IGuvenlikSaglayici || seciliYapi is SehirParki);

            // İnşa modunda imleç çevresinde zarif yerel ızgara (türbin seçiliyse rüzgar yoğunluk haritası!)
            if (insaModuAktif && fareSatir >= 0 && fareSutun >= 0)
            {
                bool turbinModu = (aktifInsaTuru == "TURBIN");
                int yaricap = turbinModu ? 10 : 6;
                int rMin = Math.Max(0, fareSatir - yaricap);
                int rMax = Math.Min(n - 1, fareSatir + yaricap + 2);
                int cMin = Math.Max(0, fareSutun - yaricap);
                int cMax = Math.Min(n - 1, fareSutun + yaricap + 2);
                using (Pen hedefKalem = new Pen(Color.FromArgb(60, 255, 255, 255), 1f))
                using (Brush bVadi = new SolidBrush(Color.FromArgb(52, 245, 158, 11)))
                using (Brush bTepe = new SolidBrush(Color.FromArgb(72, 56, 189, 248)))
                using (Brush bSirt = new SolidBrush(Color.FromArgb(108, 14, 165, 233)))
                {
                    float eskiZ = aktifZOfset;
                    for (int dr = rMin; dr <= rMax; dr++)
                    {
                        for (int dc = cMin; dc <= cMax; dc++)
                        {
                            if (motor.HaritaHucresiGetir(dr, dc) != null) continue;
                            int yukHucre = motor.YukseklikGetir(dr, dc);
                            if (turbinModu ? (yukHucre >= 3) : (yukHucre >= 2)) continue;
                            AraziTipi arazi = motor.AraziTipiGetir(dr, dc);
                            if (arazi == AraziTipi.TekSeritliYol || arazi == AraziTipi.CiftSeritliYol) continue;
                            aktifZOfset = ZeminYukPx(yukHucre);
                            PointF[] karo = new PointF[]
                            {
                                IzometrikNokta(dr, dc, 0f, kokX, kokY),
                                IzometrikNokta(dr, dc + 1f, 0f, kokX, kokY),
                                IzometrikNokta(dr + 1f, dc + 1f, 0f, kokX, kokY),
                                IzometrikNokta(dr + 1f, dc, 0f, kokX, kokY)
                            };
                            if (turbinModu)
                            {
                                g.FillPolygon(yukHucre >= 2 ? bSirt : (yukHucre == 1 ? bTepe : bVadi), karo);
                            }
                            g.DrawPolygon(hedefKalem, karo);
                        }
                    }
                    aktifZOfset = eskiZ;
                }
            }

            if (alanGoster)
            {
                int yaricap = (seciliYapi is IGuvenlikSaglayici)
                    ? ((IGuvenlikSaglayici)seciliYapi).KorumaYaricapi
                    : seciliYapi.EtkiYaricapi;
                float mr = seciliYapi.Satir + seciliYapi.BoyutSatir * 0.5f;
                float mc = seciliYapi.Sutun + seciliYapi.BoyutSutun * 0.5f;

                int rMin = Math.Max(0, (int)Math.Floor(mr - yaricap - 1));
                int rMax = Math.Min(n - 1, (int)Math.Ceiling(mr + yaricap + 1));
                int cMin = Math.Max(0, (int)Math.Floor(mc - yaricap - 1));
                int cMax = Math.Min(n - 1, (int)Math.Ceiling(mc + yaricap + 1));

                Color alanRengi = (seciliYapi is ItfaiyeMerkezi)
                    ? Color.FromArgb(72, 239, 68, 68)
                    : ((seciliYapi is IGuvenlikSaglayici)
                        ? Color.FromArgb(78, 59, 130, 246)
                        : Color.FromArgb(78, 34, 197, 94));
                using (Brush ab = new SolidBrush(alanRengi))
                {
                    for (int dr = rMin; dr <= rMax; dr++)
                    {
                        for (int dc = cMin; dc <= cMax; dc++)
                        {
                            float mesafe = Math.Abs((dr + 0.5f) - mr) + Math.Abs((dc + 0.5f) - mc);
                            if (mesafe <= yaricap)
                            {
                                PointF[] karo = new PointF[]
                                {
                                    IzometrikNokta(dr, dc, 0f, kokX, kokY),
                                    IzometrikNokta(dr, dc + 1f, 0f, kokX, kokY),
                                    IzometrikNokta(dr + 1f, dc + 1f, 0f, kokX, kokY),
                                    IzometrikNokta(dr + 1f, dc, 0f, kokX, kokY)
                                };
                                g.FillPolygon(ab, karo);
                            }
                        }
                    }
                }
            }

            if (seciliSatir >= 0 && seciliSutun >= 0 && seciliSatir < n && seciliSutun < n)
            {
                float r0 = seciliYapi != null ? seciliYapi.Satir : seciliSatir;
                float c0 = seciliYapi != null ? seciliYapi.Sutun : seciliSutun;
                float r1 = r0 + (seciliYapi != null ? seciliYapi.BoyutSatir : 1);
                float c1 = c0 + (seciliYapi != null ? seciliYapi.BoyutSutun : 1);

                    float secZ = ZeminYukPx(motor.YukseklikGetir((int)r0, (int)c0));
                    float eskiSecZ = aktifZOfset;
                    aktifZOfset = secZ;
                    PointF[] karo = new PointF[]
                    {
                        IzometrikNokta(r0, c0, 0.2f, kokX, kokY),
                        IzometrikNokta(r0, c1, 0.2f, kokX, kokY),
                        IzometrikNokta(r1, c1, 0.2f, kokX, kokY),
                        IzometrikNokta(r1, c0, 0.2f, kokX, kokY)
                    };
                    using (Pen secimKalem = new Pen(Color.Gold, 2.8f))
                    {
                        g.DrawPolygon(secimKalem, karo);
                    }
                    aktifZOfset = eskiSecZ;

                if (seciliYapi != null && !seciliYapi.InsaatHalindeMi)
                {
                    float tepeZ = BinaEfektifYuksekligi(seciliYapi) + 12f;
                    PointF rozet = IzometrikNokta((r0 + r1) * 0.5f, (c0 + c1) * 0.5f, tepeZ, kokX, kokY);

                    int barW = Math.Max(28, (int)(40 * Zoom));
                    int barH = 5;
                    int bx = (int)rozet.X - barW / 2;
                    int by = (int)rozet.Y;

                    g.FillRectangle(Brushes.Black, bx - 1, by - 1, barW + 2, barH + 2);
                    Color canRenk = seciliYapi.Dayaniklilik > 60 ? Color.LimeGreen : (seciliYapi.Dayaniklilik > 30 ? Color.Orange : Color.Red);
                    using (Brush cb = new SolidBrush(canRenk))
                    {
                        g.FillRectangle(cb, bx, by, (int)(barW * (seciliYapi.Dayaniklilik / 100.0)), barH);
                    }

                    if (Zoom >= 0.55f)
                    {
                        using (Font f = new Font("Segoe UI", 8F, FontStyle.Bold))
                        using (Brush arka = new SolidBrush(Color.FromArgb(205, 15, 23, 42)))
                        {
                            string etiket = string.Format("{0} ({1} · Sv.{2})", seciliYapi.KisaEtiket, seciliYapi.BoyutMetni, seciliYapi.Seviye);
                            SizeF boy = g.MeasureString(etiket, f);
                            RectangleF kutu = new RectangleF(rozet.X - boy.Width / 2 - 4, by - boy.Height - 4, boy.Width + 8, boy.Height + 2);
                            g.FillRectangle(arka, kutu);
                            g.DrawString(etiket, f, Brushes.Gold, kutu.X + 4, kutu.Y + 1);
                        }
                    }
                }
            }

            // İmleç altında seçili binanın GERÇEK çoklu-kare (1x1, 2x1, 2x2, 3x2, 3x3) önizlemesi!
            if (!parselOnizlemeAktif && fareSatir >= 0 && fareSutun >= 0 && fareSatir < n && fareSutun < n)
            {
                if (insaModuAktif && !string.IsNullOrEmpty(aktifInsaTuru))
                {
                    int bR = 1;
                    int bC = 1;
                    bool yolVeyaSil = (aktifInsaTuru == "YOL_TEK" || aktifInsaTuru == "YOL_CIFT" || aktifInsaTuru == "SIL" || aktifInsaTuru == "BORU");
                    if (!yolVeyaSil)
                    {
                        Yapi.TurBoyutuGetir(aktifInsaTuru, out bR, out bC);
                    }

                    bool uygun;
                    if (aktifInsaTuru == "SIL")
                    {
                        Yapi sBina = motor.HaritaHucresiGetir(fareSatir, fareSutun);
                        uygun = (sBina != null || motor.YolVarMi(fareSatir, fareSutun));
                        if (sBina != null)
                        {
                            fareSatir = sBina.Satir;
                            fareSutun = sBina.Sutun;
                            bR = sBina.BoyutSatir;
                            bC = sBina.BoyutSutun;
                        }
                    }
                    else if (aktifInsaTuru == "BORU")
                    {
                        uygun = true;
                        fareSutun = Math.Max(0, fareSutun - 1);
                        bR = 1;
                        bC = Math.Min(3, n - fareSutun);
                    }
                    else if (aktifInsaTuru == "YOL_TEK" || aktifInsaTuru == "YOL_CIFT")
                    {
                        uygun = (motor.HaritaHucresiGetir(fareSatir, fareSutun) == null && !motor.DagVarMi(fareSatir, fareSutun));
                    }
                    else if (aktifInsaTuru == "TURBIN")
                    {
                        uygun = motor.AlanInsaIcinUygunMu(fareSatir, fareSutun, 1, 1, true);
                    }
                    else
                    {
                        uygun = motor.AlanInsaIcinUygunMu(fareSatir, fareSutun, bR, bC);
                    }

                    Color dolguRenk = (aktifInsaTuru == "SIL")
                        ? (uygun ? Color.FromArgb(115, 239, 68, 68) : Color.FromArgb(45, 148, 163, 184))
                        : (aktifInsaTuru == "BORU"
                            ? Color.FromArgb(95, 14, 165, 233)
                            : (uygun ? Color.FromArgb(95, 34, 197, 94) : Color.FromArgb(115, 239, 68, 68)));
                    Color kenarRenk = (aktifInsaTuru == "SIL")
                        ? (uygun ? Color.FromArgb(248, 113, 113) : Color.FromArgb(148, 163, 184))
                        : (aktifInsaTuru == "BORU"
                            ? Color.FromArgb(56, 189, 248)
                            : (uygun ? Color.FromArgb(74, 222, 128) : Color.FromArgb(248, 113, 113)));

                    float eskiHoverZ = aktifZOfset;
                    aktifZOfset = 0f;

                    // Çoklu-kare içindeki her alt kareyi boya (sürekli arazi köşelerine birebir yapışır!)
                    int tabanYuk = motor.YukseklikGetir(fareSatir, fareSutun);
                    for (int dr = 0; dr < bR; dr++)
                    {
                        for (int dc = 0; dc < bC; dc++)
                        {
                            int rr = fareSatir + dr;
                            int cc = fareSutun + dc;
                            PointF[] altKaro = new PointF[]
                            {
                                IzometrikNokta(rr, cc, SurekliYukseklikGetir(rr, cc) + 0.4f, kokX, kokY),
                                IzometrikNokta(rr, cc + 1f, SurekliYukseklikGetir(rr, cc + 1f) + 0.4f, kokX, kokY),
                                IzometrikNokta(rr + 1f, cc + 1f, SurekliYukseklikGetir(rr + 1f, cc + 1f) + 0.4f, kokX, kokY),
                                IzometrikNokta(rr + 1f, cc, SurekliYukseklikGetir(rr + 1f, cc) + 0.4f, kokX, kokY)
                            };
                            bool dagEngeli = (aktifInsaTuru == "TURBIN")
                                ? (motor.YukseklikGetir(rr, cc) >= 3)
                                : motor.DagVarMi(rr, cc);
                            bool kotFarki = (!yolVeyaSil && motor.YukseklikGetir(rr, cc) != tabanYuk);
                            bool hucreDolu = (aktifInsaTuru != "SIL" && aktifInsaTuru != "BORU") && (rr < 0 || rr >= n || cc < 0 || cc >= n || dagEngeli || kotFarki || motor.HaritaHucresiGetir(rr, cc) != null || (!yolVeyaSil && motor.YolVarMi(rr, cc)));
                            using (Brush fb = new SolidBrush(hucreDolu ? Color.FromArgb(145, 239, 68, 68) : dolguRenk))
                            using (Pen icP = new Pen(Color.FromArgb(130, 255, 255, 255), 1f))
                            {
                                g.FillPolygon(fb, altKaro);
                                g.DrawPolygon(icP, altKaro);
                            }
                        }
                    }

                    // Dış ana çerçeve
                    PointF[] disCerceve = new PointF[]
                    {
                        IzometrikNokta(fareSatir, fareSutun, SurekliYukseklikGetir(fareSatir, fareSutun) + 0.5f, kokX, kokY),
                        IzometrikNokta(fareSatir, fareSutun + bC, SurekliYukseklikGetir(fareSatir, fareSutun + bC) + 0.5f, kokX, kokY),
                        IzometrikNokta(fareSatir + bR, fareSutun + bC, SurekliYukseklikGetir(fareSatir + bR, fareSutun + bC) + 0.5f, kokX, kokY),
                        IzometrikNokta(fareSatir + bR, fareSutun, SurekliYukseklikGetir(fareSatir + bR, fareSutun) + 0.5f, kokX, kokY)
                    };
                    using (Pen disP = new Pen(kenarRenk, 2.4f))
                    {
                        g.DrawPolygon(disP, disCerceve);
                    }

                    // Çoklu-kare boyut etiketi, türbin rüzgar verimi veya dağ engel uyarısı
                    if (!yolVeyaSil || (!uygun && motor.DagVarMi(fareSatir, fareSutun)))
                    {
                        float ortaZ = SurekliYukseklikGetir(fareSatir + bR * 0.5f, fareSutun + bC * 0.5f);
                        PointF orta = IzometrikNokta(fareSatir + bR * 0.5f, fareSutun + bC * 0.5f, ortaZ + 8f, kokX, kokY);
                        string boyutYazi;
                        if (aktifInsaTuru == "TURBIN")
                        {
                            if (!uygun && motor.YukseklikGetir(fareSatir, fareSutun) >= 3)
                                boyutYazi = "ZİRVE — İNŞA YOK";
                            else
                                boyutYazi = string.Format("RÜZGAR %{0} (+{1:0} kW)",
                                    motor.RuzgarYuzdeGetir(fareSatir, fareSutun),
                                    motor.TurbinElektrikUretimiTahmini(fareSatir, fareSutun, 1));
                        }
                        else if (!uygun && motor.DagVarMi(fareSatir, fareSutun))
                        {
                            boyutYazi = "DAĞ — İNŞA YOK";
                        }
                        else
                        {
                            boyutYazi = string.Format("{0}×{1}", bR, bC);
                        }
                        using (Font bf = new Font("Segoe UI", 8.5F, FontStyle.Bold))
                        using (Brush arka = new SolidBrush(Color.FromArgb(205, 15, 23, 42)))
                        using (Brush yf = new SolidBrush(kenarRenk))
                        {
                            SizeF sz = g.MeasureString(boyutYazi, bf);
                            RectangleF rKutu = new RectangleF(orta.X - sz.Width / 2 - 5, orta.Y - sz.Height - 4, sz.Width + 10, sz.Height + 2);
                            g.FillRectangle(arka, rKutu);
                            g.DrawString(boyutYazi, bf, yf, rKutu.X + 5, rKutu.Y + 1);
                        }
                    }
                    aktifZOfset = eskiHoverZ;
                }
                else if (seciliSatir != fareSatir || seciliSutun != fareSutun)
                {
                    Yapi bina = motor.HaritaHucresiGetir(fareSatir, fareSutun);
                    float r0 = bina != null ? bina.Satir : fareSatir;
                    float c0 = bina != null ? bina.Sutun : fareSutun;
                    float r1 = r0 + (bina != null ? bina.BoyutSatir : 1);
                    float c1 = c0 + (bina != null ? bina.BoyutSutun : 1);

                    float eskiFZ = aktifZOfset;
                    aktifZOfset = ZeminYukPx(motor.YukseklikGetir((int)r0, (int)c0));
                    PointF[] karo = new PointF[]
                    {
                        IzometrikNokta(r0, c0, 0.2f, kokX, kokY),
                        IzometrikNokta(r0, c1, 0.2f, kokX, kokY),
                        IzometrikNokta(r1, c1, 0.2f, kokX, kokY),
                        IzometrikNokta(r1, c0, 0.2f, kokX, kokY)
                    };
                    using (Pen fareKalem = new Pen(Color.FromArgb(215, 255, 255, 255), 1.8f))
                    {
                        g.DrawPolygon(fareKalem, karo);
                    }
                    aktifZOfset = eskiFZ;
                }
            }
        }

        public void SahneyiCiz(Graphics g, int w, int h, SehirMotoru motor,
            int seciliSatir, int seciliSutun, int fareSatir, int fareSutun, bool insaModuAktif, string aktifInsaTuru = null)
        {
            KamerayiSinirla();
            GrafikKalitesi gk = OyunAyarlari.Grafik;
            g.SmoothingMode = (gk == GrafikKalitesi.Dusuk) ? SmoothingMode.HighSpeed : SmoothingMode.AntiAlias;
            g.PixelOffsetMode = (gk == GrafikKalitesi.Yuksek) ? PixelOffsetMode.HighQuality : PixelOffsetMode.Default;
            g.TextRenderingHint = (gk == GrafikKalitesi.Dusuk)
                ? System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit
                : System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            aktifGunZamani = motor.MevcutGunZamani;

            float kokX = w * 0.5f + PanX;
            float kokY = h * 0.5f + PanY;
            int n = Sabitler.HARITA_SATIR;

            // 1) Statik sahne (arka plan + dış kara/ağaçlar + 56x56 zemin/ağaç/binalar):
            //    - Zoom sırasında: mevcut önbelleği <2ms'de ölçekle (60+ FPS, SIFIR kasma!)
            //    - Sabitken / zoom bittikten 0.16s sonra: 1:1 keskin vektör önbelleği bas
            //    - Kamera dönerken: doğrudan ekrana kırpmalı vektörel çiz
            bool kameraHareketli = KameraDonuyorMu || Math.Abs(hedefKameraAcisi - kameraAcisi) > 0.0008f;
            if (!kameraHareketli)
            {
                bool zoomFarkli = statikCacheGecerli && statikSahneCache != null &&
                    Math.Abs(statikCacheOlcek - Zoom) >= 0.001f;
                bool aciAyni = statikCacheGecerli && Math.Abs(statikCacheAci - kameraAcisi) < 0.0005f;
                bool boyutAyni = statikCacheGecerli && statikCacheEkranW == w && statikCacheEkranH == h;
                bool zoomDebounceBekliyor = zoomFarkli && aciAyni && boyutAyni &&
                    zoomYenilemeBekliyor && ((zoomSaat.Elapsed.TotalSeconds - zoomSonHareketSn) < ZOOM_DEBOUNCE_SN) &&
                    (chunkOnbellek.GlobalImzaHesapla(motor, kameraAcisi) == chunkOnbellek.GlobalImzaHesapla(motor, statikCacheAci));

                if (zoomDebounceBekliyor)
                {
                    float oran = Zoom / statikCacheOlcek;
                    float cacheCenterX = statikCacheEkranW * 0.5f + statikCachePanX + CACHE_MARJIN;
                    float cacheCenterY = statikCacheEkranH * 0.5f + statikCachePanY + CACHE_MARJIN + n * TEMEL_KARO_YARIM_YUK * statikCacheOlcek;
                    float curCenterX = w * 0.5f + PanX;
                    float curCenterY = h * 0.5f + PanY + n * TEMEL_KARO_YARIM_YUK * Zoom;

                    float dstW = statikSahneCache.Width * oran;
                    float dstH = statikSahneCache.Height * oran;
                    float dstX = curCenterX - cacheCenterX * oran;
                    float dstY = curCenterY - cacheCenterY * oran;

                    // Arka planı sadece ölçeklenmiş önbellek ekranın bir kenarını açık bırakırsa doldur
                    if (dstX > 0f || dstY > 0f || dstX + dstW < w || dstY + dstH < h)
                    {
                        if (motor.DenizKenarSayisi == 0)
                            KarasalArkaPlaniCiz(g, w, h, motor.MevcutMevsim, motor.MevcutHava, motor.MevcutGunZamani);
                        else
                            OkyanusArkaPlaniCiz(g, w, h, motor.MevcutHava, motor.MevcutGunZamani);
                    }

                    InterpolationMode eskiMod = g.InterpolationMode;
                    g.InterpolationMode = InterpolationMode.Bilinear;
                    g.DrawImage(statikSahneCache, dstX, dstY, dstW, dstH);
                    g.InterpolationMode = eskiMod;
                }
                else
                {
                    StatikSahneOnbelleginiGuncelle(motor, w, h);
                    if (statikSahneCache != null)
                    {
                        int hedefX = (int)Math.Round((PanX - statikCachePanX) - CACHE_MARJIN);
                        int hedefY = (int)Math.Round((PanY - statikCachePanY) - CACHE_MARJIN);
                        g.DrawImageUnscaled(statikSahneCache, hedefX, hedefY);
                    }
                }
            }
            else
            {
                if (motor.DenizKenarSayisi == 0)
                {
                    KarasalArkaPlaniCiz(g, w, h, motor.MevcutMevsim, motor.MevcutHava, motor.MevcutGunZamani);
                }
                else
                {
                    OkyanusArkaPlaniCiz(g, w, h, motor.MevcutHava, motor.MevcutGunZamani);
                }
                DisKaraSektorleriniCiz(g, motor, n, kokX, kokY);
                KiyiVeSinirCiz(g, motor, n, kokX, kokY);
                StatikSahneKatmaniniCiz(g, motor, kokX, kokY, w, h, true);
            }

            // 3b) İnce oyun alanı sınırı (sadece kara kenarlarında zarif sınır çizgisi)
            OyunSiniriCiz(g, motor, n, kokX, kokY);

            // 4) Dinamik seçim, yetki/etki alanı ve fare hover çoklu-kare önizlemesi
            SecimVeHoverVurgulariniCiz(g, motor, n, kokX, kokY, seciliSatir, seciliSutun, fareSatir, fareSutun, insaModuAktif, aktifInsaTuru);

            // 4b) Yer altı su boru hattı silüeti — YALNIZCA boru veya su pompası inşa modu aktifken görünür!
            if (insaModuAktif && (aktifInsaTuru == "BORU" || aktifInsaTuru == "SU_POMPASI"))
            {
                BoruHattiSiluetCiz(g, motor, n, kokX, kokY, w, h);
            }

            // 4c) Boş R/C/I bölgeleme parselleri (bina kurulana kadar renkli görünür)
            if (motor.Bolgeleme != null)
            {
                BolgeParselleriniCiz(g, w, h, motor, n, kokX, kokY);
            }

            // 4c-2) Sağ tık basılı sürükleme sırasında aktif dikdörtgen parsel önizlemesi
            if (parselOnizlemeAktif)
            {
                ParselSuruklemeOnizlemeCiz(g, n, kokX, kokY);
            }

            // 4d) Veri katmanı (Su / Kirlilik / Arazi Değeri / Trafik / Güvenlik ısı haritası)
            if (AktifVeriKatmani != VeriKatmani.Yok)
            {
                overlayRenderer.Ciz(g, w, h, motor, AktifVeriKatmani, kokX, kokY, Zoom,
                    IzometrikNokta, (r, c) => SurekliYukseklikGetir(r + 0.5f, c + 0.5f));
            }

            // 5) Yelkenli tekne salınımı (yalnızca deniz olan kenarlarda!)
            YelkenliTekneleriCiz(g, motor, n, kokX, kokY);

            // 6) TÜM 3D NESNELER (binalar + şantiyeler + ağaç/çalılar + sivil/polis/itfaiye araçları + sokak lambaları)
            //    TEK BİR DERİNLİK LİSTESİNDE arkadan öne (painter's algorithm) sıralanarak çizilir!
            Tum3DNesneleriSiraliCiz(g, motor, n, kokX, kokY, w, h, seciliSatir, seciliSutun);

            // 7) Gece/Akşam atmosferi ve hava katmanı
            if (motor.MevcutGunZamani != GunZamani.Gunduz)
            {
                GeceAksamAtmosferiCiz(g, w, h, motor.MevcutGunZamani);
            }

            HavaAtmosferiCiz(g, w, h, motor.MevcutHava);
            HaritaHudKatmaniCiz(g, w, h, motor, seciliSatir, seciliSutun);
        }

        // =========================================================================
        // 3D ARAÇ PROTOTİPLERİ (GÖRSEL 5 + İTFAİYE KAMYONU) VE GÖREV ARAÇLARI
        // =========================================================================

        /// <summary>
        /// Görsel 5'teki 3D izometrik araç prototiplerini (Polis, İtfaiye, Sarı Otobüs, Ambulans,
        /// Yeşil Kasalı Kamyonet ve Yeşil/Bordo/Mavi Otomobiller) tekerlekli ve cam kabinli olarak çizer.
        /// </summary>
        private void PrototipAracCiz(Graphics g, float kokX, float kokY, float gr, float gc,
            string aracTipi, bool gcYonundeMi, float aciRadyan = 0f, int dirR = 0, int dirC = 0)
        {
            Color blenderRenk;
            if (BlenderArabaRengiGetir(aracTipi, out blenderRenk))
            {
                Bitmap sprite = BlenderArabaModeli.SpriteGetirAci(blenderRenk, aciRadyan);
                PointF p = IzometrikNokta(gr, gc, 0f, kokX, kokY);
                float aracOlcek = Zoom * 0.72f;
                float dw = BlenderArabaModeli.TEMEL_SPRITE_GEN * aracOlcek;
                float dh = BlenderArabaModeli.TEMEL_SPRITE_YUK * aracOlcek;
                float dx = p.X - BlenderArabaModeli.TEMEL_PIVOT_X * aracOlcek;
                float dy = p.Y - BlenderArabaModeli.TEMEL_PIVOT_Y * aracOlcek;

                InterpolationMode eskiMod = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(sprite, dx, dy, dw, dh);
                g.InterpolationMode = eskiMod;
                return;
            }

            // Araç uzunluğu ve genişliği hareket yönüne göre ayarlanır
            float boy = 0.38f;
            float en = 0.22f;
            if (aracTipi == "OTOBUS" || aracTipi == "ITFAIYE" || aracTipi == "KAMYONET")
            {
                boy = 0.48f;
                en = 0.24f;
            }

            float dr = gcYonundeMi ? en : boy;
            float dc = gcYonundeMi ? boy : en;
            float r0 = gr - dr * 0.5f;
            float r1 = gr + dr * 0.5f;
            float c0 = gc - dc * 0.5f;
            float c1 = gc + dc * 0.5f;

            // Zemin gölgesi ve tekerlek noktaları
            AracTekerlekleriCiz(g, kokX, kokY, r0, c0, r1, c1);

            if (aracTipi == "POLIS")
            {
                // Siyah-Beyaz Polis Sedanı (Ön/Arka siyah, orta kapı ve tavan beyaz + çakar lamba)
                IzometrikKutuCiz(g, kokX, kokY, r0, c0, r1, c1, 1.0f, 4.2f,
                    Color.FromArgb(30, 41, 59), Color.FromArgb(24, 32, 46), Color.FromArgb(15, 23, 36));

                // Orta beyaz gövde ve tavan kabini
                float kr0 = r0 + dr * 0.24f, kr1 = r1 - dr * 0.24f;
                float kc0 = c0 + dc * 0.24f, kc1 = c1 - dc * 0.24f;
                IzometrikKutuCiz(g, kokX, kokY,
                    gcYonundeMi ? r0 : kr0, gcYonundeMi ? kc0 : c0,
                    gcYonundeMi ? r1 : kr1, gcYonundeMi ? kc1 : c1,
                    1.1f, 4.4f,
                    Color.FromArgb(248, 250, 252), Color.FromArgb(241, 245, 249), Color.FromArgb(203, 213, 225));

                // Üst camlı polis kabini
                IzometrikKutuCiz(g, kokX, kokY, r0 + dr * 0.18f, c0 + dc * 0.22f, r1 - dr * 0.18f, c1 - dc * 0.22f, 4.3f, 7.2f,
                    Color.FromArgb(248, 250, 252), Color.FromArgb(125, 198, 232), Color.FromArgb(88, 162, 198));

                // Kırmızı-Mavi Tepe Çakar Lambası
                Color cakar = ((AnimasyonAdimi / 2) % 2 == 0) ? Color.FromArgb(239, 68, 68) : Color.FromArgb(59, 130, 246);
                IzometrikKutuCiz(g, kokX, kokY, gr - 0.04f, gc - 0.04f, gr + 0.04f, gc + 0.04f, 7.2f, 8.3f,
                    cakar, cakar, cakar);
            }
            else if (aracTipi == "ITFAIYE")
            {
                // Kırmızı-Beyaz İtfaiye Kamyonu + Üst Sarı Merdiven + Çakar
                IzometrikKutuCiz(g, kokX, kokY, r0, c0, r1, c1, 1.2f, 7.6f,
                    Color.FromArgb(220, 38, 38), Color.FromArgb(202, 34, 34), Color.FromArgb(165, 26, 26));

                // Ön beyaz tavan/cam şeridi
                IzometrikKutuCiz(g, kokX, kokY, r0 + 0.02f, c0 + 0.02f,
                    gcYonundeMi ? r1 - 0.02f : r0 + dr * 0.36f,
                    gcYonundeMi ? c0 + dc * 0.36f : c1 - 0.02f,
                    4.5f, 8.0f,
                    Color.FromArgb(248, 250, 252), Color.FromArgb(148, 214, 242), Color.FromArgb(115, 182, 212));

                // Üst yangın merdiveni (sarı/bej)
                IzometrikKutuCiz(g, kokX, kokY, r0 + dr * 0.25f, c0 + dc * 0.25f, r1 - dr * 0.25f, c1 - dc * 0.15f, 7.6f, 8.8f,
                    Color.FromArgb(253, 224, 71), Color.FromArgb(234, 179, 8), Color.FromArgb(202, 138, 4));

                // Acil çakar lamba
                Color cakar = ((AnimasyonAdimi / 2) % 2 == 0) ? Color.FromArgb(251, 146, 60) : Color.FromArgb(239, 68, 68);
                IzometrikKutuCiz(g, kokX, kokY, gr - 0.05f, gc - 0.05f, gr + 0.05f, gc + 0.05f, 8.2f, 9.5f,
                    cakar, cakar, cakar);
            }
            else if (aracTipi == "OTOBUS")
            {
                // Görsel 5: Uzun Sarı Şehir Otobüsü
                IzometrikKutuCiz(g, kokX, kokY, r0, c0, r1, c1, 1.1f, 4.4f,
                    Color.FromArgb(245, 178, 24), Color.FromArgb(230, 158, 16), Color.FromArgb(196, 130, 10));
                // Koyu cam şeridi
                IzometrikKutuCiz(g, kokX, kokY, r0 + 0.01f, c0 + 0.01f, r1 - 0.01f, c1 - 0.01f, 4.4f, 6.8f,
                    Color.FromArgb(245, 178, 24), Color.FromArgb(110, 135, 152), Color.FromArgb(82, 104, 120));
                // Sarı tavan kapağı
                IzometrikKutuCiz(g, kokX, kokY, r0 + 0.02f, c0 + 0.02f, r1 - 0.02f, c1 - 0.02f, 6.8f, 7.8f,
                    Color.FromArgb(250, 194, 38), Color.FromArgb(230, 158, 16), Color.FromArgb(196, 130, 10));
            }
            else if (aracTipi == "AMBULANS")
            {
                // Görsel 5: Beyaz Kutu Kasalı Ambulans
                IzometrikKutuCiz(g, kokX, kokY, r0, c0, r1, c1, 1.1f, 7.4f,
                    Color.FromArgb(248, 250, 252), Color.FromArgb(236, 242, 248), Color.FromArgb(203, 213, 225));
                // Kırmızı yan şerit
                IzometrikKutuCiz(g, kokX, kokY, r0 - 0.005f, c0 + 0.02f, r1 + 0.005f, c1 - 0.02f, 3.0f, 4.0f,
                    Color.FromArgb(239, 68, 68), Color.FromArgb(220, 38, 38), Color.FromArgb(185, 28, 28));
            }
            else if (aracTipi == "KAMYONET")
            {
                // Görsel 5: Beyaz Kabinli + Yeşil Yüksek Kasalı Kamyonet
                float kabinR1 = gcYonundeMi ? r1 : (r0 + dr * 0.34f);
                float kabinC1 = gcYonundeMi ? (c0 + dc * 0.34f) : c1;
                IzometrikKutuCiz(g, kokX, kokY, r0, c0, kabinR1, kabinC1, 1.1f, 5.8f,
                    Color.FromArgb(248, 250, 252), Color.FromArgb(226, 232, 240), Color.FromArgb(194, 204, 216));

                float kasaR0 = gcYonundeMi ? r0 : kabinR1;
                float kasaC0 = gcYonundeMi ? kabinC1 : c0;
                IzometrikKutuCiz(g, kokX, kokY, kasaR0, kasaC0, r1, c1, 1.2f, 8.2f,
                    Color.FromArgb(124, 206, 68), Color.FromArgb(98, 178, 48), Color.FromArgb(74, 144, 34));
            }
            else
            {
                // Görsel 5: Sivil Otomobiller (Yeşil, Bordo, Mavi Sedan/Hatchback)
                Color ust, sol, sag;
                if (aracTipi == "OTO_YESIL")
                {
                    ust = Color.FromArgb(84, 212, 48); sol = Color.FromArgb(62, 182, 32); sag = Color.FromArgb(44, 146, 22);
                }
                else if (aracTipi == "OTO_BORDO")
                {
                    ust = Color.FromArgb(194, 38, 78); sol = Color.FromArgb(166, 28, 64); sag = Color.FromArgb(132, 20, 48);
                }
                else
                {
                    ust = Color.FromArgb(36, 158, 224); sol = Color.FromArgb(24, 132, 194); sag = Color.FromArgb(16, 102, 156);
                }

                // Alt şasi
                IzometrikKutuCiz(g, kokX, kokY, r0, c0, r1, c1, 1.0f, 3.8f, ust, sol, sag);
                // Üst camlı tavan kabini
                IzometrikKutuCiz(g, kokX, kokY, r0 + dr * 0.16f, c0 + dc * 0.20f, r1 - dr * 0.16f, c1 - dc * 0.20f, 3.8f, 6.4f,
                    ust, Color.FromArgb(128, 168, 192), Color.FromArgb(96, 132, 156));
            }
        }

        private static bool BlenderArabaRengiGetir(string aracTipi, out Color renk)
        {
            switch (aracTipi)
            {
                case "OTO_MAVI":    renk = Color.FromArgb(62, 92, 128);  return true; // Çelik lacivert
                case "OTO_KIRMIZI": renk = Color.FromArgb(146, 56, 58);  return true; // Mat bordo-kırmızı
                case "OTO_YESIL":   renk = Color.FromArgb(64, 106, 78);  return true; // Koyu orman yeşili
                case "OTO_SARI":    renk = Color.FromArgb(196, 162, 68); return true; // Yumuşak taksi sarısı
                case "OTO_BEYAZ":   renk = Color.FromArgb(196, 200, 204); return true; // Kırık beyaz / gümüş
                case "OTO_TURUNCU": renk = Color.FromArgb(162, 94, 58);  return true; // Mat bakır/kiremit
                case "OTO_MOR":     renk = Color.FromArgb(78, 82, 92);   return true; // Koyu antrasit/füme
                case "OTO_BORDO":   renk = Color.FromArgb(112, 48, 56);  return true; // Koyu şarap/kestane
                default:            renk = Color.Empty; return false;
            }
        }

        private float EkranYonuRadyanHesapla(int dirR, int dirC)
        {
            float bX = dirC - dirR;
            float bY = dirC + dirR;
            float rotX = bX * camCos - bY * camSin;
            float rotY = bX * camSin + bY * camCos;
            float effC = (rotY + rotX) * 0.5f;
            float effR = (rotY - rotX) * 0.5f;
            return (float)Math.Atan2(effR, effC);
        }

        private void AracTekerlekleriCiz(Graphics g, float kokX, float kokY, float r0, float c0, float r1, float c1)
        {
            if (Zoom < 0.50f) return;
            float tr = Math.Max(2f, 2.8f * Zoom);
            PointF t1 = IzometrikNokta(r1, c0 + (c1 - c0) * 0.24f, 1.0f, kokX, kokY);
            PointF t2 = IzometrikNokta(r1, c0 + (c1 - c0) * 0.76f, 1.0f, kokX, kokY);
            PointF t3 = IzometrikNokta(r0 + (r1 - r0) * 0.24f, c1, 1.0f, kokX, kokY);
            PointF t4 = IzometrikNokta(r0 + (r1 - r0) * 0.76f, c1, 1.0f, kokX, kokY);

            g.FillEllipse(Brushes.Black, t1.X - tr, t1.Y - tr, tr * 2, tr * 2);
            g.FillEllipse(Brushes.Black, t2.X - tr, t2.Y - tr, tr * 2, tr * 2);
            g.FillEllipse(Brushes.Black, t3.X - tr, t3.Y - tr, tr * 2, tr * 2);
            g.FillEllipse(Brushes.Black, t4.X - tr, t4.Y - tr, tr * 2, tr * 2);
        }

        private static bool CikmazSokakMi(SehirMotoru motor, int kaynakR, int kaynakC, int hedefR, int hedefC)
        {
            int[] drs = new int[] { -1, 0, 1, 0 };
            int[] dcs = new int[] { 0, 1, 0, -1 };
            for (int d = 0; d < 4; d++)
            {
                int nnr = hedefR + drs[d];
                int nnc = hedefC + dcs[d];
                if (nnr == kaynakR && nnc == kaynakC) continue;
                if (motor.YolGecisiUygunMu(hedefR, hedefC, nnr, nnc))
                {
                    return false; // En az 1 çıkış var -> çıkmaz değil
                }
            }
            return true;
        }

        private bool OndeYakinAracVarMi(SivilArac arac, SehirMotoru motor)
        {
            int dirR = arac.HedefSatir - arac.Satir;
            int dirC = arac.HedefSutun - arac.Sutun;
            if (dirR == 0 && dirC == 0) return false;

            float kendiR = arac.Satir + dirR * arac.Ilerleme + 0.5f;
            float kendiC = arac.Sutun + dirC * arac.Ilerleme + 0.5f;
            AraziTipi kendiZemin = motor.AraziTipiGetir(arac.Satir, arac.Sutun);
            if (kendiZemin == AraziTipi.CiftSeritliYol)
            {
                kendiR += dirC * 0.21f;
                kendiC += (-dirR) * 0.21f;
            }

            int kendiIndeks = sivilAraclar.IndexOf(arac);

            for (int j = 0; j < sivilAraclar.Count; j++)
            {
                SivilArac diger = sivilAraclar[j];
                if (ReferenceEquals(diger, arac)) continue;

                int oDirR = diger.HedefSatir - diger.Satir;
                int oDirC = diger.HedefSutun - diger.Sutun;
                float digerR = diger.Satir + oDirR * diger.Ilerleme + 0.5f;
                float digerC = diger.Sutun + oDirC * diger.Ilerleme + 0.5f;
                AraziTipi digerZemin = motor.AraziTipiGetir(diger.Satir, diger.Sutun);
                if (digerZemin == AraziTipi.CiftSeritliYol && (oDirR != 0 || oDirC != 0))
                {
                    digerR += oDirC * 0.21f;
                    digerC += (-oDirR) * 0.21f;
                }

                // 1) Aynı yönde ve aynı şeritte önümüzde yakın başka bir araç varsa bekle
                float vr = digerR - kendiR;
                float vc = digerC - kendiC;
                float ileriMesafe = vr * dirR + vc * dirC;
                float yanalMesafe = Math.Abs(vr * dirC - vc * dirR);
                bool ayniYon = (oDirR == dirR && oDirC == dirC);
                if (ayniYon && ileriMesafe > 0.02f && ileriMesafe < 0.90f && yanalMesafe < 0.42f)
                {
                    return true;
                }

                // 2) Viraj / kavşak / şerit birleşimi: yönü ne olursa olsun tam önümüzde üst üste binecek araç varsa bekle
                float distKare = vr * vr + vc * vc;
                if (ileriMesafe > 0.04f && distKare < (0.64f * 0.64f))
                {
                    bool digerOncelikli = (diger.Ilerleme > arac.Ilerleme + 0.01f) ||
                                          (Math.Abs(diger.Ilerleme - arac.Ilerleme) <= 0.01f && j < kendiIndeks);
                    if (digerOncelikli)
                    {
                        return true;
                    }
                }

                // 3) Kavşak önceliği: aynı hedef hücreye gidiyorsak daha ilerideki (veya küçük indeksli) önce geçsin
                if (diger.HedefSatir == arac.HedefSatir && diger.HedefSutun == arac.HedefSutun && arac.Ilerleme > 0.15f)
                {
                    bool digerOncelikli = (diger.Ilerleme > arac.Ilerleme + 0.02f) ||
                                          (Math.Abs(diger.Ilerleme - arac.Ilerleme) <= 0.02f && j < kendiIndeks);
                    if (digerOncelikli && Math.Abs(vr) + Math.Abs(vc) < 1.35f)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void SivilAracIlerlet(SivilArac arac, SehirMotoru motor, float deltaTime)
        {
            if (!motor.YolVarMi(arac.Satir, arac.Sutun))
            {
                arac.Ilerleme = 99f;
                return;
            }

            // Mevcut geçiş sonradan tek yönlü olarak yasaklandıysa aracı hemen güvenli yöne döndür / yeniden başlat
            if (!motor.YolGecisiUygunMu(arac.Satir, arac.Sutun, arac.HedefSatir, arac.HedefSutun))
            {
                arac.Ilerleme = 99f;
                return;
            }

            // Çakışma önleme ve kavşak önceliği: önde veya kavşakta öncelikli araç varsa bekle
            if (OndeYakinAracVarMi(arac, motor))
            {
                return;
            }

            // Saniye başına karo hızı (eski 90ms tick başına 0.048..0.074 -> ~0.53..0.82 birim/sn)
            arac.Ilerleme += arac.Hiz * deltaTime;
            if (arac.Ilerleme < 1.0f) return;

            int eskiR = arac.Satir;
            int eskiC = arac.Sutun;
            int curR = arac.HedefSatir;
            int curC = arac.HedefSutun;

            if (!motor.YolVarMi(curR, curC))
            {
                curR = eskiR;
                curC = eskiC;
            }

            int girisDirR = curR - eskiR;
            int girisDirC = curC - eskiC;

            int[] drs = new int[] { -1, 0, 1, 0 };
            int[] dcs = new int[] { 0, 1, 0, -1 };

            List<Point> donusAdaylari = new List<Point>();
            List<Point> cikmazAdaylari = new List<Point>();
            Point duzAday = new Point(-1, -1);

            for (int d = 0; d < 4; d++)
            {
                int nr = curR + drs[d];
                int nc = curC + dcs[d];
                if (!motor.YolGecisiUygunMu(curR, curC, nr, nc)) continue;
                if (nr == eskiR && nc == eskiC) continue; // Geri dönmekten kaçın (önce dönemeç veya düz!)

                // Çıkmaz sokakları normal rotadan çıkar (duvardan sekip geri dönmeyi önler)
                if (CikmazSokakMi(motor, curR, curC, nr, nc))
                {
                    cikmazAdaylari.Add(new Point(nr, nc));
                    continue;
                }

                if (drs[d] == girisDirR && dcs[d] == girisDirC)
                {
                    duzAday = new Point(nr, nc);
                }
                else
                {
                    donusAdaylari.Add(new Point(nr, nc));
                }
            }

            Point secilenHedef;
            if (duzAday.X >= 0 && donusAdaylari.Count > 0)
            {
                // Kavşakta %60 düz devam, %40 sağa/sola dön
                secilenHedef = (trafikRnd.Next(100) < 60)
                    ? duzAday
                    : donusAdaylari[trafikRnd.Next(donusAdaylari.Count)];
            }
            else if (duzAday.X >= 0)
            {
                secilenHedef = duzAday;
            }
            else if (donusAdaylari.Count > 0)
            {
                // Dönemeç (L-viraj): Araç geri dönmek yerine sağa veya sola döner!
                secilenHedef = donusAdaylari[trafikRnd.Next(donusAdaylari.Count)];
            }
            else if (cikmazAdaylari.Count > 0)
            {
                // Hiç açık çıkış yoksa tek çare kalan komşuya geç
                secilenHedef = cikmazAdaylari[trafikRnd.Next(cikmazAdaylari.Count)];
            }
            else if (motor.YolGecisiUygunMu(curR, curC, eskiR, eskiC))
            {
                secilenHedef = new Point(eskiR, eskiC);
            }
            else
            {
                secilenHedef = new Point(curR, curC);
            }

            arac.OncekiSatir = eskiR;
            arac.OncekiSutun = eskiC;
            arac.Satir = curR;
            arac.Sutun = curC;
            arac.HedefSatir = secilenHedef.X;
            arac.HedefSutun = secilenHedef.Y;
            arac.Ilerleme -= 1.0f;
            if (arac.Ilerleme < 0f || arac.Ilerleme > 0.5f) arac.Ilerleme = 0f;
        }

        private void SivilTrafigiSenkronizeEt(SehirMotoru motor, int n)
        {
            List<Point> yolKareleri = new List<Point>();
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    if (motor.YolVarMi(r, c)) yolKareleri.Add(new Point(r, c));
                }
            }

            // Yol kalmayan veya tek yön kuralını ihlal eden araçları temizle
            for (int i = sivilAraclar.Count - 1; i >= 0; i--)
            {
                SivilArac a = sivilAraclar[i];
                if (!motor.YolVarMi(a.Satir, a.Sutun) || !motor.YolGecisiUygunMu(a.Satir, a.Sutun, a.HedefSatir, a.HedefSutun))
                {
                    sivilAraclar.RemoveAt(i);
                }
            }

            if (yolKareleri.Count < 2)
            {
                sivilAraclar.Clear();
                return;
            }

            int hedefAracSayisi = Math.Min(26, Math.Max(8, yolKareleri.Count / 3));
            string[] tipler = new string[]
            {
                "OTO_MAVI", "OTO_KIRMIZI", "OTO_YESIL", "OTO_SARI",
                "OTO_BEYAZ", "OTO_TURUNCU", "OTO_MOR", "OTO_BORDO",
                "OTO_MAVI", "OTO_KIRMIZI", "OTO_SARI", "OTOBUS", "KAMYONET"
            };
            int[] drs = new int[] { -1, 0, 1, 0 };
            int[] dcs = new int[] { 0, 1, 0, -1 };

            int polisMerkeziSayisi = 0;
            foreach (Yapi y in motor.TumYapilariGetir())
            {
                if (y is PolisMerkezi && !y.InsaatHalindeMi) polisMerkeziSayisi++;
            }
            int trafikPolisSayisi = 0;
            foreach (SivilArac mevcut in sivilAraclar)
            {
                if (mevcut.Tip == "POLIS") trafikPolisSayisi++;
            }

            int deneme = 0;
            while (sivilAraclar.Count < hedefAracSayisi && deneme < 40)
            {
                deneme++;
                Point p = yolKareleri[trafikRnd.Next(yolKareleri.Count)];
                bool hucreDolu = false;
                foreach (SivilArac mevcut in sivilAraclar)
                {
                    if (mevcut.Satir == p.X && mevcut.Sutun == p.Y)
                    {
                        hucreDolu = true;
                        break;
                    }
                }
                if (hucreDolu) continue;

                List<Point> komsular = new List<Point>();
                for (int d = 0; d < 4; d++)
                {
                    int nr = p.X + drs[d];
                    int nc = p.Y + dcs[d];
                    if (motor.YolGecisiUygunMu(p.X, p.Y, nr, nc) && !CikmazSokakMi(motor, p.X, p.Y, nr, nc))
                    {
                        komsular.Add(new Point(nr, nc));
                    }
                }
                if (komsular.Count == 0) continue;

                Point h = komsular[trafikRnd.Next(komsular.Count)];
                SivilArac yeni = new SivilArac();
                yeni.Satir = p.X;
                yeni.Sutun = p.Y;
                yeni.HedefSatir = h.X;
                yeni.HedefSutun = h.Y;
                yeni.OncekiSatir = p.X;
                yeni.OncekiSutun = p.Y;
                yeni.Ilerleme = (float)trafikRnd.NextDouble() * 0.8f;
                yeni.Hiz = (0.048f + (float)trafikRnd.NextDouble() * 0.026f) / 0.090f;
                if (trafikPolisSayisi < Math.Min(2, polisMerkeziSayisi))
                {
                    yeni.Tip = "POLIS";
                    trafikPolisSayisi++;
                }
                else
                {
                    yeni.Tip = tipler[sivilAraclar.Count % tipler.Length];
                }
                sivilAraclar.Add(yeni);
            }
        }

        public void SivilTrafigiGuncelle(SehirMotoru motor, float deltaTime = 0.090f)
        {
            if (motor == null || deltaTime <= 0f) return;
            trafikSenkBirikim += deltaTime;
            if (trafikSenkBirikim >= 0.6f || sivilAraclar.Count == 0)
            {
                trafikSenkBirikim = 0f;
                SivilTrafigiSenkronizeEt(motor, Sabitler.HARITA_SATIR);
            }

            foreach (SivilArac arac in sivilAraclar)
            {
                SivilAracIlerlet(arac, motor, deltaTime);
            }
        }

        /// <summary>
        /// TÜM 3D sahne nesnelerini (binalar, şantiyeler, ağaç/çalılar, sivil araçlar, polis ve itfaiye araçları)
        /// tek bir derinlik listesinde arkadan öne (painter's algorithm) sıralayarak tek seferde çizer.
        /// Çift çizim, çatıda ağaç veya bina üstünden geçen araç oluşamaz.
        /// </summary>
        private void Tum3DNesneleriSiraliCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY,
            int ekranW, int ekranH, int seciliSatir, int seciliSutun)
        {
            List<DerinlikNesne> nesneler = new List<DerinlikNesne>(900);
            float eskiZ = aktifZOfset;

            // 1) Binalar, şantiyeler, doğal ağaç/çalılar ve iç dağ zirveleri
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    int yuk = motor.YukseklikGetir(r, c);
                    float zPx = ZeminYukPx(yuk);
                    Yapi bina = motor.HaritaHucresiGetir(r, c);
                    if (bina != null)
                    {
                        if (!bina.AnaHucreMi(r, c)) continue;
                        float mr = r + bina.BoyutSatir * 0.5f;
                        float mc = c + bina.BoyutSutun * 0.5f;
                        aktifZOfset = zPx;
                        PointF ekran = IzometrikNokta(mr, mc, 0f, kokX, kokY);
                        aktifZOfset = 0f;
                        if (!EkranIcindeMi(ekran, ekranW, ekranH)) continue;

                        nesneler.Add(new DerinlikNesne
                        {
                            Tur = DerinlikNesneTuru.Bina,
                            Bina = bina,
                            Satir = r,
                            Sutun = c,
                            DagZTaban = zPx,
                            Derinlik = IzometrikDerinlik(mr, mc, n)
                        });
                    }
                    else if (yuk >= 1)
                    {
                        // Dağ ve tepe eteklerindeki çam ormanları StatikSahneKatmaniniCiz içinde
                        // arazi üçgenleriyle birlikte derinlik sıralı ve tek seferlik önbellekte çizilir!
                        continue;
                    }
                    else if (motor.AraziTipiGetir(r, c) == AraziTipi.DogalYesilAlan)
                    {
                        float mr = r + 0.5f;
                        float mc = c + 0.5f;
                        // Sadece tamamen düz (0) vadi ağaçlarını dinamik katmana ekle
                        if (icKoseYuk != null && SurekliYukseklikGetir(mr, mc) > 1.0f) continue;

                        aktifZOfset = 0f;
                        PointF ekran = IzometrikNokta(mr, mc, 0f, kokX, kokY);
                        if (!EkranIcindeMi(ekran, ekranW, ekranH)) continue;

                        nesneler.Add(new DerinlikNesne
                        {
                            Tur = DerinlikNesneTuru.Agac,
                            Satir = r,
                            Sutun = c,
                            DagZTaban = 0f,
                            Derinlik = IzometrikDerinlik(mr, mc, n)
                        });
                    }
                }
            }

            // 2) Sivil trafik araçları (POLIS dahil)
            for (int i = 0; i < sivilAraclar.Count; i++)
            {
                SivilArac arac = sivilAraclar[i];
                int dirR = arac.HedefSatir - arac.Satir;
                int dirC = arac.HedefSutun - arac.Sutun;

                float r = arac.Satir + dirR * arac.Ilerleme + 0.5f;
                float c = arac.Sutun + dirC * arac.Ilerleme + 0.5f;

                AraziTipi zemin = motor.AraziTipiGetir(arac.Satir, arac.Sutun);
                if (dirR != 0 || dirC != 0)
                {
                    float sagOfset = 0f;
                    if (zemin == AraziTipi.CiftSeritliYol) sagOfset = 0.21f;
                    else if (zemin == AraziTipi.TekSeritliYol && motor.YolYonuGetir(arac.Satir, arac.Sutun) == YolYonu.CiftYonlu) sagOfset = 0.11f;

                    if (sagOfset > 0f)
                    {
                        r += dirC * sagOfset;
                        c += (-dirR) * sagOfset;
                    }
                }

                float aracZ = ZeminYukPx(motor.YukseklikGetir(arac.Satir, arac.Sutun));
                aktifZOfset = aracZ;
                PointF aEkran = IzometrikNokta(r, c, 0f, kokX, kokY);
                aktifZOfset = 0f;
                if (!EkranIcindeMi(aEkran, ekranW, ekranH)) continue;

                nesneler.Add(new DerinlikNesne
                {
                    Tur = DerinlikNesneTuru.SivilArac,
                    SivilAracRef = arac,
                    AracR = r,
                    AracC = c,
                    DirR = dirR,
                    DirC = dirC,
                    DagZTaban = aracZ,
                    Derinlik = IzometrikDerinlik(r, c, n)
                });
            }

            // 3) İtfaiye görev araçları (Polis araçları artık normal sivil trafikte)
            foreach (GorevAraci arac in motor.GorevAraclari)
            {
                if (!arac.SahadaAktifMi) continue;
                if (arac.Tip == GorevAraciTipi.PolisDevriye) continue;

                float gr = arac.AnlikSatir + 0.5f;
                float gc = arac.AnlikSutun + 0.5f;
                float gZ = ZeminYukPx(motor.YukseklikGetir((int)Math.Floor(arac.AnlikSatir), (int)Math.Floor(arac.AnlikSutun)));
                aktifZOfset = gZ;
                PointF gEkran = IzometrikNokta(gr, gc, 0f, kokX, kokY);
                aktifZOfset = 0f;
                if (!EkranIcindeMi(gEkran, ekranW, ekranH)) continue;

                nesneler.Add(new DerinlikNesne
                {
                    Tur = DerinlikNesneTuru.GorevAraci,
                    GorevAraciRef = arac,
                    AracR = gr,
                    AracC = gc,
                    DagZTaban = gZ,
                    Derinlik = IzometrikDerinlik(gr, gc, n)
                });
            }

            // 4) Sokak lambaları (her zaman görünür; bina/ağaç/araçlarla aynı derinlik sırasında!)
            if (Zoom >= 0.40f)
            {
                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++)
                    {
                        if (!motor.YolVarMi(r, c)) continue;

                        bool kuzey = (r > 0 && motor.YolVarMi(r - 1, c));
                        bool guney = (r < n - 1 && motor.YolVarMi(r + 1, c));
                        bool bati = (c > 0 && motor.YolVarMi(r, c - 1));
                        bool dogu = (c < n - 1 && motor.YolVarMi(r, c + 1));

                        bool dikeyDuz = (kuzey || guney) && !bati && !dogu;
                        bool yatayDuz = (bati || dogu) && !kuzey && !guney;

                        float tabanR, tabanC, fenerR, fenerC;
                        if (dikeyDuz)
                        {
                            if (r % 2 != 0) continue;
                            tabanR = r + 0.50f;
                            tabanC = c + 0.08f;
                            fenerR = tabanR;
                            fenerC = c + 0.36f;
                        }
                        else if (yatayDuz)
                        {
                            if (c % 2 != 0) continue;
                            tabanR = r + 0.08f;
                            tabanC = c + 0.50f;
                            fenerR = r + 0.36f;
                            fenerC = tabanC;
                        }
                        else
                        {
                            continue;
                        }

                        if (!EkranIcindeMi(IzometrikNokta(tabanR, tabanC, 0f, kokX, kokY), ekranW, ekranH)) continue;

                        nesneler.Add(new DerinlikNesne
                        {
                            Tur = DerinlikNesneTuru.SokakLambasi,
                            AracR = tabanR,
                            AracC = tabanC,
                            DirR = dikeyDuz ? 1 : 0, // 1 = dikey (fenerC kaydır), 0 = yatay (fenerR kaydır)
                            Satir = r,
                            Sutun = c,
                            Derinlik = IzometrikDerinlik(tabanR, tabanC, n)
                        });
                    }
                }
            }

            // Tek seferlik arkadan öne derinlik sıralaması
            nesneler.Sort((a, b) => a.Derinlik.CompareTo(b.Derinlik));

            for (int i = 0; i < nesneler.Count; i++)
            {
                DerinlikNesne item = nesneler[i];
                if (item.Tur == DerinlikNesneTuru.Bina)
                {
                    aktifZOfset = item.DagZTaban;
                    Yapi b = item.Bina;
                    bool secili = (b.Satir == seciliSatir && b.Sutun == seciliSutun);
                    if (b.InsaatHalindeMi)
                    {
                        InsaatSantiyeCiz(g, b, item.Satir, item.Sutun, kokX, kokY, secili);
                    }
                    else
                    {
                        VoxelBinaCiz(g, motor, b, item.Satir, item.Sutun, kokX, kokY, false);
                        if (b is SanayiTesisi && !b.DevreDisiMi && OyunAyarlari.Grafik != GrafikKalitesi.Dusuk)
                        {
                            PointF bacaUst = IzometrikNokta(
                                item.Satir + b.BoyutSatir * 0.30f,
                                item.Sutun + b.BoyutSutun * 0.72f,
                                36f + b.Seviye * 9f,
                                kokX, kokY);
                            AtmosferEfektRenderer.FabrikaDumanCiz(
                                g, bacaUst, Zoom, AnimasyonAdimi,
                                b.Satir * 31 + b.Sutun, motor.MevcutGunZamani);
                        }
                        else if (b is SanayiAtolyesi && !b.DevreDisiMi && OyunAyarlari.Grafik != GrafikKalitesi.Dusuk)
                        {
                            float atolyeDuvarUst = 14f + Math.Min(10f, (b.BoyutSatir + b.BoyutSutun - 2) * 1.4f) + (b.Seviye - 1) * 3.5f;
                            PointF bacaUst = IzometrikNokta(
                                item.Satir + b.BoyutSatir * 0.24f,
                                item.Sutun + b.BoyutSutun * 0.78f,
                                atolyeDuvarUst + 17f,
                                kokX, kokY);
                            AtmosferEfektRenderer.FabrikaDumanCiz(
                                g, bacaUst, Zoom, AnimasyonAdimi,
                                b.Satir * 31 + b.Sutun + 17, motor.MevcutGunZamani);
                        }
                        if (b.YanginVarMi)
                        {
                            BinaYanginEfektiCiz(g, b, item.Satir, item.Sutun, kokX, kokY);
                        }
                    }
                }
                else if (item.Tur == DerinlikNesneTuru.Agac)
                {
                    aktifZOfset = item.DagZTaban;
                    if (motor.YukseklikGetir(item.Satir, item.Sutun) >= 2)
                    {
                        int h = ParselHash(item.Satir, item.Sutun, 73);
                        float olcek = 0.72f + (h % 35) / 100f;
                        DagCamiCiz(g, kokX, kokY, item.Satir + 0.5f, item.Sutun + 0.5f, olcek, motor.MevcutHava == HavaDurumu.Karli);
                    }
                    else
                    {
                        DogalBitkiOrtusuCiz(g, item.Satir, item.Sutun, item.Satir, item.Sutun, kokX, kokY);
                    }
                }
                else if (item.Tur == DerinlikNesneTuru.SivilArac)
                {
                    aktifZOfset = item.DagZTaban;
                    bool dunyaSutunYonu = Math.Abs(item.DirC) >= Math.Abs(item.DirR);
                    float aciRadyan = EkranYonuRadyanHesapla(item.DirR, item.DirC);
                    PointF aracMerkez = IzometrikNokta(item.AracR, item.AracC, 0.8f, kokX, kokY);
                    AtmosferEfektRenderer.AracIsikEfektiCiz(
                        g, aracMerkez, aciRadyan, item.SivilAracRef.Tip,
                        motor.MevcutGunZamani, Zoom, AnimasyonAdimi);
                    PrototipAracCiz(g, kokX, kokY, item.AracR, item.AracC, item.SivilAracRef.Tip, dunyaSutunYonu, aciRadyan, item.DirR, item.DirC);
                }
                else if (item.Tur == DerinlikNesneTuru.GorevAraci)
                {
                    aktifZOfset = item.DagZTaban;
                    ItfaiyeAraciCiz(g, item.GorevAraciRef, item.AracR, item.AracC, kokX, kokY);
                }
                else
                {
                    bool dikeyDuz = (item.DirR == 1);
                    float fenerR = dikeyDuz ? item.AracR : (item.Satir + 0.26f);
                    float fenerC = dikeyDuz ? (item.Sutun + 0.26f) : item.AracC;
                    TekSokakLambasiCiz(g, motor.MevcutGunZamani, item.AracR, item.AracC, fenerR, fenerC, kokX, kokY);
                }
            }
            aktifZOfset = eskiZ;
        }

        private void ItfaiyeAraciCiz(Graphics g, GorevAraci arac, float gr, float gc, float kokX, float kokY)
        {
            bool gcYonu = Math.Abs(arac.BaktigiSutunYonu) >= Math.Abs(arac.BaktigiSatirYonu);
            float aciRadyan = EkranYonuRadyanHesapla(Math.Sign(arac.BaktigiSatirYonu), Math.Sign(arac.BaktigiSutunYonu));
            PointF aracMerkez = IzometrikNokta(gr, gc, 0.8f, kokX, kokY);
            AtmosferEfektRenderer.AracIsikEfektiCiz(
                g, aracMerkez, aciRadyan, "ITFAIYE",
                aktifGunZamani, Zoom, AnimasyonAdimi);
            PrototipAracCiz(g, kokX, kokY, gr, gc, "ITFAIYE", gcYonu, aciRadyan);

            if (arac.Durum == GorevAraciDurumu.YanginSonduruyor && arac.HedefYananBina != null)
            {
                float hgr = arac.HedefYananBina.Satir + arac.HedefYananBina.BoyutSatir * 0.5f;
                float hgc = arac.HedefYananBina.Sutun + arac.HedefYananBina.BoyutSutun * 0.5f;

                PointF kamyonUst = IzometrikNokta(gr, gc, 9.5f, kokX, kokY);
                PointF alevHedef = IzometrikNokta(hgr, hgc, 20f + (AnimasyonAdimi % 4) * 1.5f, kokX, kokY);
                PointF tepeYay = new PointF((kamyonUst.X + alevHedef.X) * 0.5f, Math.Min(kamyonUst.Y, alevHedef.Y) - 22f * Zoom);

                using (Pen suDis = new Pen(Color.FromArgb(190, 56, 189, 248), Math.Max(2.2f, 3.6f * Zoom)))
                using (Pen suIc = new Pen(Color.FromArgb(235, 224, 242, 254), Math.Max(1.2f, 1.8f * Zoom)))
                {
                    g.DrawBezier(suDis, kamyonUst, tepeYay, tepeYay, alevHedef);
                    g.DrawBezier(suIc, kamyonUst, tepeYay, tepeYay, alevHedef);
                }

                float sr = 6f * Zoom;
                using (Brush kopuk = new SolidBrush(Color.FromArgb(200, 186, 230, 253)))
                {
                    g.FillEllipse(kopuk, alevHedef.X - sr, alevHedef.Y - sr, sr * 2, sr * 2);
                }
            }

            if (Zoom >= 0.52f)
            {
                PointF tepe = IzometrikNokta(gr, gc, 13f, kokX, kokY);
                string etiket = (arac.Durum == GorevAraciDurumu.YanginSonduruyor
                    ? string.Format("YANGIN SÖNDÜRÜLÜYOR (%{0:F0})", arac.HedefYananBina != null ? 100 - arac.HedefYananBina.YanginSiddeti : 100)
                    : (arac.Durum == GorevAraciDurumu.MerkezeDonuyor ? "112 MERKEZE DÖNÜYOR" : "112 YANGINA GİDİYOR!"));

                using (Font f = new Font("Segoe UI", 7F, FontStyle.Bold))
                using (Brush arka = new SolidBrush(Color.FromArgb(200, 15, 23, 42)))
                using (Brush yaziFirca = new SolidBrush(Color.FromArgb(254, 202, 202)))
                {
                    SizeF boy = g.MeasureString(etiket, f);
                    RectangleF kutu = new RectangleF(tepe.X - boy.Width / 2 - 3, tepe.Y - boy.Height, boy.Width + 6, boy.Height + 1);
                    g.FillRectangle(arka, kutu);
                    g.DrawString(etiket, f, yaziFirca, kutu.X + 3, kutu.Y);
                }
            }
        }

        private void SehirTrafigiCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY)
        {
            int adet = sivilAraclar.Count;
            if (adet == 0) return;

            float[] anlikR = new float[adet];
            float[] anlikC = new float[adet];
            int[] drDiz = new int[adet];
            int[] dcDiz = new int[adet];
            List<KeyValuePair<float, int>> siralama = new List<KeyValuePair<float, int>>(adet);

            for (int i = 0; i < adet; i++)
            {
                SivilArac arac = sivilAraclar[i];
                int dirR = arac.HedefSatir - arac.Satir;
                int dirC = arac.HedefSutun - arac.Sutun;

                // Kare merkezi üzerinden doğrusal ilerleme
                float r = arac.Satir + dirR * arac.Ilerleme + 0.5f;
                float c = arac.Sutun + dirC * arac.Ilerleme + 0.5f;

                // Çift şeritli yolda sağ şerit (0.21); çift yönlü tek şeritlide hafif sağ ofset (0.11); tek yönlüde tam orta (0.0)
                AraziTipi zemin = motor.AraziTipiGetir(arac.Satir, arac.Sutun);
                if (dirR != 0 || dirC != 0)
                {
                    float sagOfset = 0f;
                    if (zemin == AraziTipi.CiftSeritliYol)
                    {
                        sagOfset = 0.21f;
                    }
                    else if (zemin == AraziTipi.TekSeritliYol && motor.YolYonuGetir(arac.Satir, arac.Sutun) == YolYonu.CiftYonlu)
                    {
                        sagOfset = 0.11f;
                    }

                    if (sagOfset > 0f)
                    {
                        float sagR = dirC;
                        float sagC = -dirR;
                        r += sagR * sagOfset;
                        c += sagC * sagOfset;
                    }
                }

                anlikR[i] = r;
                anlikC[i] = c;
                drDiz[i] = dirR;
                dcDiz[i] = dirC;

                // Kamera açısına göre derinlik (küçük = arkada, büyük = önde)
                float bX = c - r;
                float bY = c + r;
                float rotY = bX * camSin + bY * camCos;
                siralama.Add(new KeyValuePair<float, int>(rotY, i));
            }

            siralama.Sort((a, b) => a.Key.CompareTo(b.Key));

            for (int k = 0; k < adet; k++)
            {
                int i = siralama[k].Value;
                SivilArac arac = sivilAraclar[i];
                bool dunyaSutunYonu = Math.Abs(dcDiz[i]) >= Math.Abs(drDiz[i]);
                float aciRadyan = EkranYonuRadyanHesapla(drDiz[i], dcDiz[i]);
                PrototipAracCiz(g, kokX, kokY, anlikR[i], anlikC[i], arac.Tip, dunyaSutunYonu, aciRadyan);
            }

            // Derinlik / Occlusion: Araçların önünde kalan (kamera açısına göre daha büyük IzometrikDerinlik)
            // ve ekran kutusu araçla kesişen sabit binalar + ağaç/çalılar aracın üstüne yeniden çizilir.
            OnundekiNesneleriYenidenCiz(g, motor, n, kokX, kokY, anlikR, anlikC, adet);
        }

        private void OnundekiNesneleriYenidenCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY,
            float[] anlikR, float[] anlikC, int aracSayisi)
        {
            if (aracSayisi == 0) return;

            float aracYariGen = 24f * Zoom + 6f;
            float aracYuk = 24f * Zoom + 8f;

            // Araçların ekran kutularını ve kamera açısına duyarlı derinlik değerlerini önceden hesapla
            RectangleF[] aracKutulari = new RectangleF[aracSayisi];
            float[] aracDerinlik = new float[aracSayisi];
            for (int i = 0; i < aracSayisi; i++)
            {
                PointF p = IzometrikNokta(anlikR[i], anlikC[i], 0f, kokX, kokY);
                aracDerinlik[i] = IzometrikDerinlik(anlikR[i], anlikC[i], n);
                aracKutulari[i] = new RectangleF(p.X - aracYariGen, p.Y - aracYuk, aracYariGen * 2f, aracYuk + 10f * Zoom);
            }

            List<DerinlikNesne> ondekiNesneler = null;

            // 1) Sabit binalar (bina kenarları ve çoklu-kare binalar dahil)
            List<Yapi> tumYapilar = motor.TumYapilariGetir();
            if (tumYapilar != null)
            {
                for (int bIdx = 0; bIdx < tumYapilar.Count; bIdx++)
                {
                    Yapi b = tumYapilar[bIdx];
                    if (b.InsaatHalindeMi) continue;

                    float r0 = b.Satir;
                    float c0 = b.Sutun;
                    float r1 = r0 + b.BoyutSatir;
                    float c1 = c0 + b.BoyutSutun;
                    float mr = r0 + b.BoyutSatir * 0.5f;
                    float mc = c0 + b.BoyutSutun * 0.5f;
                    float binaYuk = BinaYuksekligiGetir(b);
                    float binaDerinlik = IzometrikDerinlik(mr, mc, n);

                    PointF p00a = IzometrikNokta(r0, c0, 0f, kokX, kokY);
                    PointF p01a = IzometrikNokta(r0, c1, 0f, kokX, kokY);
                    PointF p11a = IzometrikNokta(r1, c1, 0f, kokX, kokY);
                    PointF p10a = IzometrikNokta(r1, c0, 0f, kokX, kokY);

                    float binaOnY = Math.Max(Math.Max(p00a.Y, p01a.Y), Math.Max(p11a.Y, p10a.Y));
                    PointF ustTepe = IzometrikNokta(mr, mc, binaYuk + 18f, kokX, kokY);
                    float minX = Math.Min(Math.Min(p00a.X, p01a.X), Math.Min(p11a.X, p10a.X)) - 4f;
                    float maxX = Math.Max(Math.Max(p00a.X, p01a.X), Math.Max(p11a.X, p10a.X)) + 4f;
                    float minY = Math.Min(ustTepe.Y, Math.Min(Math.Min(p00a.Y, p01a.Y), Math.Min(p11a.Y, p10a.Y)));

                    RectangleF binaKutu = RectangleF.FromLTRB(minX, minY, maxX, binaOnY + 4f);

                    for (int i = 0; i < aracSayisi; i++)
                    {
                        if (binaDerinlik > aracDerinlik[i] + 0.05f && binaKutu.IntersectsWith(aracKutulari[i]))
                        {
                            if (ondekiNesneler == null) ondekiNesneler = new List<DerinlikNesne>();
                            ondekiNesneler.Add(new DerinlikNesne
                            {
                                Bina = b,
                                Satir = b.Satir,
                                Sutun = b.Sutun,
                                Derinlik = binaDerinlik
                            });
                            break;
                        }
                    }
                }
            }

            // 2) Araçların hemen önündeki doğal ağaç ve çalılar (yol kenarındaki ağaçların araç üstünde görünmesi)
            float agacYariGen = 26f * Zoom + 6f;
            float agacYuk = 62f * Zoom + 8f;
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    if (motor.HaritaHucresiGetir(r, c) != null) continue;
                    if (motor.AraziTipiGetir(r, c) != AraziTipi.DogalYesilAlan) continue;

                    float mr = r + 0.5f;
                    float mc = c + 0.5f;
                    float agacDerinlik = IzometrikDerinlik(mr, mc, n);

                    PointF taban = IzometrikNokta(mr, mc, 0f, kokX, kokY);
                    RectangleF agacKutu = new RectangleF(taban.X - agacYariGen, taban.Y - agacYuk, agacYariGen * 2f, agacYuk + 8f * Zoom);

                    for (int i = 0; i < aracSayisi; i++)
                    {
                        if (agacDerinlik > aracDerinlik[i] + 0.05f && agacKutu.IntersectsWith(aracKutulari[i]))
                        {
                            if (ondekiNesneler == null) ondekiNesneler = new List<DerinlikNesne>();
                            ondekiNesneler.Add(new DerinlikNesne
                            {
                                Bina = null,
                                Satir = r,
                                Sutun = c,
                                Derinlik = agacDerinlik
                            });
                            break;
                        }
                    }
                }
            }

            if (ondekiNesneler == null) return;
            ondekiNesneler.Sort((a, b) => a.Derinlik.CompareTo(b.Derinlik));
            for (int i = 0; i < ondekiNesneler.Count; i++)
            {
                DerinlikNesne item = ondekiNesneler[i];
                if (item.Bina != null)
                {
                    VoxelBinaCiz(g, motor, item.Bina, item.Satir, item.Sutun, kokX, kokY, false);
                }
                else
                {
                    DogalBitkiOrtusuCiz(g, item.Satir, item.Sutun, item.Satir, item.Sutun, kokX, kokY);
                }
            }
        }

        /// <summary>
        /// Sahadaki aktif Polis Devriye Araçlarını ve Yangına Müdahale Eden İtfaiye Kamyonlarını çizer.
        /// </summary>
        private void GorevAraclariniCiz(Graphics g, SehirMotoru motor, float kokX, float kokY)
        {
            List<float> grList = null;
            List<float> gcList = null;

            foreach (GorevAraci arac in motor.GorevAraclari)
            {
                if (!arac.SahadaAktifMi) continue;
                // Polis araçları artık bağımsız çizilmiyor; normal trafik (SivilArac) içinde turluyor!
                if (arac.Tip == GorevAraciTipi.PolisDevriye) continue;

                float gr = arac.AnlikSatir + 0.5f;
                float gc = arac.AnlikSutun + 0.5f;
                if (grList == null)
                {
                    grList = new List<float>();
                    gcList = new List<float>();
                }
                grList.Add(gr);
                gcList.Add(gc);

                bool gcYonu = Math.Abs(arac.BaktigiSutunYonu) >= Math.Abs(arac.BaktigiSatirYonu);

                string kod = (arac.Tip == GorevAraciTipi.PolisDevriye) ? "POLIS" : "ITFAIYE";
                float aciRadyan = EkranYonuRadyanHesapla(Math.Sign(arac.BaktigiSatirYonu), Math.Sign(arac.BaktigiSutunYonu));
                PrototipAracCiz(g, kokX, kokY, gr, gc, kod, gcYonu, aciRadyan);

                // İtfaiye aracı yangın söndürüyorsa yanan eve doğru canlı basınçlı su jeti çiz!
                if (arac.Durum == GorevAraciDurumu.YanginSonduruyor && arac.HedefYananBina != null)
                {
                    float hgr = arac.HedefYananBina.Satir + arac.HedefYananBina.BoyutSatir * 0.5f;
                    float hgc = arac.HedefYananBina.Sutun + arac.HedefYananBina.BoyutSutun * 0.5f;

                    PointF kamyonUst = IzometrikNokta(gr, gc, 9.5f, kokX, kokY);
                    PointF alevHedef = IzometrikNokta(hgr, hgc, 20f + (AnimasyonAdimi % 4) * 1.5f, kokX, kokY);
                    PointF tepeYay = new PointF((kamyonUst.X + alevHedef.X) * 0.5f, Math.Min(kamyonUst.Y, alevHedef.Y) - 22f * Zoom);

                    using (Pen suDis = new Pen(Color.FromArgb(190, 56, 189, 248), Math.Max(2.2f, 3.6f * Zoom)))
                    using (Pen suIc = new Pen(Color.FromArgb(235, 224, 242, 254), Math.Max(1.2f, 1.8f * Zoom)))
                    {
                        g.DrawBezier(suDis, kamyonUst, tepeYay, tepeYay, alevHedef);
                        g.DrawBezier(suIc, kamyonUst, tepeYay, tepeYay, alevHedef);
                    }

                    // Su köpüğü sıçraması
                    float sr = 6f * Zoom;
                    using (Brush kopuk = new SolidBrush(Color.FromArgb(200, 186, 230, 253)))
                    {
                        g.FillEllipse(kopuk, alevHedef.X - sr, alevHedef.Y - sr, sr * 2, sr * 2);
                    }
                }

                // Görev aracı durum etiketi (polis aracında etiket gösterilmez)
                if (arac.Tip != GorevAraciTipi.PolisDevriye && Zoom >= 0.52f)
                {
                    PointF tepe = IzometrikNokta(gr, gc, 13f, kokX, kokY);
                    string etiket = (arac.Durum == GorevAraciDurumu.YanginSonduruyor
                        ? string.Format("YANGIN SÖNDÜRÜLÜYOR (%{0:F0})", arac.HedefYananBina != null ? 100 - arac.HedefYananBina.YanginSiddeti : 100)
                        : (arac.Durum == GorevAraciDurumu.MerkezeDonuyor ? "112 MERKEZE DÖNÜYOR" : "112 YANGINA GİDİYOR!"));

                    Color etiketRenk = Color.FromArgb(254, 202, 202);
                    using (Font f = new Font("Segoe UI", 7F, FontStyle.Bold))
                    using (Brush arka = new SolidBrush(Color.FromArgb(200, 15, 23, 42)))
                    using (Brush yaziFirca = new SolidBrush(etiketRenk))
                    {
                        SizeF boy = g.MeasureString(etiket, f);
                        RectangleF kutu = new RectangleF(tepe.X - boy.Width / 2 - 3, tepe.Y - boy.Height, boy.Width + 6, boy.Height + 1);
                        g.FillRectangle(arka, kutu);
                        g.DrawString(etiket, f, yaziFirca, kutu.X + 3, kutu.Y);
                    }
                }
            }

            // Polis ve itfaiye araçları için de önündeki bina ve ağaçları yeniden çiz (occlusion)
            if (grList != null && grList.Count > 0)
            {
                OnundekiNesneleriYenidenCiz(g, motor, Sabitler.HARITA_SATIR, kokX, kokY,
                    grList.ToArray(), gcList.ToArray(), grList.Count);
            }
        }

        private void BinaYanginEfektiCiz(Graphics g, Yapi bina, int gr, int gc, float kokX, float kokY)
        {
            float catiZ = BinaEfektifYuksekligi(bina) * 0.78f;
            float titresim = ((AnimasyonAdimi % 5) - 2) * 1.4f;
            PointF m = IzometrikNokta(gr + bina.BoyutSatir * 0.5f, gc + bina.BoyutSutun * 0.5f, catiZ, kokX, kokY);
            float s = Zoom * Math.Max(0.85f, BinaYukseklikCarpani(bina) * 0.75f);

            // Duman küreleri
            using (Brush duman = new SolidBrush(Color.FromArgb(135, 30, 41, 59)))
            {
                float dy = (AnimasyonAdimi % 14) * 1.8f * s;
                g.FillEllipse(duman, m.X - 10f * s, m.Y - 26f * s - dy, 16f * s, 16f * s);
                g.FillEllipse(duman, m.X - 2f * s, m.Y - 34f * s - dy * 0.8f, 13f * s, 13f * s);
            }

            // 3D Low-Poly Alev Üçgenleri (Dış kırmızı, orta turuncu, iç sarı)
            PointF[] disAlev = new PointF[]
            {
                new PointF(m.X - 11f * s, m.Y + 4f * s),
                new PointF(m.X - 4f * s, m.Y - (20f + titresim) * s),
                new PointF(m.X + 2f * s, m.Y - 8f * s),
                new PointF(m.X + 7f * s, m.Y - (23f - titresim) * s),
                new PointF(m.X + 12f * s, m.Y + 4f * s)
            };
            PointF[] icAlev = new PointF[]
            {
                new PointF(m.X - 6f * s, m.Y + 4f * s),
                new PointF(m.X, m.Y - (15f - titresim) * s),
                new PointF(m.X + 6f * s, m.Y + 4f * s)
            };

            using (Brush kirmizi = new SolidBrush(Color.FromArgb(230, 239, 68, 68)))
            using (Brush sari = new SolidBrush(Color.FromArgb(245, 250, 204, 21)))
            {
                g.FillPolygon(kirmizi, disAlev);
                g.FillPolygon(sari, icAlev);
            }
        }

        // =========================================================================
        // GÖRSELLERE BİREBİR UYGUN 3D BİNA MODELLERİ (EV, APARTMAN, İTFAİYE, POLİS)
        // =========================================================================

        private static readonly Dictionary<string, Bitmap> binaSpriteOnbellegi = new Dictionary<string, Bitmap>();
        private static readonly SolidBrush AgacSpriteGolgeFircasi = new SolidBrush(Color.FromArgb(44, 16, 20, 14));
        private static readonly Pen AcikOtKalemi = new Pen(Color.FromArgb(95, 146, 162, 108), 1.0f);
        private static readonly Pen KoyuOtKalemi = new Pen(Color.FromArgb(105, 72, 88, 52), 1.0f);
        private static readonly SolidBrush CayirBenekFircasi = new SolidBrush(Color.FromArgb(46, 58, 72, 42));

        private static Bitmap BinaSpriteGetir(string anahtar)
        {
            Bitmap mevcut;
            if (binaSpriteOnbellegi.TryGetValue(anahtar, out mevcut)) return mevcut;

            string kaynakAdi = "EcoGuard.Assets.Sprites." + anahtar + ".png";
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(kaynakAdi))
            {
                if (s == null)
                {
                    binaSpriteOnbellegi[anahtar] = null;
                    return null;
                }
                // Stream kapandığında GDI+ hatası olmaması için bağımsız 32bppPArgb kopya oluştur
                using (Bitmap gecici = new Bitmap(s))
                {
                    Bitmap kopya = new Bitmap(gecici.Width, gecici.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    using (Graphics g = Graphics.FromImage(kopya))
                    {
                        g.DrawImage(gecici, 0, 0, gecici.Width, gecici.Height);
                    }
                    binaSpriteOnbellegi[anahtar] = kopya;
                    return kopya;
                }
            }
        }

        /// <summary>
        /// Gerçekçi izometrik PNG bina sprite'ını taban elmasına tam oturacak şekilde çizer.
        /// Sprite bulunamazsa false döner (eski çizim sistemine fallback yapılır).
        /// </summary>
        private bool GercekciBinaSpriteCiz(Graphics g, string anahtar, Yapi y, int gr, int gc, float kokX, float kokY, float genislikCarpan)
        {
            Bitmap bmp = BinaSpriteGetir(anahtar);
            if (bmp == null) return false;

            // Büyük/uzun dinamik parsellerde (ör. 3x2, 4x2, 3x3 EV/APARTMAN) tek PNG'yi orantısız sündürmek yerine
            // parsel tabanını net bir kaldırım/avlu altlığıyla çiz ve sprite'ı gerçek oranını koruyarak
            // parselin hücrelerine düzgün yerleştir (TheoTown tarzı dinamik blok dolumu)!
            bool buyukParsel = (y.BoyutSatir >= 2 && y.BoyutSutun >= 2 && anahtar == "ev")
                || (y.BoyutSatir >= 3 || y.BoyutSutun >= 3);

            PointF k0 = IzometrikNokta(gr, gc, 0f, kokX, kokY);
            PointF k1 = IzometrikNokta(gr, gc + y.BoyutSutun, 0f, kokX, kokY);
            PointF k2 = IzometrikNokta(gr + y.BoyutSatir, gc + y.BoyutSutun, 0f, kokX, kokY);
            PointF k3 = IzometrikNokta(gr + y.BoyutSatir, gc, 0f, kokX, kokY);

            if (buyukParsel)
            {
                PointF[] parselTaban = new PointF[] { k0, k1, k2, k3 };
                using (SolidBrush zemin = new SolidBrush(Color.FromArgb(220, 178, 192, 168)))
                using (Pen kenar = new Pen(Color.FromArgb(210, 100, 116, 139), Math.Max(1.0f, 1.4f * Zoom)))
                {
                    g.FillPolygon(zemin, parselTaban);
                    g.DrawPolygon(kenar, parselTaban);
                }

                // Hücre adımını bina türüne göre seç: ev=1x1, apartman/gökdelen=2x2
                int adimR = (anahtar == "ev") ? 1 : Math.Min(2, y.BoyutSatir);
                int adimC = (anahtar == "ev") ? 1 : Math.Min(2, y.BoyutSutun);

                InterpolationMode eskiI = g.InterpolationMode;
                PixelOffsetMode eskiP = g.PixelOffsetMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float oranS = (float)bmp.Height / bmp.Width;
                float seviyeS = 1f + Math.Max(0, y.Seviye - 1) * 0.06f;

                for (int dr = 0; dr < y.BoyutSatir; dr += adimR)
                {
                    for (int dc = 0; dc < y.BoyutSutun; dc += adimC)
                    {
                        int hR = Math.Min(adimR, y.BoyutSatir - dr);
                        int hC = Math.Min(adimC, y.BoyutSutun - dc);
                        PointF a0 = IzometrikNokta(gr + dr, gc + dc, 0f, kokX, kokY);
                        PointF a1 = IzometrikNokta(gr + dr, gc + dc + hC, 0f, kokX, kokY);
                        PointF a2 = IzometrikNokta(gr + dr + hR, gc + dc + hC, 0f, kokX, kokY);
                        PointF a3 = IzometrikNokta(gr + dr + hR, gc + dc, 0f, kokX, kokY);

                        float aMinX = Math.Min(Math.Min(a0.X, a1.X), Math.Min(a2.X, a3.X));
                        float aMaxX = Math.Max(Math.Max(a0.X, a1.X), Math.Max(a2.X, a3.X));
                        float aMaxY = Math.Max(Math.Max(a0.Y, a1.Y), Math.Max(a2.Y, a3.Y));
                        float hw = (aMaxX - aMinX) * genislikCarpan;
                        float hh = hw * oranS * seviyeS;
                        g.DrawImage(bmp, new RectangleF((aMinX + aMaxX - hw) * 0.5f, aMaxY - hh, hw, hh));
                    }
                }

                g.InterpolationMode = eskiI;
                g.PixelOffsetMode = eskiP;
                return true;
            }

            float minX = Math.Min(Math.Min(k0.X, k1.X), Math.Min(k2.X, k3.X));
            float maxX = Math.Max(Math.Max(k0.X, k1.X), Math.Max(k2.X, k3.X));
            float maxY = Math.Max(Math.Max(k0.Y, k1.Y), Math.Max(k2.Y, k3.Y));
            float merkezX = (minX + maxX) * 0.5f;

            float hedefW = (maxX - minX) * genislikCarpan;
            float oran = (float)bmp.Height / bmp.Width;
            float hedefH = hedefW * oran;

            // Seviye yükseldikçe çok hafif dikey büyüme hissi ver (1x, 1.06x, 1.12x)
            float seviyeCarpan = 1f + Math.Max(0, y.Seviye - 1) * 0.06f;
            hedefH *= seviyeCarpan;

            RectangleF hedefRect = new RectangleF(merkezX - hedefW * 0.5f, maxY - hedefH, hedefW, hedefH);

            InterpolationMode eskiInterp = g.InterpolationMode;
            PixelOffsetMode eskiPixel = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (y.YatayAynaliMi)
            {
                GraphicsState st = g.Save();
                g.TranslateTransform(merkezX, maxY);
                g.ScaleTransform(-1f, 1f);
                g.DrawImage(bmp, -hedefW * 0.5f, -hedefH, hedefW, hedefH);
                g.Restore(st);
            }
            else
            {
                g.DrawImage(bmp, hedefRect);
            }
            g.InterpolationMode = eskiInterp;
            g.PixelOffsetMode = eskiPixel;
            return true;
        }

        private void VoxelBinaCiz(Graphics g, SehirMotoru motor, Yapi y, int gr, int gc, float kokX, float kokY, bool seciliMi)
        {
            // Her binayı kendi özel yerleşim boyutuna (1x1, 2x1, 2x2, 3x2, 3x3) göre ölçekleyerek çiz
            binaOlcekAktif = true;
            binaKokR = gr;
            binaKokC = gc;
            binaOlcekR = y.BoyutSatir;
            binaOlcekC = y.BoyutSutun;
            binaOlcekZ = BinaYukseklikCarpani(y);

            try
            {
                if (!(y is PeyzajSusu))
                {
                    PointF[] golge = new PointF[]
                    {
                        IzometrikNokta(gr + 0.12f, gc + 0.16f, 0.2f, kokX, kokY),
                        IzometrikNokta(gr + 0.12f, gc + 1.06f, 0.2f, kokX, kokY),
                        IzometrikNokta(gr + 0.96f, gc + 1.06f, 0.2f, kokX, kokY),
                        IzometrikNokta(gr + 0.96f, gc + 0.16f, 0.2f, kokX, kokY)
                    };
                    using (Brush golgeFirca = new SolidBrush(Color.FromArgb(42, 15, 23, 42)))
                    {
                        g.FillPolygon(golgeFirca, golge);
                    }
                }

                if (y is MustakilEv)
                {
                    binaOlcekAktif = false;
                    int stil = (y.StilNo >= 1 && y.StilNo <= 4) ? y.StilNo : (Math.Abs(ParselHash(y.Satir, y.Sutun, 13)) % 4) + 1;
                    string evAnahtar = (stil == 1) ? "ev" : "ev_" + stil;
                    if (!GercekciBinaSpriteCiz(g, evAnahtar, y, gr, gc, kokX, kokY, 1.06f))
                    {
                        PointF tabanMerkez = IzometrikNokta(gr + y.BoyutSatir * 0.5f, gc + y.BoyutSutun * 0.5f, 0f, kokX, kokY);
                        int varyasyon = Math.Abs(ParselHash(y.Satir, y.Sutun, 13)) % BlenderBinaModeli.VARYASYON_SAYISI;
                        if (!BlenderBinaModeli.Ciz(g, BlenderBinaModeli.KATEGORI_EV, varyasyon, y.Seviye,
                            tabanMerkez.X, tabanMerkez.Y, Zoom, kameraAcisi, motor.MevcutMevsim, motor.MevcutHava, motor.MevcutGunZamani))
                        {
                            binaOlcekAktif = true;
                            Gorsel1TekKatliEvCiz(g, gr, gc, kokX, kokY, y.Satir, y.Sutun);
                        }
                    }
                }
                else if (y is Gokdelen)
                {
                    binaOlcekAktif = false;
                    int stil = (y.StilNo >= 1 && y.StilNo <= 6) ? y.StilNo : (Math.Abs(ParselHash(y.Satir, y.Sutun, 17)) % 6) + 1;
                    string kuleAnahtar = (stil == 1) ? "gokdelen" : "gokdelen_" + stil;
                    if (!GercekciBinaSpriteCiz(g, kuleAnahtar, y, gr, gc, kokX, kokY, 1.06f))
                    {
                        PointF tabanMerkez = IzometrikNokta(gr + y.BoyutSatir * 0.5f, gc + y.BoyutSutun * 0.5f, 0f, kokX, kokY);
                        int varyasyon = Math.Abs(ParselHash(y.Satir, y.Sutun, 17)) % BlenderBinaModeli.VARYASYON_SAYISI;
                        if (!BlenderBinaModeli.Ciz(g, BlenderBinaModeli.KATEGORI_GOKDELEN, varyasyon, y.Seviye,
                            tabanMerkez.X, tabanMerkez.Y, Zoom, kameraAcisi, motor.MevcutMevsim, motor.MevcutHava, motor.MevcutGunZamani))
                        {
                            binaOlcekAktif = true;
                            GorselGokdelenCiz(g, y, gr, gc, kokX, kokY);
                        }
                    }
                }
                else if (y is EkoApartman)
                {
                    binaOlcekAktif = false;
                    int stil = (y.StilNo >= 1 && y.StilNo <= 4) ? y.StilNo : (Math.Abs(ParselHash(y.Satir, y.Sutun, 19)) % 4) + 1;
                    string aptAnahtar = (stil == 1) ? "apartman" : "apartman_" + stil;
                    if (!GercekciBinaSpriteCiz(g, aptAnahtar, y, gr, gc, kokX, kokY, 1.04f))
                    {
                        PointF tabanMerkez = IzometrikNokta(gr + y.BoyutSatir * 0.5f, gc + y.BoyutSutun * 0.5f, 0f, kokX, kokY);
                        int varyasyon = Math.Abs(ParselHash(y.Satir, y.Sutun, 19)) % BlenderBinaModeli.VARYASYON_SAYISI;
                        if (!BlenderBinaModeli.Ciz(g, BlenderBinaModeli.KATEGORI_APARTMAN, varyasyon, y.Seviye,
                            tabanMerkez.X, tabanMerkez.Y, Zoom, kameraAcisi, motor.MevcutMevsim, motor.MevcutHava, motor.MevcutGunZamani))
                        {
                            binaOlcekAktif = true;
                            Gorsel3CokKatliApartmanCiz(g, y, gr, gc, kokX, kokY);
                        }
                    }
                }
                else if (y is AlisverisMerkezi)
                {
                    binaOlcekAktif = false;
                    if (!GercekciBinaSpriteCiz(g, "avm", y, gr, gc, kokX, kokY, 1.04f))
                    {
                        binaOlcekAktif = true;
                        GorselHastaneCiz(g, y, gr, gc, kokX, kokY);
                    }
                }
                else if (y is ItfaiyeMerkezi)
                {
                    binaOlcekAktif = false;
                    if (!GercekciBinaSpriteCiz(g, "itfaiye", y, gr, gc, kokX, kokY, 1.05f))
                    {
                        binaOlcekAktif = true;
                        Gorsel2ItfaiyeMerkeziCiz(g, motor, y, gr, gc, kokX, kokY);
                    }
                }
                else if (y is PolisMerkezi)
                {
                    binaOlcekAktif = false;
                    if (!GercekciBinaSpriteCiz(g, "polis", y, gr, gc, kokX, kokY, 1.04f))
                    {
                        binaOlcekAktif = true;
                        Gorsel4PolisMerkeziCiz(g, motor, y, gr, gc, kokX, kokY);
                    }
                }
                else if (y is SaglikVeEgitimMerkezi)
                {
                    binaOlcekAktif = false;
                    if (!GercekciBinaSpriteCiz(g, "hastane", y, gr, gc, kokX, kokY, 1.04f))
                    {
                        binaOlcekAktif = true;
                        GorselHastaneCiz(g, y, gr, gc, kokX, kokY);
                    }
                }
                else if (y is SehirParki)
                {
                    IzometrikKutuCiz(g, kokX, kokY, gr + 0.06f, gc + 0.06f, gr + 0.94f, gc + 0.94f, 0f, 1.8f,
                        Color.FromArgb(236, 228, 206), Color.FromArgb(212, 202, 178), Color.FromArgb(192, 182, 158));

                    PointF havuz = IzometrikNokta(gr + 0.50f, gc + 0.50f, 2.2f, kokX, kokY);
                    float hr = 11f * Zoom * binaOlcekZ;
                    using (Brush suFirca = new SolidBrush(Color.FromArgb(82, 202, 228)))
                    using (Pen havuzKenar = new Pen(Color.White, 1.8f))
                    {
                        g.FillEllipse(suFirca, havuz.X - hr, havuz.Y - hr * 0.52f, hr * 2f, hr * 1.04f);
                        g.DrawEllipse(havuzKenar, havuz.X - hr, havuz.Y - hr * 0.52f, hr * 2f, hr * 1.04f);
                    }

                    LowPolyAgacCiz(g, kokX, kokY, gr + 0.18f, gc + 0.18f, 0.85f, false);
                    LowPolyAgacCiz(g, kokX, kokY, gr + 0.82f, gc + 0.20f, 0.80f, true);
                    LowPolyAgacCiz(g, kokX, kokY, gr + 0.20f, gc + 0.82f, 0.82f, false);
                    LowPolyAgacCiz(g, kokX, kokY, gr + 0.50f, gc + 0.16f, 0.72f, false);
                    if (y.Seviye >= 2)
                    {
                        LowPolyAgacCiz(g, kokX, kokY, gr + 0.82f, gc + 0.82f, 0.90f, false);
                    }
                }
                else if (y is GeriDonusumMerkezi)
                {
                    binaOlcekAktif = false;
                    if (!GercekciBinaSpriteCiz(g, "donusum", y, gr, gc, kokX, kokY, 1.02f))
                    {
                        binaOlcekAktif = true;
                        GorselAtikDeposuCiz(g, y, gr, gc, kokX, kokY);
                    }
                }
                else if (y is Ticarethane)
                {
                    binaOlcekAktif = false;
                    GorselTicarethaneCiz(g, (Ticarethane)y, gr, gc, kokX, kokY);
                }
                else if (y is IsMerkezi)
                {
                    binaOlcekAktif = false;
                    GorselIsMerkeziCiz(g, (IsMerkezi)y, gr, gc, kokX, kokY);
                }
                else if (y is SanayiAtolyesi)
                {
                    binaOlcekAktif = false;
                    GorselSanayiAtolyesiCiz(g, (SanayiAtolyesi)y, gr, gc, kokX, kokY);
                }
                else if (y is SuPompasi)
                {
                    binaOlcekAktif = false;
                    if (!GercekciBinaSpriteCiz(g, "su_pompasi", y, gr, gc, kokX, kokY, 1.04f))
                    {
                        binaOlcekAktif = true;
                        GorselSuPompasiCiz(g, y, gr, gc, kokX, kokY);
                    }
                }
                else if (y is TrafoMerkezi)
                {
                    binaOlcekAktif = false;
                    if (!GercekciBinaSpriteCiz(g, "trafo", y, gr, gc, kokX, kokY, 1.04f))
                    {
                        binaOlcekAktif = true;
                        GorselSuPompasiCiz(g, y, gr, gc, kokX, kokY);
                    }
                }
                else if (y is PeyzajSusu)
                {
                    binaOlcekAktif = false;
                    PeyzajSusu ps = (PeyzajSusu)y;
                    float carpan = ps.AltTur == "HIDRANT" ? 0.12f
                        : (ps.AltTur == "LAMBA" ? 0.17f
                        : (ps.AltTur == "BANK" ? 0.22f
                        : (ps.AltTur == "CICEKLI_CALI" ? 0.24f
                        : (ps.AltTur == "CIT_CALI" ? 0.34f
                        : (ps.AltTur == "FIDAN" ? 0.34f
                        : (ps.AltTur == "PALMIYE" ? 0.48f : 0.52f))))));
                    if (ps.AltTur == "BANK" || ps.AltTur == "CIT_CALI")
                    {
                        Bitmap bmp = BinaSpriteGetir(ps.SpriteAnahtari);
                        if (bmp != null)
                        {
                            // 4 kenar: 0=Alt-Sol, 1=Alt-Sağ, 2=Üst-Sağ, 3=Üst-Sol
                            int yon = ((ps.YonNo % 4) + 4) % 4;
                            bool aynala = (yon == 1 || yon == 3);
                            float offR = (yon == 0 || yon == 1) ? 0.72f : 0.28f;
                            float offC = (yon == 1 || yon == 2) ? 0.72f : 0.28f;
                            PointF p = IzometrikNokta(gr + offR, gc + offC, 0f, kokX, kokY);
                            PointF k0 = IzometrikNokta(gr, gc, 0f, kokX, kokY);
                            PointF k1 = IzometrikNokta(gr, gc + 1, 0f, kokX, kokY);
                            PointF k2 = IzometrikNokta(gr + 1, gc + 1, 0f, kokX, kokY);
                            PointF k3 = IzometrikNokta(gr + 1, gc, 0f, kokX, kokY);
                            float wKaro = Math.Max(Math.Max(k0.X, k1.X), Math.Max(k2.X, k3.X)) - Math.Min(Math.Min(k0.X, k1.X), Math.Min(k2.X, k3.X));
                            float hedefW = wKaro * carpan;
                            float hedefH = hedefW * ((float)bmp.Height / bmp.Width);

                            InterpolationMode eskiInterp = g.InterpolationMode;
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            if (aynala)
                            {
                                GraphicsState st = g.Save();
                                g.TranslateTransform(p.X, p.Y);
                                g.ScaleTransform(-1f, 1f);
                                g.DrawImage(bmp, -hedefW * 0.5f, -hedefH * 0.85f, hedefW, hedefH);
                                g.Restore(st);
                            }
                            else
                            {
                                g.DrawImage(bmp, p.X - hedefW * 0.5f, p.Y - hedefH * 0.85f, hedefW, hedefH);
                            }
                            g.InterpolationMode = eskiInterp;
                        }
                    }
                    else
                    {
                        GercekciBinaSpriteCiz(g, ps.SpriteAnahtari, y, gr, gc, kokX, kokY, carpan);
                    }
                }
                else if (y is RuzgarTurbini)
                {
                    RuzgarTurbiniCiz(g, motor, (RuzgarTurbini)y, gr, gc, kokX, kokY);
                }
                else if (y is SanayiTesisi)
                {
                    binaOlcekAktif = false;
                    if (!GercekciBinaSpriteCiz(g, "fabrika", y, gr, gc, kokX, kokY, 1.05f))
                    {
                        binaOlcekAktif = true;
                        GorselFabrikaCiz(g, y, gr, gc, kokX, kokY);
                    }
                }
                else if (y is AskeriKomutanlik)
                {
                    binaOlcekAktif = false;
                    if (!GercekciBinaSpriteCiz(g, "askeri", y, gr, gc, kokX, kokY, 1.05f))
                    {
                        binaOlcekAktif = true;
                        GorselAskeriUsCiz(g, y, gr, gc, kokX, kokY);
                    }
                }
                else if (y is PluginYapi)
                {
                    PluginYapiCiz(g, (PluginYapi)y, gr, gc, kokX, kokY);
                }
            }
            finally
            {
                binaOlcekAktif = false;
            }

            // Yol bağlantısı yoksa uyarı rozeti göster (binanın tam merkezinin üstünde!)
            if (!y.InsaatHalindeMi && !motor.YapiYolaBagliMi(y) && Zoom >= 0.48f)
            {
                float uyariZ = BinaEfektifYuksekligi(y) + 16f;
                PointF uNokta = IzometrikNokta(gr + y.BoyutSatir * 0.5f, gc + y.BoyutSutun * 0.5f, uyariZ, kokX, kokY);
                bool yanipSon = (AnimasyonAdimi / 6) % 2 == 0;
                using (Font uf = new Font("Segoe UI", 7F, FontStyle.Bold))
                using (Brush uArka = new SolidBrush(yanipSon ? Color.FromArgb(225, 192, 57, 43) : Color.FromArgb(225, 211, 84, 0)))
                {
                    string uMetin = "YOL YOK!";
                    SizeF boy = g.MeasureString(uMetin, uf);
                    RectangleF uKutu = new RectangleF(uNokta.X - boy.Width / 2 - 4, uNokta.Y - boy.Height, boy.Width + 8, boy.Height + 2);
                    g.FillRectangle(uArka, uKutu);
                    g.DrawString(uMetin, uf, Brushes.White, uKutu.X + 4, uKutu.Y + 1);
                }
            }

            // Suya bağlı olmayan bina için küçük kırmızı üstü çizili su damlası uyarı ikonu
            if (!y.InsaatHalindeMi && !y.SuyaBagliMi && !(y is SuPompasi) && !(y is SehirParki) && !(y is TrafoMerkezi) && !(y is PeyzajSusu) && !(y is RuzgarTurbini) && Zoom >= 0.55f)
            {
                float ikonZ = BinaYuksekligiGetir(y) + 6f;
                PointF ik = IzometrikNokta(gr + y.BoyutSatir * 0.5f, gc + y.BoyutSutun * 0.5f, ikonZ, kokX, kokY);
                float rI = Math.Max(5.5f, 7.0f * Zoom);

                using (SolidBrush arka = new SolidBrush(Color.FromArgb(215, 15, 23, 42)))
                using (Pen cerceve = new Pen(Color.FromArgb(245, 239, 68, 68), Math.Max(1.1f, 1.5f * Zoom)))
                using (SolidBrush damla = new SolidBrush(Color.FromArgb(245, 56, 189, 248)))
                using (Pen cizgi = new Pen(Color.FromArgb(255, 239, 68, 68), Math.Max(1.2f, 1.7f * Zoom)))
                {
                    g.FillEllipse(arka, ik.X - rI, ik.Y - rI, rI * 2f, rI * 2f);
                    g.DrawEllipse(cerceve, ik.X - rI, ik.Y - rI, rI * 2f, rI * 2f);

                    PointF[] damlaYol = new PointF[]
                    {
                        new PointF(ik.X, ik.Y - rI * 0.58f),
                        new PointF(ik.X + rI * 0.42f, ik.Y + rI * 0.08f),
                        new PointF(ik.X, ik.Y + rI * 0.52f),
                        new PointF(ik.X - rI * 0.42f, ik.Y + rI * 0.08f)
                    };
                    g.FillPolygon(damla, damlaYol);
                    g.DrawLine(cizgi, ik.X - rI * 0.62f, ik.Y + rI * 0.62f, ik.X + rI * 0.62f, ik.Y - rI * 0.62f);
                }
            }

            if (y.Dayaniklilik < 100 || seciliMi)
            {
                float tepeZ = BinaEfektifYuksekligi(y) + 12f;
                PointF rozet = IzometrikNokta(gr + y.BoyutSatir * 0.5f, gc + y.BoyutSutun * 0.5f, tepeZ, kokX, kokY);

                int barW = Math.Max(24, (int)(36 * Zoom));
                int barH = 5;
                int bx = (int)rozet.X - barW / 2;
                int by = (int)rozet.Y;

                g.FillRectangle(Brushes.Black, bx - 1, by - 1, barW + 2, barH + 2);
                Color canRenk = y.Dayaniklilik > 60 ? Color.LimeGreen : (y.Dayaniklilik > 30 ? Color.Orange : Color.Red);
                using (Brush cb = new SolidBrush(canRenk))
                {
                    g.FillRectangle(cb, bx, by, (int)(barW * (y.Dayaniklilik / 100.0)), barH);
                }

                if (seciliMi && Zoom >= 0.55f)
                {
                    using (Font f = new Font("Segoe UI", 8F, FontStyle.Bold))
                    using (Brush arka = new SolidBrush(Color.FromArgb(205, 15, 23, 42)))
                    {
                        string etiket = string.Format("{0} (Sv.{1})", y.KisaEtiket, y.Seviye);
                        SizeF boy = g.MeasureString(etiket, f);
                        RectangleF kutu = new RectangleF(rozet.X - boy.Width / 2 - 4, by - boy.Height - 4, boy.Width + 8, boy.Height + 2);
                        g.FillRectangle(arka, kutu);
                        g.DrawString(etiket, f, Brushes.Gold, kutu.X + 4, kutu.Y + 1);
                    }
                }
            }
        }

        /// <summary>
        /// GÖRSEL 1: Tek Katlı Müstakil Ev (Apartmandan belirgin şekilde daha küçük ölçekli)
        /// Bazı parsellerde kalan alan doğal boş kalır, bazılarında minimal ahşap çitli bahçe bulunur.
        /// </summary>
        private void Gorsel1TekKatliEvCiz(Graphics g, int gr, int gc, float kokX, float kokY, int dr, int dc)
        {
            bool citliBahceVar = (ParselHash(dr, dc, 31) % 2 == 0);

            // Bazı parsellerde evin kalan kısmında minimal çitli bahçe
            if (citliBahceVar)
            {
                // Hafif bakımlı çim zemin vurgusu
                PointF[] bahceZemin = new PointF[]
                {
                    IzometrikNokta(gr + 0.08f, gc + 0.08f, 0.15f, kokX, kokY),
                    IzometrikNokta(gr + 0.08f, gc + 0.92f, 0.15f, kokX, kokY),
                    IzometrikNokta(gr + 0.92f, gc + 0.92f, 0.15f, kokX, kokY),
                    IzometrikNokta(gr + 0.92f, gc + 0.08f, 0.15f, kokX, kokY)
                };
                using (Brush bz = new SolidBrush(Color.FromArgb(65, 134, 198, 92)))
                {
                    g.FillPolygon(bz, bahceZemin);
                }

                // Minimal ahşap/bej bahçe çitleri (sadece sağ ve ön açık sınır)
                using (Pen citPen = new Pen(Color.FromArgb(196, 162, 118), Math.Max(1.1f, 1.5f * Zoom)))
                using (Pen direkPen = new Pen(Color.FromArgb(148, 112, 74), Math.Max(1.2f, 1.7f * Zoom)))
                {
                    // Arka-sağ kenar çiti
                    PointF cA1 = IzometrikNokta(gr + 0.10f, gc + 0.90f, 0.2f, kokX, kokY);
                    PointF cA2 = IzometrikNokta(gr + 0.90f, gc + 0.90f, 0.2f, kokX, kokY);
                    PointF cA1U = IzometrikNokta(gr + 0.10f, gc + 0.90f, 3.2f, kokX, kokY);
                    PointF cA2U = IzometrikNokta(gr + 0.90f, gc + 0.90f, 3.2f, kokX, kokY);
                    g.DrawLine(citPen, cA1U, cA2U);
                    for (float t = 0f; t <= 1.0f; t += 0.25f)
                    {
                        float rr = gr + 0.10f + t * 0.80f;
                        g.DrawLine(direkPen, IzometrikNokta(rr, gc + 0.90f, 0.2f, kokX, kokY),
                            IzometrikNokta(rr, gc + 0.90f, 3.8f, kokX, kokY));
                    }

                    // Ön kenar çiti (giriş için ortada küçük açıklık)
                    PointF o1 = IzometrikNokta(gr + 0.90f, gc + 0.10f, 3.2f, kokX, kokY);
                    PointF o2 = IzometrikNokta(gr + 0.90f, gc + 0.42f, 3.2f, kokX, kokY);
                    PointF o3 = IzometrikNokta(gr + 0.90f, gc + 0.62f, 3.2f, kokX, kokY);
                    PointF o4 = IzometrikNokta(gr + 0.90f, gc + 0.90f, 3.2f, kokX, kokY);
                    g.DrawLine(citPen, o1, o2);
                    g.DrawLine(citPen, o3, o4);
                    float[] direkC = new float[] { 0.10f, 0.26f, 0.42f, 0.62f, 0.76f, 0.90f };
                    foreach (float dcPos in direkC)
                    {
                        g.DrawLine(direkPen, IzometrikNokta(gr + 0.90f, gc + dcPos, 0.2f, kokX, kokY),
                            IzometrikNokta(gr + 0.90f, gc + dcPos, 3.8f, kokX, kokY));
                    }

                    // Sol kenar kısa çit
                    g.DrawLine(citPen, IzometrikNokta(gr + 0.10f, gc + 0.10f, 3.2f, kokX, kokY),
                        IzometrikNokta(gr + 0.90f, gc + 0.10f, 3.2f, kokX, kokY));
                    for (float t = 0f; t <= 1.0f; t += 0.33f)
                    {
                        float rr = gr + 0.10f + t * 0.80f;
                        g.DrawLine(direkPen, IzometrikNokta(rr, gc + 0.10f, 0.2f, kokX, kokY),
                            IzometrikNokta(rr, gc + 0.10f, 3.8f, kokX, kokY));
                    }
                }

                // Bahçe köşesinde minimal çalı
                LowPolyCaliCiz(g, kokX, kokY, gr + 0.32f, gc + 0.78f, 0.56f);
                if (ParselHash(dr, dc, 37) % 2 == 0)
                {
                    LowPolyCaliCiz(g, kokX, kokY, gr + 0.74f, gc + 0.76f, 0.48f);
                }
            }

            // Daha küçük ve orantılı tek katlı ev gövdesi (parselin bir köşesinde ferah durur)
            float r0 = gr + 0.16f, r1 = gr + 0.60f;
            float c0 = gc + 0.16f, c1 = gc + 0.62f;

            // 1) Gri taş subasman
            IzometrikKutuCiz(g, kokX, kokY, r0 - 0.015f, c0 - 0.015f, r1 + 0.015f, c1 + 0.015f, 0f, 1.4f,
                Color.FromArgb(203, 210, 216), Color.FromArgb(176, 184, 190), Color.FromArgb(144, 154, 162));

            // 2) Sıcak krem/bej ev duvarları (alçak tek kat yüksekliği)
            float duvarUstZ = 9.5f;
            IzometrikKutuCiz(g, kokX, kokY, r0, c0, r1, c1, 1.4f, duvarUstZ,
                Color.FromArgb(245, 232, 210), Color.FromArgb(244, 228, 202), Color.FromArgb(198, 210, 204));

            // 3) Ön sol cephe: Ahşap kapı, taş basamak, kiremit sundurma ve pencereler
            if (Zoom >= 0.48f)
            {
                Color camRenk = (aktifGunZamani == GunZamani.Gece)
                    ? Color.FromArgb(254, 240, 138)
                    : Color.FromArgb(110, 148, 162);

                IzometrikKutuCiz(g, kokX, kokY, r1, c0 + 0.16f, r1 + 0.06f, c0 + 0.30f, 0f, 1.2f,
                    Color.FromArgb(214, 218, 222), Color.FromArgb(186, 192, 198), Color.FromArgb(154, 162, 170));

                using (Brush kapiFirca = new SolidBrush(Color.FromArgb(198, 146, 98)))
                using (Brush camFirca = new SolidBrush(camRenk))
                using (Pen cerceve = new Pen(Color.FromArgb(224, 208, 184), 1.2f))
                {
                    PointF[] kapi = new PointF[]
                    {
                        IzometrikNokta(r1 + 0.005f, c0 + 0.18f, 6.8f, kokX, kokY),
                        IzometrikNokta(r1 + 0.005f, c0 + 0.28f, 6.8f, kokX, kokY),
                        IzometrikNokta(r1 + 0.005f, c0 + 0.28f, 1.4f, kokX, kokY),
                        IzometrikNokta(r1 + 0.005f, c0 + 0.18f, 1.4f, kokX, kokY)
                    };
                    g.FillPolygon(kapiFirca, kapi);
                    g.DrawPolygon(cerceve, kapi);

                    PointF[] pSol = new PointF[]
                    {
                        IzometrikNokta(r1 + 0.005f, c0 + 0.05f, 7.0f, kokX, kokY),
                        IzometrikNokta(r1 + 0.005f, c0 + 0.14f, 7.0f, kokX, kokY),
                        IzometrikNokta(r1 + 0.005f, c0 + 0.14f, 3.6f, kokX, kokY),
                        IzometrikNokta(r1 + 0.005f, c0 + 0.05f, 3.6f, kokX, kokY)
                    };
                    PointF[] pSag = new PointF[]
                    {
                        IzometrikNokta(r1 + 0.005f, c0 + 0.32f, 7.0f, kokX, kokY),
                        IzometrikNokta(r1 + 0.005f, c0 + 0.41f, 7.0f, kokX, kokY),
                        IzometrikNokta(r1 + 0.005f, c0 + 0.41f, 3.6f, kokX, kokY),
                        IzometrikNokta(r1 + 0.005f, c0 + 0.32f, 3.6f, kokX, kokY)
                    };
                    g.FillPolygon(camFirca, pSol); g.DrawPolygon(cerceve, pSol);
                    g.FillPolygon(camFirca, pSag); g.DrawPolygon(cerceve, pSag);

                    // Sağ yan duvar penceresi
                    PointF[] pYan = new PointF[]
                    {
                        IzometrikNokta(r0 + 0.16f, c1 + 0.005f, 7.0f, kokX, kokY),
                        IzometrikNokta(r0 + 0.28f, c1 + 0.005f, 7.0f, kokX, kokY),
                        IzometrikNokta(r0 + 0.28f, c1 + 0.005f, 3.6f, kokX, kokY),
                        IzometrikNokta(r0 + 0.16f, c1 + 0.005f, 3.6f, kokX, kokY)
                    };
                    g.FillPolygon(camFirca, pYan);
                    g.DrawPolygon(cerceve, pYan);
                }

                // Kapı üstü küçük kiremit sundurma
                IzometrikKutuCiz(g, kokX, kokY, r1, c0 + 0.16f, r1 + 0.08f, c0 + 0.30f, 6.8f, 7.8f,
                    Color.FromArgb(228, 132, 104), Color.FromArgb(214, 114, 88), Color.FromArgb(184, 94, 70));
            }

            // 4) Üçgen Ön Alınlıklı Kiremit Beşik Çatı + Şömine Bacası
            float cm = (c0 + c1) * 0.5f;
            float mahyaZ = 15.2f;

            PointF[] onAlinlik = new PointF[]
            {
                IzometrikNokta(r1, c0, duvarUstZ, kokX, kokY),
                IzometrikNokta(r1, cm, mahyaZ - 0.3f, kokX, kokY),
                IzometrikNokta(r1, c1, duvarUstZ, kokX, kokY)
            };
            using (Brush alinlikFirca = new SolidBrush(Color.FromArgb(244, 228, 202)))
            {
                g.FillPolygon(alinlikFirca, onAlinlik);
            }

            PointF[] solCatiYamaci = new PointF[]
            {
                IzometrikNokta(r0 - 0.03f, cm, mahyaZ, kokX, kokY),
                IzometrikNokta(r1 + 0.03f, cm, mahyaZ, kokX, kokY),
                IzometrikNokta(r1 + 0.03f, c0 - 0.03f, duvarUstZ - 0.4f, kokX, kokY),
                IzometrikNokta(r0 - 0.03f, c0 - 0.03f, duvarUstZ - 0.4f, kokX, kokY)
            };
            PointF[] sagCatiYamaci = new PointF[]
            {
                IzometrikNokta(r0 - 0.03f, cm, mahyaZ, kokX, kokY),
                IzometrikNokta(r0 - 0.03f, c1 + 0.03f, duvarUstZ - 0.4f, kokX, kokY),
                IzometrikNokta(r1 + 0.03f, c1 + 0.03f, duvarUstZ - 0.4f, kokX, kokY),
                IzometrikNokta(r1 + 0.03f, cm, mahyaZ, kokX, kokY)
            };

            using (Brush catiAcik = new SolidBrush(Color.FromArgb(224, 128, 100)))
            using (Brush catiGolge = new SolidBrush(Color.FromArgb(204, 106, 80)))
            using (Pen kiremitCizgi = new Pen(Color.FromArgb(75, 120, 45, 30), 1f))
            {
                g.FillPolygon(catiAcik, solCatiYamaci);
                g.FillPolygon(catiGolge, sagCatiYamaci);
                g.DrawPolygon(kiremitCizgi, solCatiYamaci);
                g.DrawPolygon(kiremitCizgi, sagCatiYamaci);
            }

            // Şömine bacası
            IzometrikKutuCiz(g, kokX, kokY, r0 + 0.10f, cm + 0.05f, r0 + 0.19f, cm + 0.14f, 12.0f, 16.5f,
                Color.FromArgb(236, 220, 196), Color.FromArgb(222, 204, 180), Color.FromArgb(190, 174, 152));
        }

        /// <summary>
        /// GÖRSEL 3: Çok Katlı Apartman
        /// Adaçayı mavisi & krem-bej yatay bantlı katlar, kat arası çıkıntılı silmeler,
        /// ön cephede 3D balkonlar, giriş sundurması ve çatıda fanlı klimalar + çatı kulübesi.
        /// </summary>
        private void Gorsel3CokKatliApartmanCiz(Graphics g, Yapi y, int gr, int gc, float kokX, float kokY)
        {
            int katSayisi = 2 + y.Seviye; // Sv.1 -> 3 kat, Sv.2 -> 4 kat (Görsel 3), Sv.3 -> 5 kat
            float katYuk = 8.4f;
            float r0 = gr + 0.16f, r1 = gr + 0.80f;
            float c0 = gc + 0.14f, c1 = gc + 0.86f;

            // Gri subasman
            IzometrikKutuCiz(g, kokX, kokY, r0 - 0.02f, c0 - 0.02f, r1 + 0.02f, c1 + 0.02f, 0f, 2.0f,
                Color.FromArgb(194, 204, 210), Color.FromArgb(172, 182, 188), Color.FromArgb(142, 152, 158));

            float z = 2.0f;
            for (int k = 0; k < katSayisi; k++)
            {
                bool maviKat = (k == 0 || k == katSayisi - 1);
                Color solRenk = maviKat ? Color.FromArgb(124, 168, 176) : Color.FromArgb(218, 224, 200);
                Color sagRenk = maviKat ? Color.FromArgb(96, 140, 148) : Color.FromArgb(188, 196, 172);
                Color ustRenk = Color.FromArgb(232, 238, 220);

                IzometrikKutuCiz(g, kokX, kokY, r0, c0, r1, c1, z, z + katYuk, ustRenk, solRenk, sagRenk);

                // Kat pencereleri
                CephePencereleriCiz(g, kokX, kokY, r0, c0, r1, c1, z - 1.5f, z + katYuk + 1.0f,
                    1, 3, Color.FromArgb(88, 118, 132));

                // Kat arası krem silme (korniş)
                IzometrikKutuCiz(g, kokX, kokY, r0 - 0.015f, c0 - 0.015f, r1 + 0.015f, c1 + 0.015f,
                    z + katYuk - 0.9f, z + katYuk + 0.3f,
                    Color.FromArgb(238, 242, 226), Color.FromArgb(224, 230, 212), Color.FromArgb(196, 204, 186));

                // Üst katlarda ön cephe sol ve sağ 3D çıkıntılı balkonlar!
                if (k > 0 && Zoom >= 0.48f)
                {
                    IzometrikKutuCiz(g, kokX, kokY, r1, c0 + 0.04f, r1 + 0.07f, c0 + 0.22f, z + 0.2f, z + 3.2f,
                        Color.FromArgb(236, 240, 224), Color.FromArgb(222, 228, 210), Color.FromArgb(192, 198, 180));
                    IzometrikKutuCiz(g, kokX, kokY, r1, c1 - 0.22f, r1 + 0.07f, c1 - 0.04f, z + 0.2f, z + 3.2f,
                        Color.FromArgb(236, 240, 224), Color.FromArgb(222, 228, 210), Color.FromArgb(192, 198, 180));
                }

                z += katYuk;
            }

            // Zemin kat krem giriş sundurması
            if (Zoom >= 0.48f)
            {
                IzometrikKutuCiz(g, kokX, kokY, r1, c0 + 0.26f, r1 + 0.10f, c0 + 0.46f, 0f, 1.8f,
                    Color.FromArgb(216, 222, 210), Color.FromArgb(192, 198, 186), Color.FromArgb(164, 170, 158));
                IzometrikKutuCiz(g, kokX, kokY, r1, c0 + 0.25f, r1 + 0.10f, c0 + 0.47f, 7.6f, 8.8f,
                    Color.FromArgb(238, 242, 226), Color.FromArgb(220, 226, 208), Color.FromArgb(192, 198, 180));
            }

            // Çatı düz terası + 2 adet fanlı klima ünitesi + çatı çıkış kulübesi
            IzometrikKutuCiz(g, kokX, kokY, r0 + 0.04f, c0 + 0.04f, r1 - 0.04f, c1 - 0.04f, z, z + 1.2f,
                Color.FromArgb(204, 214, 198), Color.FromArgb(188, 196, 180), Color.FromArgb(168, 176, 160));

            // Çatı çıkış kulübesi
            IzometrikKutuCiz(g, kokX, kokY, r0 + 0.14f, c1 - 0.32f, r0 + 0.34f, c1 - 0.12f, z + 1.2f, z + 6.8f,
                Color.FromArgb(238, 242, 226), Color.FromArgb(218, 224, 204), Color.FromArgb(186, 194, 174));

            // 2 adet fanlı klima dış ünitesi
            IzometrikKutuCiz(g, kokX, kokY, r0 + 0.18f, c0 + 0.14f, r0 + 0.32f, c0 + 0.28f, z + 1.2f, z + 3.8f,
                Color.FromArgb(226, 232, 228), Color.FromArgb(198, 206, 202), Color.FromArgb(168, 176, 172));
            IzometrikKutuCiz(g, kokX, kokY, r0 + 0.36f, c0 + 0.14f, r0 + 0.50f, c0 + 0.28f, z + 1.2f, z + 3.8f,
                Color.FromArgb(226, 232, 228), Color.FromArgb(198, 206, 202), Color.FromArgb(168, 176, 172));
        }

        /// <summary>
        /// GÖRSEL 2: İtfaiye Merkezi
        /// Arka-sol koyu gri 112/911 siren kulesi + kırmızı çatı tablası,
        /// Sol-ön 2 katlı kırmızı ana bina + mavi yatay bant camlar + koyu düz çatı,
        /// Sağ garaj bloğu + kamyon görevde değilken garaj önünde hazır bekleyen 3D İtfaiye Kamyonu!
        /// </summary>
        private void Gorsel2ItfaiyeMerkeziCiz(Graphics g, SehirMotoru motor, Yapi y, int gr, int gc, float kokX, float kokY)
        {
            // 1) Arka-sol yüksek gri-füme 112 Kulesi
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.08f, gc + 0.08f, gr + 0.34f, gc + 0.34f, 0f, 31f,
                Color.FromArgb(108, 112, 118), Color.FromArgb(94, 98, 104), Color.FromArgb(74, 78, 84));
            // Kule mat tuğla çatı tablası
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.05f, gc + 0.05f, gr + 0.37f, gc + 0.37f, 31f, 33.5f,
                Color.FromArgb(156, 72, 62), Color.FromArgb(142, 60, 52), Color.FromArgb(116, 48, 42));
            // Kule üstü siren hoparlörü
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.16f, gc + 0.16f, gr + 0.26f, gc + 0.26f, 33.5f, 36.5f,
                Color.FromArgb(196, 200, 206), Color.FromArgb(168, 174, 180), Color.FromArgb(132, 138, 146));

            if (Zoom >= 0.55f)
            {
                PointF kuleYazi = IzometrikNokta(gr + 0.35f, gc + 0.14f, 26f, kokX, kokY);
                using (Font kf = new Font("Segoe UI", Math.Max(6f, 7.5f * Zoom), FontStyle.Bold))
                {
                    g.DrawString("112", kf, Brushes.White, kuleYazi);
                }
            }

            // 2) Sağ yan garaj bloğu
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.14f, gc + 0.46f, gr + 0.76f, gc + 0.92f, 0f, 15.5f,
                Color.FromArgb(88, 92, 98), Color.FromArgb(146, 132, 118), Color.FromArgb(124, 110, 96));
            // Garaj düz çatı beton parapet bordürü
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.13f, gc + 0.45f, gr + 0.77f, gc + 0.93f, 15.5f, 17.0f,
                Color.FromArgb(82, 86, 92), Color.FromArgb(182, 186, 190), Color.FromArgb(154, 158, 164));
            // Mat tuğla kırmızı garaj kapısı
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.72f, gc + 0.52f, gr + 0.77f, gc + 0.86f, 0f, 13.0f,
                Color.FromArgb(142, 58, 50), Color.FromArgb(136, 54, 46), Color.FromArgb(108, 42, 36));

            // 3) Sol-ön 2 katlı mat tuğla ana itfaiye binası
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.28f, gc + 0.12f, gr + 0.86f, gc + 0.54f, 0f, 22.5f,
                Color.FromArgb(84, 88, 94), Color.FromArgb(148, 62, 54), Color.FromArgb(120, 48, 42));
            // Beton parapet + koyu çatı
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.27f, gc + 0.11f, gr + 0.87f, gc + 0.55f, 22.5f, 24.0f,
                Color.FromArgb(78, 82, 88), Color.FromArgb(186, 190, 194), Color.FromArgb(158, 162, 168));
            // Yatay koyu cam bant pencereler
            CephePencereleriCiz(g, kokX, kokY, gr + 0.28f, gc + 0.12f, gr + 0.86f, gc + 0.54f, 3f, 22f,
                2, 3, Color.FromArgb(92, 118, 138));
            // Çatı fan kutusu
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.48f, gc + 0.26f, gr + 0.64f, gc + 0.40f, 24.0f, 26.2f,
                Color.FromArgb(226, 232, 240), Color.FromArgb(194, 204, 214), Color.FromArgb(156, 166, 178));

            // 4) İtfaiye kamyonu yangın görevinde değilse garaj önünde hazır park halinde görünür!
            if (motor.MerkezAraciGarajdaMi(y))
            {
                PrototipAracCiz(g, kokX, kokY, gr + 0.82f, gc + 0.72f, "ITFAIYE", false);
            }
        }

        /// <summary>
        /// GÖRSEL 4: Polis Merkezi
        /// Krem-beyaz L-tipi gövde, mavi parapet şeritleri, 2. kat geniş koyu cam cephe,
        /// üstte altın kalkan rozeti + POLİS tabelası, çatıda sekizgen H helikopter pisti!
        /// </summary>
        private void Gorsel4PolisMerkeziCiz(Graphics g, SehirMotoru motor, Yapi y, int gr, int gc, float kokX, float kokY)
        {
            float anaUst = 25.0f + (y.Seviye - 1) * 4.0f;

            // 1) Sağ yan tek katlı ek kanat
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.22f, gc + 0.52f, gr + 0.84f, gc + 0.90f, 0f, 12.5f,
                Color.FromArgb(218, 226, 234), Color.FromArgb(242, 238, 232), Color.FromArgb(214, 210, 204));
            // Sağ kanat mavi parapet şeridi
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.21f, gc + 0.51f, gr + 0.85f, gc + 0.91f, 12.5f, 14.3f,
                Color.FromArgb(52, 132, 198), Color.FromArgb(37, 116, 184), Color.FromArgb(26, 90, 148));

            // 2) Sol-ön 2 katlı yüksek ana polis bloğu
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.16f, gc + 0.12f, gr + 0.84f, gc + 0.58f, 0f, anaUst,
                Color.FromArgb(228, 234, 240), Color.FromArgb(246, 242, 236), Color.FromArgb(218, 214, 208));

            // Orta kat mavi kuşak ve en üst kalın mavi parapet alınlığı
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.15f, gc + 0.11f, gr + 0.85f, gc + 0.59f, 12.5f, 14.2f,
                Color.FromArgb(52, 132, 198), Color.FromArgb(37, 116, 184), Color.FromArgb(26, 90, 148));
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.14f, gc + 0.10f, gr + 0.86f, gc + 0.60f, anaUst, anaUst + 3.2f,
                Color.FromArgb(58, 142, 210), Color.FromArgb(37, 116, 184), Color.FromArgb(26, 90, 148));

            // 2. kat büyük koyu füme cam cephe
            CephePencereleriCiz(g, kokX, kokY, gr + 0.16f, gc + 0.12f, gr + 0.84f, gc + 0.58f, 13.5f, anaUst,
                1, 3, Color.FromArgb(68, 78, 92));

            // Zemin kat mavi giriş sundurması
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.84f, gc + 0.22f, gr + 0.93f, gc + 0.46f, 8.8f, 10.0f,
                Color.FromArgb(62, 148, 216), Color.FromArgb(37, 116, 184), Color.FromArgb(26, 90, 148));

            // 3) Çatıda H Helikopter Pisti + Alınlıkta Altın Kalkan Rozeti ve "POLİS" Tabelası
            if (Zoom >= 0.52f)
            {
                PointF heli = IzometrikNokta(gr + 0.48f, gc + 0.35f, anaUst + 3.4f, kokX, kokY);
                float hr = 8.5f * Zoom;
                using (Brush hArka = new SolidBrush(Color.FromArgb(241, 245, 249)))
                using (Pen hKenar = new Pen(Color.FromArgb(37, 116, 184), Math.Max(1.4f, 2f * Zoom)))
                {
                    g.FillEllipse(hArka, heli.X - hr, heli.Y - hr * 0.52f, hr * 2f, hr * 1.04f);
                    g.DrawEllipse(hKenar, heli.X - hr, heli.Y - hr * 0.52f, hr * 2f, hr * 1.04f);
                    g.DrawLine(hKenar, heli.X - hr * 0.35f, heli.Y - hr * 0.25f, heli.X - hr * 0.35f, heli.Y + hr * 0.25f);
                    g.DrawLine(hKenar, heli.X + hr * 0.35f, heli.Y - hr * 0.25f, heli.X + hr * 0.35f, heli.Y + hr * 0.25f);
                    g.DrawLine(hKenar, heli.X - hr * 0.35f, heli.Y, heli.X + hr * 0.35f, heli.Y);
                }

                // Altın kalkan rozeti + POLİS yazısı
                PointF tabela = IzometrikNokta(gr + 0.86f, gc + 0.14f, anaUst + 2.8f, kokX, kokY);
                float kr = 4.2f * Zoom;
                g.FillEllipse(Brushes.Gold, tabela.X - kr, tabela.Y - kr, kr * 2f, kr * 2.2f);
                using (Font pf = new Font("Segoe UI", Math.Max(5.8f, 7.2f * Zoom), FontStyle.Bold))
                {
                    g.DrawString("POLİS", pf, Brushes.White, tabela.X + kr + 1f, tabela.Y - kr * 0.7f);
                }
            }

            // 4) Polis aracı park halinde çizilmez; devriyeye çıktığında doğrudan yolda belirir.
        }

        /// <summary>
        /// GÖRSEL: Hastane (SaglikVeEgitimMerkezi)
        /// Koyu asfalt avlu, krem-beyaz L/U kanatlı bina, mor-gri parapet çatı bordürü,
        /// ön ortada kırmızı kule + büyük kırmızı (+) artı + turkuaz HASTANE tabelası + çatıda H helikopter pisti.
        /// </summary>
        private void GorselHastaneCiz(Graphics g, Yapi y, int gr, int gc, float kokX, float kokY)
        {
            float h = 21.0f + (y.Seviye - 1) * 4.0f;

            // 1) Koyu asfalt giriş avlusu
            PointF[] avlu = new PointF[]
            {
                IzometrikNokta(gr + 0.08f, gc + 0.08f, 0.25f, kokX, kokY),
                IzometrikNokta(gr + 0.08f, gc + 0.92f, 0.25f, kokX, kokY),
                IzometrikNokta(gr + 0.92f, gc + 0.92f, 0.25f, kokX, kokY),
                IzometrikNokta(gr + 0.92f, gc + 0.08f, 0.25f, kokX, kokY)
            };
            using (Brush asfalt = new SolidBrush(Color.FromArgb(62, 60, 62)))
            {
                g.FillPolygon(asfalt, avlu);
            }

            // 2) Gri subasman
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.14f, gc + 0.14f, gr + 0.84f, gc + 0.86f, 0f, 2.2f,
                Color.FromArgb(182, 184, 188), Color.FromArgb(156, 158, 162), Color.FromArgb(128, 130, 136));

            // 3) Arka-sağ yüksek ana blok (üzerinde H helikopter pisti ve klima bulunan kısım)
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.14f, gc + 0.34f, gr + 0.62f, gc + 0.84f, 2.2f, h + 3.0f,
                Color.FromArgb(245, 240, 224), Color.FromArgb(238, 234, 220), Color.FromArgb(208, 204, 188));
            // Gri-mor parapet bordür
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.13f, gc + 0.33f, gr + 0.63f, gc + 0.85f, h + 3.0f, h + 5.2f,
                Color.FromArgb(156, 152, 168), Color.FromArgb(136, 132, 148), Color.FromArgb(112, 108, 124));

            // 4) Sol ve sağ ön krem kanatlar
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.24f, gc + 0.14f, gr + 0.82f, gc + 0.82f, 2.2f, h,
                Color.FromArgb(62, 58, 60), Color.FromArgb(246, 242, 228), Color.FromArgb(214, 210, 196));
            // Kanat üstü gri-mor parapet
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.23f, gc + 0.13f, gr + 0.83f, gc + 0.83f, h, h + 2.2f,
                Color.FromArgb(164, 160, 174), Color.FromArgb(142, 138, 154), Color.FromArgb(118, 114, 130));

            // Çok bölmeli turkuaz pencereler
            Color camRenk = (aktifGunZamani == GunZamani.Gece) ? Color.FromArgb(254, 240, 138) : Color.FromArgb(46, 182, 210);
            CephePencereleriCiz(g, kokX, kokY, gr + 0.24f, gc + 0.14f, gr + 0.82f, gc + 0.82f, 4.0f, h - 1.5f,
                2, 3, camRenk);

            // 5) Ön ortada Kırmızı Dikey Giriş Kulesi + Gri Çatı Şapkası
            float kuleUst = h + 6.5f;
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.62f, gc + 0.30f, gr + 0.86f, gc + 0.64f, 0f, kuleUst,
                Color.FromArgb(228, 86, 62), Color.FromArgb(222, 74, 52), Color.FromArgb(186, 56, 38));
            // Kule gri şapkası
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.60f, gc + 0.28f, gr + 0.88f, gc + 0.66f, kuleUst, kuleUst + 2.6f,
                Color.FromArgb(168, 166, 176), Color.FromArgb(144, 142, 152), Color.FromArgb(120, 118, 128));

            // Beyaz orta pano üzerinde büyük KIRMIZI ARTI (+) ve turkuaz camlı çift giriş kapısı
            PointF[] beyazPano = new PointF[]
            {
                IzometrikNokta(gr + 0.862f, gc + 0.36f, kuleUst - 1.2f, kokX, kokY),
                IzometrikNokta(gr + 0.862f, gc + 0.58f, kuleUst - 1.2f, kokX, kokY),
                IzometrikNokta(gr + 0.862f, gc + 0.58f, 10.5f, kokX, kokY),
                IzometrikNokta(gr + 0.862f, gc + 0.36f, 10.5f, kokX, kokY)
            };
            g.FillPolygon(Brushes.White, beyazPano);

            PointF artiM = IzometrikNokta(gr + 0.865f, gc + 0.47f, kuleUst - 5.2f, kokX, kokY);
            using (Pen kirmiziArti = new Pen(Color.FromArgb(225, 58, 42), Math.Max(2.2f, 3.8f * Zoom)))
            {
                float ar = 5.5f * Zoom;
                g.DrawLine(kirmiziArti, artiM.X - ar, artiM.Y, artiM.X + ar, artiM.Y);
                g.DrawLine(kirmiziArti, artiM.X, artiM.Y - ar, artiM.X, artiM.Y + ar);
            }

            // Turkuaz cam giriş kapısı
            PointF[] kapi = new PointF[]
            {
                IzometrikNokta(gr + 0.864f, gc + 0.36f, 9.2f, kokX, kokY),
                IzometrikNokta(gr + 0.864f, gc + 0.58f, 9.2f, kokX, kokY),
                IzometrikNokta(gr + 0.864f, gc + 0.58f, 0.5f, kokX, kokY),
                IzometrikNokta(gr + 0.864f, gc + 0.36f, 0.5f, kokX, kokY)
            };
            using (Brush kb = new SolidBrush(Color.FromArgb(32, 188, 218)))
            {
                g.FillPolygon(kb, kapi);
            }

            // 6) Çatıda Beyaz H Helikopter Pisti ve Klima Ünitesi
            PointF heli = IzometrikNokta(gr + 0.38f, gc + 0.58f, h + 5.6f, kokX, kokY);
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.22f, gc + 0.42f, gr + 0.54f, gc + 0.74f, h + 5.0f, h + 6.4f,
                Color.FromArgb(248, 250, 252), Color.FromArgb(226, 232, 240), Color.FromArgb(198, 206, 214));
            if (Zoom >= 0.48f)
            {
                float hr = 6.0f * Zoom;
                using (Pen hPen = new Pen(Color.FromArgb(34, 184, 214), Math.Max(1.4f, 2.0f * Zoom)))
                {
                    g.DrawLine(hPen, heli.X - hr * 0.45f, heli.Y - hr * 0.35f, heli.X - hr * 0.45f, heli.Y + hr * 0.35f);
                    g.DrawLine(hPen, heli.X + hr * 0.45f, heli.Y - hr * 0.35f, heli.X + hr * 0.45f, heli.Y + hr * 0.35f);
                    g.DrawLine(hPen, heli.X - hr * 0.45f, heli.Y, heli.X + hr * 0.45f, heli.Y);
                }

                // Kırmızı kule üstünde turkuaz "HASTANE" tabelası
                PointF tb = IzometrikNokta(gr + 0.87f, gc + 0.34f, 11.4f, kokX, kokY);
                using (Font tf = new Font("Segoe UI", Math.Max(5.2f, 6.2f * Zoom), FontStyle.Bold))
                using (Brush tbArka = new SolidBrush(Color.FromArgb(46, 196, 222)))
                {
                    SizeF bBoy = g.MeasureString("HASTANE", tf);
                    g.FillRectangle(tbArka, tb.X - 2, tb.Y - 1, bBoy.Width + 2, bBoy.Height);
                    g.DrawString("HASTANE", tf, Brushes.White, tb.X - 1, tb.Y - 1);
                }
            }
        }

        /// <summary>
        /// GÖRSEL: Askeri Üs (AskeriKomutanlik)
        /// Zeytin/haki-kum 2 katlı kalın karargah, eğimli köşe payandaları, ön girişte kum torbası siperler,
        /// sağ yanda kepenkli garaj + klima, çatıda radar çanağı + telsiz anteni + askeri bayrak direği.
        /// </summary>
        private void GorselAskeriUsCiz(Graphics g, Yapi y, int gr, int gc, float kokX, float kokY)
        {
            float h = 23.0f + (y.Seviye - 1) * 4.0f;

            // 1) Sağ yan tek katlı kepenkli askeri araç garajı + çatı klima ünitesi
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.24f, gc + 0.62f, gr + 0.82f, gc + 0.94f, 0f, 12.2f,
                Color.FromArgb(148, 152, 124), Color.FromArgb(174, 174, 140), Color.FromArgb(116, 120, 96));
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.78f, gc + 0.66f, gr + 0.84f, gc + 0.88f, 0.5f, 9.2f,
                Color.FromArgb(132, 134, 118), Color.FromArgb(118, 120, 106), Color.FromArgb(92, 94, 82));
            // Klima kutusu
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.36f, gc + 0.70f, gr + 0.54f, gc + 0.84f, 12.2f, 15.2f,
                Color.FromArgb(182, 184, 158), Color.FromArgb(148, 150, 128), Color.FromArgb(118, 120, 100));

            // 2) Ana 2 katlı kalın betonarme karargah gövdesi
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.14f, gc + 0.12f, gr + 0.82f, gc + 0.68f, 0f, h,
                Color.FromArgb(164, 166, 136), Color.FromArgb(182, 180, 146), Color.FromArgb(132, 134, 106));

            // Üst kalın parapet bordürü
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.12f, gc + 0.10f, gr + 0.84f, gc + 0.70f, h, h + 3.0f,
                Color.FromArgb(156, 158, 128), Color.FromArgb(144, 146, 116), Color.FromArgb(108, 110, 86));

            // Köşe destek payandaları
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.76f, gc + 0.62f, gr + 0.86f, gc + 0.72f, 0f, h - 2.0f,
                Color.FromArgb(148, 150, 120), Color.FromArgb(136, 138, 110), Color.FromArgb(104, 106, 82));
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.76f, gc + 0.08f, gr + 0.86f, gc + 0.18f, 0f, h - 2.0f,
                Color.FromArgb(148, 150, 120), Color.FromArgb(136, 138, 110), Color.FromArgb(104, 106, 82));

            // İnce yatay mazgal pencereler
            Color pencere = (aktifGunZamani == GunZamani.Gece) ? Color.FromArgb(254, 240, 138) : Color.FromArgb(72, 92, 102);
            CephePencereleriCiz(g, kokX, kokY, gr + 0.14f, gc + 0.12f, gr + 0.82f, gc + 0.68f, 11.5f, h - 1.5f,
                1, 3, pencere);

            // Ön koyu metal çift kapı + üst altın yıldız rozeti
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.80f, gc + 0.30f, gr + 0.84f, gc + 0.50f, 0f, 9.5f,
                Color.FromArgb(88, 86, 76), Color.FromArgb(74, 72, 62), Color.FromArgb(56, 54, 46));
            if (Zoom >= 0.48f)
            {
                PointF rozet = IzometrikNokta(gr + 0.84f, gc + 0.40f, 12.2f, kokX, kokY);
                float rr = 3.2f * Zoom;
                g.FillEllipse(Brushes.Gold, rozet.X - rr, rozet.Y - rr, rr * 2f, rr * 2f);
            }

            // 3) Kapı önünde iki taraflı bej kum torbası siper duvarları!
            Color torbaUst = Color.FromArgb(218, 198, 152);
            Color torbaSol = Color.FromArgb(196, 176, 130);
            Color torbaSag = Color.FromArgb(164, 146, 104);
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.82f, gc + 0.08f, gr + 0.94f, gc + 0.28f, 0f, 6.2f, torbaUst, torbaSol, torbaSag);
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.82f, gc + 0.52f, gr + 0.94f, gc + 0.72f, 0f, 6.2f, torbaUst, torbaSol, torbaSag);

            // 4) Çatı çıkış kulübesi + Radar Çanak Anteni + Telsiz Anteni + Bayrak Direği
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.24f, gc + 0.46f, gr + 0.42f, gc + 0.62f, h + 2.8f, h + 9.0f,
                Color.FromArgb(166, 168, 138), Color.FromArgb(152, 154, 124), Color.FromArgb(118, 120, 96));

            // Radar çanak anteni
            PointF radarTaban = IzometrikNokta(gr + 0.30f, gc + 0.26f, h + 3.0f, kokX, kokY);
            float rs = Zoom;
            using (Pen direk = new Pen(Color.FromArgb(118, 120, 96), Math.Max(1.6f, 2.4f * rs)))
            using (Brush canak = new SolidBrush(Color.FromArgb(196, 198, 172)))
            using (Pen canakKenar = new Pen(Color.FromArgb(124, 126, 102), 1.4f))
            {
                g.DrawLine(direk, radarTaban.X, radarTaban.Y, radarTaban.X, radarTaban.Y - 12f * rs);
                g.FillEllipse(canak, radarTaban.X - 9f * rs, radarTaban.Y - 21f * rs, 18f * rs, 14f * rs);
                g.DrawEllipse(canakKenar, radarTaban.X - 9f * rs, radarTaban.Y - 21f * rs, 18f * rs, 14f * rs);
            }

            // İnce telsiz anteni
            PointF anten = IzometrikNokta(gr + 0.66f, gc + 0.56f, h + 3.0f, kokX, kokY);
            using (Pen antenPen = new Pen(Color.FromArgb(204, 206, 180), Math.Max(1.2f, 1.8f * rs)))
            {
                g.DrawLine(antenPen, anten.X, anten.Y, anten.X, anten.Y - 15f * rs);
                g.DrawLine(antenPen, anten.X - 4f * rs, anten.Y - 11f * rs, anten.X + 4f * rs, anten.Y - 11f * rs);
            }

            // Sol köşe dalgalanan bayrak direği
            PointF bayrakDip = IzometrikNokta(gr + 0.72f, gc + 0.16f, h + 3.0f, kokX, kokY);
            using (Pen bDirek = new Pen(Color.FromArgb(108, 110, 88), Math.Max(1.2f, 1.6f * rs)))
            using (Brush bFirca = new SolidBrush(Color.FromArgb(98, 106, 78)))
            {
                g.DrawLine(bDirek, bayrakDip.X, bayrakDip.Y, bayrakDip.X, bayrakDip.Y - 18f * rs);
                float dalga = (float)Math.Sin(AnimasyonAdimi * 0.25) * 1.5f * rs;
                PointF[] bayrak = new PointF[]
                {
                    new PointF(bayrakDip.X, bayrakDip.Y - 18f * rs),
                    new PointF(bayrakDip.X + 10f * rs, bayrakDip.Y - 16f * rs + dalga),
                    new PointF(bayrakDip.X + 10f * rs, bayrakDip.Y - 11f * rs + dalga),
                    new PointF(bayrakDip.X, bayrakDip.Y - 12f * rs)
                };
                g.FillPolygon(bFirca, bayrak);
            }
        }

        /// <summary>
        /// 1x1 Su Kaynağı / Pompa İstasyonu — mavi su tankı, beyaz teknik bina ve turkuaz boru çıkışı.
        /// </summary>
        private void GorselSuPompasiCiz(Graphics g, Yapi y, int gr, int gc, float kokX, float kokY)
        {
            float yuk = 14f + (y.Seviye - 1) * 4f;
            // Beton kaide
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.08f, gc + 0.08f, gr + 0.92f, gc + 0.92f, 0f, 3.0f,
                Color.FromArgb(168, 172, 176), Color.FromArgb(136, 140, 146), Color.FromArgb(104, 108, 114));
            // Gri-beyaz pompa binası
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.14f, gc + 0.14f, gr + 0.56f, gc + 0.84f, 3.0f, yuk,
                Color.FromArgb(194, 198, 202), Color.FromArgb(166, 170, 176), Color.FromArgb(132, 138, 144));
            // Mat çelik mavisi su deposu tankı
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.52f, gc + 0.24f, gr + 0.86f, gc + 0.78f, 3.0f, yuk + 5f,
                Color.FromArgb(88, 136, 168), Color.FromArgb(70, 114, 146), Color.FromArgb(50, 86, 112));
            // Üstte metal su kapağı
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.60f, gc + 0.34f, gr + 0.78f, gc + 0.66f, yuk + 5f, yuk + 7.5f,
                Color.FromArgb(156, 182, 200), Color.FromArgb(124, 152, 172), Color.FromArgb(92, 118, 138));
        }

        /// <summary>
        /// Yüksekliğe bağlı rüzgar hızıyla canlı dönen 3 kanatlı modern low-poly Rüzgar Türbini.
        /// Yüksek sırtlarda (kot 2) ve rüzgarlı havalarda kanatlar çok daha hızlı döner.
        /// </summary>
        private void RuzgarTurbiniCiz(Graphics g, SehirMotoru motor, RuzgarTurbini rt, int gr, int gc, float kokX, float kokY)
        {
            float s = Math.Max(0.28f, Zoom);
            float h = 44.0f + (rt.Seviye - 1) * 6.5f;

            // 1) Beton temel kaide (kot üzerinde tam oturur)
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.24f, gc + 0.24f, gr + 0.76f, gc + 0.76f, 0f, 3.0f,
                Color.FromArgb(208, 216, 226), Color.FromArgb(172, 184, 198), Color.FromArgb(148, 163, 184));

            PointF taban = IzometrikNokta(gr + 0.50f, gc + 0.50f, 2.8f, kokX, kokY);
            PointF tepe = IzometrikNokta(gr + 0.50f, gc + 0.50f, h, kokX, kokY);

            // 2) İncelen beyaz silindirik kule + eko-turkuaz şerit
            float altYariW = 3.9f * s;
            float ustYariW = 2.0f * s;
            PointF[] kule = new PointF[]
            {
                new PointF(taban.X - altYariW, taban.Y),
                new PointF(taban.X + altYariW, taban.Y),
                new PointF(tepe.X + ustYariW, tepe.Y),
                new PointF(tepe.X - ustYariW, tepe.Y)
            };
            Color kuleAcik = (motor.MevcutGunZamani == GunZamani.Gece) ? Color.FromArgb(156, 174, 194) : Color.FromArgb(241, 245, 249);
            Color kuleGolge = (motor.MevcutGunZamani == GunZamani.Gece) ? Color.FromArgb(108, 126, 146) : Color.FromArgb(203, 213, 225);
            using (LinearGradientBrush kb = new LinearGradientBrush(
                new RectangleF(taban.X - altYariW - 1f, tepe.Y - 1f, altYariW * 2f + 2f, Math.Max(4f, taban.Y - tepe.Y + 2f)),
                kuleAcik, kuleGolge, LinearGradientMode.Horizontal))
            using (Pen kp = new Pen(Color.FromArgb(110, 100, 116, 139), Math.Max(0.7f, 0.9f * s)))
            {
                g.FillPolygon(kb, kule);
                g.DrawPolygon(kp, kule);
            }

            // Eko-turkuaz orta-üst halkası
            float bY1 = tepe.Y + (taban.Y - tepe.Y) * 0.14f;
            float bY2 = tepe.Y + (taban.Y - tepe.Y) * 0.22f;
            float bW = ustYariW + (altYariW - ustYariW) * 0.18f;
            using (Brush ekoB = new SolidBrush(Color.FromArgb(14, 165, 233)))
            {
                g.FillRectangle(ekoB, tepe.X - bW, bY1, bW * 2f, Math.Max(1.8f, bY2 - bY1));
            }

            // 3) Rotor gövdesi (nacelle)
            float nacW = 8.4f * s;
            float nacH = 5.0f * s;
            using (Brush nb = new SolidBrush(kuleAcik))
            using (Pen np = new Pen(Color.FromArgb(100, 116, 139), Math.Max(0.8f, 1.0f * s)))
            {
                g.FillEllipse(nb, tepe.X - nacW * 0.55f, tepe.Y - nacH * 0.5f, nacW, nacH);
                g.DrawEllipse(np, tepe.X - nacW * 0.55f, tepe.Y - nacH * 0.5f, nacW, nacH);
            }

            // Gece/akşam tepe ikaz ışığı
            if (motor.MevcutGunZamani != GunZamani.Gunduz && ((AnimasyonAdimi / 5 + rt.Satir) % 2 == 0))
            {
                using (Brush isikB = new SolidBrush(Color.FromArgb(239, 68, 68)))
                {
                    g.FillEllipse(isikB, tepe.X - 1.8f * s, tepe.Y - nacH * 0.5f - 2.4f * s, 3.6f * s, 3.6f * s);
                }
            }

            // 4) Canlı dönen 3 kanat — hız doğrudan yerel rüzgar çarpanıyla orantılı!
            double ruzgarHizi = Math.Max(0.35, rt.YerelRuzgarCarpani);
            double faz = ((rt.Satir * 13 + rt.Sutun * 7) % 10) * 0.628;
            double aci = (AnimasyonAdimi * 0.24 * ruzgarHizi) + faz;
            float kanatUzunluk = (22.0f + (rt.Seviye - 1) * 3.0f) * s;
            float hubX = tepe.X + 2.4f * s;
            float hubY = tepe.Y + 0.5f * s;

            Color kanatRenk = (motor.MevcutGunZamani == GunZamani.Gece) ? Color.FromArgb(196, 212, 228) : Color.White;
            using (Brush kanatB = new SolidBrush(kanatRenk))
            using (Pen kanatKenar = new Pen(Color.FromArgb(150, 148, 163, 184), Math.Max(0.6f, 0.8f * s)))
            {
                for (int i = 0; i < 3; i++)
                {
                    double a = aci + i * (Math.PI * 2.0 / 3.0);
                    float dx = (float)Math.Cos(a);
                    float dy = (float)Math.Sin(a) * 0.90f;
                    float px = -dy;
                    float py = dx;

                    PointF[] kanat = new PointF[]
                    {
                        new PointF(hubX + px * (1.2f * s), hubY + py * (1.2f * s)),
                        new PointF(hubX + dx * (kanatUzunluk * 0.35f) + px * (2.6f * s), hubY + dy * (kanatUzunluk * 0.35f) + py * (2.6f * s)),
                        new PointF(hubX + dx * kanatUzunluk, hubY + dy * kanatUzunluk),
                        new PointF(hubX + dx * (kanatUzunluk * 0.35f) - px * (1.2f * s), hubY + dy * (kanatUzunluk * 0.35f) - py * (1.2f * s)),
                        new PointF(hubX - px * (1.2f * s), hubY - py * (1.2f * s))
                    };
                    g.FillPolygon(kanatB, kanat);
                    g.DrawPolygon(kanatKenar, kanat);
                }
            }

            // Rotor merkez göbeği
            using (Brush hubB = new SolidBrush(Color.FromArgb(14, 165, 233)))
            {
                float hr = 2.6f * s;
                g.FillEllipse(hubB, hubX - hr, hubY - hr, hr * 2f, hr * 2f);
            }
        }

        private void GorselAtikDeposuCiz(Graphics g, Yapi y, int gr, int gc, float kokX, float kokY)
        {
            float h = 19.0f + (y.Seviye - 1) * 3.5f;

            // 1) Gri asfalt saha zemini
            PointF[] saha = new PointF[]
            {
                IzometrikNokta(gr + 0.04f, gc + 0.04f, 0.2f, kokX, kokY),
                IzometrikNokta(gr + 0.04f, gc + 0.96f, 0.2f, kokX, kokY),
                IzometrikNokta(gr + 0.96f, gc + 0.96f, 0.2f, kokX, kokY),
                IzometrikNokta(gr + 0.96f, gc + 0.04f, 0.2f, kokX, kokY)
            };
            using (Brush sahaFirca = new SolidBrush(Color.FromArgb(92, 96, 100)))
            {
                g.FillPolygon(sahaFirca, saha);
            }

            // 2) Mat endüstriyel hardal/sarı-gri Ana Atık Deposu Binası
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.14f, gc + 0.18f, gr + 0.56f, gc + 0.90f, 0f, h,
                Color.FromArgb(178, 152, 84), Color.FromArgb(162, 136, 72), Color.FromArgb(132, 110, 56));

            // Koyu gri 2 geniş hangar kapısı (ön duvar)
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.54f, gc + 0.34f, gr + 0.57f, gc + 0.52f, 0f, 9.5f,
                Color.FromArgb(72, 74, 78), Color.FromArgb(62, 64, 68), Color.FromArgb(48, 50, 54));
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.54f, gc + 0.68f, gr + 0.57f, gc + 0.84f, 0f, 9.5f,
                Color.FromArgb(72, 74, 78), Color.FromArgb(62, 64, 68), Color.FromArgb(48, 50, 54));

            // Sağ yan duvarda 3 dikey turkuaz pencere
            Color atikCam = (aktifGunZamani == GunZamani.Gece) ? Color.FromArgb(254, 240, 138) : Color.FromArgb(68, 178, 194);
            CephePencereleriCiz(g, kokX, kokY, gr + 0.14f, gc + 0.18f, gr + 0.56f, gc + 0.90f, 3.0f, h - 3.0f,
                1, 3, atikCam);

            // Çatı ve ön duvarda beyaz geri dönüşüm simgesi
            if (Zoom >= 0.48f)
            {
                PointF catiSimge = IzometrikNokta(gr + 0.34f, gc + 0.50f, h + 0.6f, kokX, kokY);
                using (Pen simgePen = new Pen(Color.FromArgb(235, 255, 250, 220), Math.Max(1.6f, 2.4f * Zoom)))
                {
                    float sr = 6.5f * Zoom;
                    g.DrawPolygon(simgePen, new PointF[]
                    {
                        new PointF(catiSimge.X, catiSimge.Y - sr * 0.7f),
                        new PointF(catiSimge.X + sr * 0.9f, catiSimge.Y + sr * 0.45f),
                        new PointF(catiSimge.X - sr * 0.9f, catiSimge.Y + sr * 0.45f)
                    });
                }
            }

            // 3) Konik Sarı Baca + Beyaz Duman
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.22f, gc + 0.70f, gr + 0.38f, gc + 0.86f, h, h + 13.0f,
                Color.FromArgb(255, 210, 42), Color.FromArgb(248, 180, 16), Color.FromArgb(222, 152, 8));
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.25f, gc + 0.73f, gr + 0.35f, gc + 0.83f, h + 13.0f, h + 25.0f,
                Color.FromArgb(255, 216, 62), Color.FromArgb(248, 180, 16), Color.FromArgb(222, 152, 8));

            PointF dumanN = IzometrikNokta(gr + 0.30f, gc + 0.78f, h + 27.5f + (AnimasyonAdimi % 10) * 0.6f, kokX, kokY);
            using (Brush duman = new SolidBrush(Color.FromArgb(145, 241, 245, 249)))
            {
                float dr = 6.0f * Zoom;
                g.FillEllipse(duman, dumanN.X - dr, dumanN.Y - dr * 0.7f, dr * 2f, dr * 1.4f);
            }

            // 4) Sol önde Koyu Antrasit Beşik Çatılı Ayırma Hangarı
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.56f, gc + 0.14f, gr + 0.88f, gc + 0.50f, 0f, 12.5f,
                Color.FromArgb(72, 74, 78), Color.FromArgb(252, 186, 18), Color.FromArgb(228, 158, 8));
            // Koyu antrasit eğimli çatı
            float catiMahya = 19.5f;
            PointF[] solCati = new PointF[]
            {
                IzometrikNokta(gr + 0.54f, gc + 0.32f, catiMahya, kokX, kokY),
                IzometrikNokta(gr + 0.90f, gc + 0.32f, catiMahya, kokX, kokY),
                IzometrikNokta(gr + 0.90f, gc + 0.12f, 12.0f, kokX, kokY),
                IzometrikNokta(gr + 0.54f, gc + 0.12f, 12.0f, kokX, kokY)
            };
            PointF[] sagCati = new PointF[]
            {
                IzometrikNokta(gr + 0.54f, gc + 0.32f, catiMahya, kokX, kokY),
                IzometrikNokta(gr + 0.54f, gc + 0.52f, 12.0f, kokX, kokY),
                IzometrikNokta(gr + 0.90f, gc + 0.52f, 12.0f, kokX, kokY),
                IzometrikNokta(gr + 0.90f, gc + 0.32f, catiMahya, kokX, kokY)
            };
            using (Brush acikC = new SolidBrush(Color.FromArgb(72, 74, 78)))
            using (Brush koyuC = new SolidBrush(Color.FromArgb(52, 54, 58)))
            {
                g.FillPolygon(acikC, solCati);
                g.FillPolygon(koyuC, sagCati);
            }

            // 5) Ön sahada Mavi, Sarı ve Gri Geri Dönüşüm Konteynerleri
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.78f, gc + 0.62f, gr + 0.88f, gc + 0.71f, 0f, 5.2f,
                Color.FromArgb(96, 165, 250), Color.FromArgb(59, 130, 246), Color.FromArgb(37, 99, 235));
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.78f, gc + 0.74f, gr + 0.88f, gc + 0.83f, 0f, 5.2f,
                Color.FromArgb(253, 224, 71), Color.FromArgb(234, 179, 8), Color.FromArgb(202, 138, 4));
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.78f, gc + 0.86f, gr + 0.88f, gc + 0.95f, 0f, 5.2f,
                Color.FromArgb(148, 163, 184), Color.FromArgb(100, 116, 139), Color.FromArgb(71, 85, 105));
        }

        /// <summary>
        /// GÖRSEL: Modern Beyaz-Cam Gökdelen (Gokdelen — Yüksek Kapasiteli Konut)
        /// Beyaz kolonlu çerçeve, boydan boya mavi cam cephe, kademeli üst kat, girişte cam kanopi
        /// ve çiçek saksıları, çatıda H helikopter pisti + antenli çatı kulübesi.
        /// </summary>
        private void GorselGokdelenCiz(Graphics g, Yapi y, int gr, int gc, float kokX, float kokY)
        {
            float anaYuk = 44.0f + y.Seviye * 9.0f;
            float ustKatYuk = anaYuk + 11.0f;
            float r0 = gr + 0.14f, r1 = gr + 0.84f;
            float c0 = gc + 0.14f, c1 = gc + 0.84f;

            Color camRenk = (aktifGunZamani == GunZamani.Gece)
                ? Color.FromArgb(254, 240, 138)
                : Color.FromArgb(118, 172, 194);

            // 1) Gri taş subasman ve ön giriş merdiveni
            IzometrikKutuCiz(g, kokX, kokY, r0 - 0.02f, c0 - 0.02f, r1 + 0.02f, c1 + 0.02f, 0f, 2.5f,
                Color.FromArgb(208, 212, 218), Color.FromArgb(182, 186, 194), Color.FromArgb(152, 158, 166));
            IzometrikKutuCiz(g, kokX, kokY, r1, c0 + 0.22f, r1 + 0.08f, c0 + 0.48f, 0f, 2.2f,
                Color.FromArgb(218, 222, 226), Color.FromArgb(192, 196, 202), Color.FromArgb(164, 168, 174));

            // 2) Beyaz-cam yüksek ana kule gövdesi
            IzometrikKutuCiz(g, kokX, kokY, r0, c0, r1, c1, 2.5f, anaYuk,
                Color.FromArgb(238, 242, 246), Color.FromArgb(232, 236, 242), Color.FromArgb(198, 206, 214));

            // Çok katlı mavi cam cepheler
            int katSayisi = 5 + y.Seviye;
            CephePencereleriCiz(g, kokX, kokY, r0, c0, r1, c1, 7.5f, anaYuk - 1.5f,
                katSayisi, 3, camRenk);

            // Ön giriş cam kanopi + iki yanında yeşil saksılı bitkiler
            if (Zoom >= 0.48f)
            {
                IzometrikKutuCiz(g, kokX, kokY, r1, c0 + 0.22f, r1 + 0.10f, c0 + 0.48f, 8.2f, 9.6f,
                    Color.FromArgb(196, 226, 238), Color.FromArgb(228, 232, 238), Color.FromArgb(196, 202, 210));
                IzometrikKutuCiz(g, kokX, kokY, r1 + 0.01f, c0 + 0.05f, r1 + 0.08f, c0 + 0.18f, 0f, 3.4f,
                    Color.FromArgb(124, 184, 92), Color.FromArgb(194, 196, 200), Color.FromArgb(164, 166, 172));
                IzometrikKutuCiz(g, kokX, kokY, r1 + 0.01f, c0 + 0.52f, r1 + 0.08f, c0 + 0.65f, 0f, 3.4f,
                    Color.FromArgb(124, 184, 92), Color.FromArgb(194, 196, 200), Color.FromArgb(164, 166, 172));
            }

            // 3) Kademeli (içeri çekilmiş) üst kat cam bölmesi
            IzometrikKutuCiz(g, kokX, kokY, r0 + 0.06f, c0 + 0.06f, r1 - 0.06f, c1 - 0.06f, anaYuk, ustKatYuk,
                Color.FromArgb(238, 242, 246), Color.FromArgb(230, 235, 242), Color.FromArgb(196, 204, 214));
            CephePencereleriCiz(g, kokX, kokY, r0 + 0.06f, c0 + 0.06f, r1 - 0.06f, c1 - 0.06f, anaYuk + 0.5f, ustKatYuk - 1.5f,
                1, 3, camRenk);

            // 4) Çatı beyaz parapet bordürü + H helikopter pisti + antenli çatı kulübesi
            IzometrikKutuCiz(g, kokX, kokY, r0 + 0.05f, c0 + 0.05f, r1 - 0.05f, c1 - 0.05f, ustKatYuk, ustKatYuk + 2.0f,
                Color.FromArgb(228, 232, 236), Color.FromArgb(236, 240, 244), Color.FromArgb(198, 204, 212));

            if (Zoom >= 0.50f)
            {
                PointF heli = IzometrikNokta(gr + 0.54f, gc + 0.42f, ustKatYuk + 2.2f, kokX, kokY);
                float hr = 8.0f * Zoom;
                using (Pen hPen = new Pen(Color.FromArgb(118, 126, 138), Math.Max(1.3f, 1.9f * Zoom)))
                {
                    g.DrawEllipse(hPen, heli.X - hr, heli.Y - hr * 0.52f, hr * 2f, hr * 1.04f);
                    g.DrawLine(hPen, heli.X - hr * 0.35f, heli.Y - hr * 0.25f, heli.X - hr * 0.35f, heli.Y + hr * 0.25f);
                    g.DrawLine(hPen, heli.X + hr * 0.35f, heli.Y - hr * 0.25f, heli.X + hr * 0.35f, heli.Y + hr * 0.25f);
                    g.DrawLine(hPen, heli.X - hr * 0.35f, heli.Y, heli.X + hr * 0.35f, heli.Y);
                }
            }

            // Çatı çıkış kulübesi ve anten
            IzometrikKutuCiz(g, kokX, kokY, r0 + 0.14f, c1 - 0.32f, r0 + 0.32f, c1 - 0.14f, ustKatYuk + 2.0f, ustKatYuk + 8.5f,
                Color.FromArgb(242, 246, 250), Color.FromArgb(226, 230, 236), Color.FromArgb(192, 198, 206));
            PointF antenDip = IzometrikNokta(r0 + 0.22f, c1 - 0.22f, ustKatYuk + 8.5f, kokX, kokY);
            using (Pen antenPen = new Pen(Color.FromArgb(148, 163, 184), Math.Max(1.2f, 1.6f * Zoom)))
            {
                g.DrawLine(antenPen, antenDip.X, antenDip.Y, antenDip.X, antenDip.Y - 12f * Zoom);
            }
        }

        /// <summary>
        /// GÖRSEL: Yeni Fabrika Modeli (SanayiTesisi)
        /// Altı kırmızı tuğla, üstü dikey oluklu açık gri sac, ışıklıklı testere çatı,
        /// sağda tuğla ofis ek binası + klima, arkada çift kırmızı-beyaz şeritli yüksek baca ve önde palet/kasalar.
        /// </summary>
        private void GorselFabrikaCiz(Graphics g, Yapi y, int gr, int gc, float kokX, float kokY)
        {
            float duvarAltH = 8.5f;
            float duvarUstH = 19.0f + (y.Seviye - 1) * 2.5f;

            // 1) Sağ yan tek katlı kırmızı tuğla ofis ek binası + çatı klima
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.24f, gc + 0.62f, gr + 0.80f, gc + 0.92f, 0f, 11.5f,
                Color.FromArgb(164, 168, 174), Color.FromArgb(182, 118, 102), Color.FromArgb(148, 92, 78));
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.23f, gc + 0.61f, gr + 0.81f, gc + 0.93f, 11.5f, 13.0f,
                Color.FromArgb(168, 172, 178), Color.FromArgb(206, 210, 214), Color.FromArgb(174, 178, 184));
            // Klima dış ünitesi
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.36f, gc + 0.70f, gr + 0.54f, gc + 0.84f, 13.0f, 16.5f,
                Color.FromArgb(218, 222, 226), Color.FromArgb(186, 190, 196), Color.FromArgb(154, 158, 164));

            // 2) Ana fabrika gövdesi: Alt kırmızı tuğla + üst açık gri sac kaplama
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.14f, gc + 0.12f, gr + 0.80f, gc + 0.66f, 0f, duvarAltH,
                Color.FromArgb(172, 110, 96), Color.FromArgb(186, 120, 102), Color.FromArgb(152, 94, 78));
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.14f, gc + 0.12f, gr + 0.80f, gc + 0.66f, duvarAltH, duvarUstH,
                Color.FromArgb(168, 174, 182), Color.FromArgb(178, 184, 192), Color.FromArgb(146, 152, 160));

            // Ön geniş koyu yükleme kapısı
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.78f, gc + 0.24f, gr + 0.82f, gc + 0.52f, 0f, 11.5f,
                Color.FromArgb(58, 62, 66), Color.FromArgb(46, 50, 54), Color.FromArgb(36, 40, 44));

            // 3) Üçlü ışıklıklı testere dişli (sawtooth) gri fabrika çatısı
            float catiTepe = duvarUstH + 6.5f;
            Color camIsik = (aktifGunZamani == GunZamani.Gece)
                ? Color.FromArgb(254, 240, 138)
                : Color.FromArgb(108, 132, 148);
            for (int i = 0; i < 3; i++)
            {
                float cr0 = gr + 0.14f + i * 0.22f;
                float cr1 = cr0 + 0.21f;
                PointF[] egim = new PointF[]
                {
                    IzometrikNokta(cr0, gc + 0.12f, duvarUstH, kokX, kokY),
                    IzometrikNokta(cr0, gc + 0.66f, duvarUstH, kokX, kokY),
                    IzometrikNokta(cr1, gc + 0.66f, catiTepe, kokX, kokY),
                    IzometrikNokta(cr1, gc + 0.12f, catiTepe, kokX, kokY)
                };
                PointF[] camBant = new PointF[]
                {
                    IzometrikNokta(cr0 + 0.06f, gc + 0.16f, duvarUstH + 2.0f, kokX, kokY),
                    IzometrikNokta(cr0 + 0.06f, gc + 0.62f, duvarUstH + 2.0f, kokX, kokY),
                    IzometrikNokta(cr1 - 0.03f, gc + 0.62f, catiTepe - 0.6f, kokX, kokY),
                    IzometrikNokta(cr1 - 0.03f, gc + 0.16f, catiTepe - 0.6f, kokX, kokY)
                };
                using (Brush catiB = new SolidBrush(Color.FromArgb(146, 152, 160)))
                using (Brush camB = new SolidBrush(camIsik))
                using (Pen kenar = new Pen(Color.FromArgb(88, 94, 102), 1f))
                {
                    g.FillPolygon(catiB, egim);
                    g.DrawPolygon(kenar, egim);
                    g.FillPolygon(camB, camBant);
                }
            }

            // 4) Arka sağda çift kırmızı-beyaz şeritli yüksek fabrika bacası + duman
            float[] bacaC = new float[] { gc + 0.54f, gc + 0.72f };
            foreach (float bc in bacaC)
            {
                float br = gr + 0.20f;
                IzometrikKutuCiz(g, kokX, kokY, br, bc, br + 0.10f, bc + 0.10f, duvarUstH - 4f, duvarUstH + 22f,
                    Color.FromArgb(182, 184, 188), Color.FromArgb(196, 198, 200), Color.FromArgb(154, 158, 162));
                // Kırmızı güvenlik halkası
                IzometrikKutuCiz(g, kokX, kokY, br - 0.005f, bc - 0.005f, br + 0.105f, bc + 0.105f, duvarUstH + 16f, duvarUstH + 19f,
                    Color.FromArgb(184, 92, 82), Color.FromArgb(174, 84, 74), Color.FromArgb(142, 66, 58));

                PointF duman = IzometrikNokta(br + 0.05f, bc + 0.05f, duvarUstH + 25f + (AnimasyonAdimi % 10) * 0.5f, kokX, kokY);
                using (Brush db = new SolidBrush(Color.FromArgb(115, 241, 245, 249)))
                {
                    float dr = 5.2f * Zoom;
                    g.FillEllipse(db, duman.X - dr, duman.Y - dr * 0.7f, dr * 2f, dr * 1.4f);
                }
            }

            // 5) Ön girişte ahşap palet ve mavi/kırmızı/ahşap sandıklar
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.80f, gc + 0.08f, gr + 0.92f, gc + 0.20f, 0f, 4.2f,
                Color.FromArgb(204, 168, 114), Color.FromArgb(178, 142, 92), Color.FromArgb(146, 114, 70));
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.82f, gc + 0.56f, gr + 0.92f, gc + 0.66f, 0f, 4.5f,
                Color.FromArgb(92, 148, 198), Color.FromArgb(68, 122, 172), Color.FromArgb(48, 96, 140));
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.82f, gc + 0.68f, gr + 0.92f, gc + 0.78f, 0f, 3.8f,
                Color.FromArgb(196, 108, 96), Color.FromArgb(172, 86, 76), Color.FromArgb(138, 66, 58));
        }

        /// <summary>
        /// GÖRSEL: Ticarethane (Küçük/Orta Dükkan & Mağaza) — gerçek BoyutSatir x BoyutSutun tabanına tam oturur.
        /// Renkli çizgili tente, geniş cam vitrin, ışıklı tabela, gece yanan iç ışıklar ve çatı klima ünitesi.
        /// </summary>
        private void GorselTicarethaneCiz(Graphics g, Ticarethane y, int gr, int gc, float kokX, float kokY)
        {
            float h = Math.Max(1, y.BoyutSatir);
            float w = Math.Max(1, y.BoyutSutun);
            float r0 = gr + 0.08f, r1 = gr + h - 0.08f;
            float c0 = gc + 0.08f, c1 = gc + w - 0.08f;

            int hash = ParselHash(y.Satir, y.Sutun, 43);
            Color[] tentePalet = new Color[]
            {
                Color.FromArgb(220, 62, 62),
                Color.FromArgb(14, 148, 136),
                Color.FromArgb(37, 99, 235),
                Color.FromArgb(217, 119, 6)
            };
            Color tenteAna = tentePalet[hash % tentePalet.Length];
            Color tenteKoyu = Color.FromArgb(Math.Max(0, tenteAna.R - 36), Math.Max(0, tenteAna.G - 36), Math.Max(0, tenteAna.B - 36));
            Color tenteAcik = Color.FromArgb(Math.Min(255, tenteAna.R + 40), Math.Min(255, tenteAna.G + 40), Math.Min(255, tenteAna.B + 40));

            Color duvarUst = Color.FromArgb(245, 236, 220);
            Color duvarSol = Color.FromArgb(238, 225, 204);
            Color duvarSag = Color.FromArgb(204, 189, 166);
            Color parapetUst = Color.FromArgb(214, 204, 190);

            bool gece = (aktifGunZamani == GunZamani.Gece);
            bool aksam = (aktifGunZamani == GunZamani.Aksam);
            Color vitrinRenk = gece
                ? Color.FromArgb(255, 236, 140)
                : (aksam ? Color.FromArgb(253, 208, 116) : Color.FromArgb(128, 196, 226));
            Color tabelaRenk = gece
                ? Color.FromArgb(255, 248, 196)
                : (y.VitrinOptimizasyonuVar ? Color.FromArgb(110, 231, 183) : tenteAcik);

            float yuk = 18.0f + Math.Min(16.0f, (h + w - 2.0f) * 2.2f) + (y.Seviye - 1) * 4.5f;

            // 1) Kaldırım / dükkan önü taş platform (gerçek parsel boyutuna tam oturur)
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.02f, gc + 0.02f, gr + h - 0.02f, gc + w - 0.02f, 0f, 1.5f,
                Color.FromArgb(218, 214, 204), Color.FromArgb(190, 186, 178), Color.FromArgb(160, 156, 148));

            // 2) Ana dükkan gövdesi
            IzometrikKutuCiz(g, kokX, kokY, r0, c0, r1, c1, 1.5f, yuk, duvarUst, duvarSol, duvarSag);

            // 3) Çatı parapet bordürü ve küçük klima dış ünitesi
            IzometrikKutuCiz(g, kokX, kokY, r0 - 0.02f, c0 - 0.02f, r1 + 0.02f, c1 + 0.02f, yuk, yuk + 2.0f,
                parapetUst, Color.FromArgb(192, 180, 162), Color.FromArgb(160, 148, 132));
            if (Zoom >= 0.45f)
            {
                float kr0 = r0 + (r1 - r0) * 0.22f;
                float kc0 = c0 + (c1 - c0) * 0.22f;
                float kBoy = Math.Min(0.45f, (r1 - r0) * 0.28f);
                IzometrikKutuCiz(g, kokX, kokY, kr0, kc0, kr0 + kBoy, kc0 + kBoy, yuk + 2.0f, yuk + 5.2f,
                    Color.FromArgb(218, 224, 232), Color.FromArgb(182, 190, 200), Color.FromArgb(148, 156, 168));
            }

            // 4) Geniş zemin kat cam vitrin ve ışıklı tabela (her iki görünür cephede)
            bool rPosGorunur = (camCos - camSin) >= 0f;
            bool cPosGorunur = (camCos + camSin) >= 0f;
            float rYuz = rPosGorunur ? r1 : r0;
            float cYuz = cPosGorunur ? c1 : c0;
            float vitrinAlt = 2.6f;
            float vitrinUst = Math.Min(yuk - 6.0f, 10.5f);

            int vitrinBolme = Math.Max(1, (int)Math.Round(w));
            int vitrinBolmeR = Math.Max(1, (int)Math.Round(h));

            using (Brush camB = new SolidBrush(vitrinRenk))
            using (Brush cerceveB = new SolidBrush(Color.FromArgb(52, 62, 74)))
            using (Brush tabB = new SolidBrush(tabelaRenk))
            using (Pen cerceveP = new Pen(Color.FromArgb(72, 82, 96), Math.Max(0.8f, 1.1f * Zoom)))
            {
                // R cephesi vitrin
                for (int i = 0; i < vitrinBolme; i++)
                {
                    float tc0 = c0 + 0.10f + (c1 - c0 - 0.20f) * (i / (float)vitrinBolme) + 0.03f;
                    float tc1 = c0 + 0.10f + (c1 - c0 - 0.20f) * ((i + 1) / (float)vitrinBolme) - 0.03f;
                    if (tc1 <= tc0) continue;
                    PointF[] vit = new PointF[]
                    {
                        IzometrikNokta(rYuz, tc0, vitrinUst, kokX, kokY),
                        IzometrikNokta(rYuz, tc1, vitrinUst, kokX, kokY),
                        IzometrikNokta(rYuz, tc1, vitrinAlt, kokX, kokY),
                        IzometrikNokta(rYuz, tc0, vitrinAlt, kokX, kokY)
                    };
                    g.FillPolygon(camB, vit);
                    g.DrawPolygon(cerceveP, vit);
                }

                // C cephesi vitrin
                for (int i = 0; i < vitrinBolmeR; i++)
                {
                    float tr0 = r0 + 0.10f + (r1 - r0 - 0.20f) * (i / (float)vitrinBolmeR) + 0.03f;
                    float tr1 = r0 + 0.10f + (r1 - r0 - 0.20f) * ((i + 1) / (float)vitrinBolmeR) - 0.03f;
                    if (tr1 <= tr0) continue;
                    PointF[] vit = new PointF[]
                    {
                        IzometrikNokta(tr0, cYuz, vitrinUst, kokX, kokY),
                        IzometrikNokta(tr1, cYuz, vitrinUst, kokX, kokY),
                        IzometrikNokta(tr1, cYuz, vitrinAlt, kokX, kokY),
                        IzometrikNokta(tr0, cYuz, vitrinAlt, kokX, kokY)
                    };
                    g.FillPolygon(camB, vit);
                    g.DrawPolygon(cerceveP, vit);
                }

                // Işıklı tabela bandı (R cephesi)
                float tabAlt = vitrinUst + 2.6f;
                float tabUst = Math.Min(yuk - 1.2f, tabAlt + 3.0f);
                if (tabUst > tabAlt + 0.8f)
                {
                    PointF[] tabBack = new PointF[]
                    {
                        IzometrikNokta(rYuz, c0 + 0.12f, tabUst + 0.3f, kokX, kokY),
                        IzometrikNokta(rYuz, c1 - 0.12f, tabUst + 0.3f, kokX, kokY),
                        IzometrikNokta(rYuz, c1 - 0.12f, tabAlt - 0.3f, kokX, kokY),
                        IzometrikNokta(rYuz, c0 + 0.12f, tabAlt - 0.3f, kokX, kokY)
                    };
                    PointF[] tabOn = new PointF[]
                    {
                        IzometrikNokta(rYuz, c0 + 0.17f, tabUst, kokX, kokY),
                        IzometrikNokta(rYuz, c1 - 0.17f, tabUst, kokX, kokY),
                        IzometrikNokta(rYuz, c1 - 0.17f, tabAlt, kokX, kokY),
                        IzometrikNokta(rYuz, c0 + 0.17f, tabAlt, kokX, kokY)
                    };
                    g.FillPolygon(cerceveB, tabBack);
                    g.FillPolygon(tabB, tabOn);
                }
            }

            // 5) Renkli çizgili dükkan tentesi (R ve C cephelerine taşan saçak)
            float disR = rPosGorunur ? 0.10f : -0.10f;
            float disC = cPosGorunur ? 0.10f : -0.10f;
            float tenteUstZ = vitrinUst + 2.2f;
            float tenteAltZ = vitrinUst + 0.1f;
            int seritSayisiR = Math.Max(3, (int)Math.Round(w * 3f));
            int seritSayisiC = Math.Max(3, (int)Math.Round(h * 3f));

            using (Brush anaB = new SolidBrush(tenteAna))
            using (Brush beyazB = new SolidBrush(Color.FromArgb(248, 250, 252)))
            using (Brush beyazKoyuB = new SolidBrush(Color.FromArgb(226, 232, 240)))
            using (Brush koyuB = new SolidBrush(tenteKoyu))
            using (Pen kenarP = new Pen(Color.FromArgb(65, 15, 23, 42), 0.7f))
            {
                for (int i = 0; i < seritSayisiR; i++)
                {
                    float tc0 = c0 + 0.04f + (c1 - c0 - 0.08f) * (i / (float)seritSayisiR);
                    float tc1 = c0 + 0.04f + (c1 - c0 - 0.08f) * ((i + 1) / (float)seritSayisiR);
                    PointF[] serit = new PointF[]
                    {
                        IzometrikNokta(rYuz, tc0, tenteUstZ, kokX, kokY),
                        IzometrikNokta(rYuz, tc1, tenteUstZ, kokX, kokY),
                        IzometrikNokta(rYuz + disR, tc1, tenteAltZ, kokX, kokY),
                        IzometrikNokta(rYuz + disR, tc0, tenteAltZ, kokX, kokY)
                    };
                    g.FillPolygon((i % 2 == 0) ? anaB : beyazB, serit);
                    if (i == 0 || i == seritSayisiR - 1) g.DrawPolygon(kenarP, serit);
                }

                for (int i = 0; i < seritSayisiC; i++)
                {
                    float tr0 = r0 + 0.04f + (r1 - r0 - 0.08f) * (i / (float)seritSayisiC);
                    float tr1 = r0 + 0.04f + (r1 - r0 - 0.08f) * ((i + 1) / (float)seritSayisiC);
                    PointF[] serit = new PointF[]
                    {
                        IzometrikNokta(tr0, cYuz, tenteUstZ, kokX, kokY),
                        IzometrikNokta(tr1, cYuz, tenteUstZ, kokX, kokY),
                        IzometrikNokta(tr1, cYuz + disC, tenteAltZ, kokX, kokY),
                        IzometrikNokta(tr0, cYuz + disC, tenteAltZ, kokX, kokY)
                    };
                    g.FillPolygon((i % 2 == 0) ? koyuB : beyazKoyuB, serit);
                    if (i == 0 || i == seritSayisiC - 1) g.DrawPolygon(kenarP, serit);
                }
            }

            // 6) Üst kat pencereleri (seviye >= 2 veya büyük parselde)
            if (yuk > vitrinUst + 9.0f)
            {
                int ustKatSayisi = Math.Max(1, (int)Math.Floor((yuk - (vitrinUst + 6.5f)) / 7.0f));
                int pencereSutun = Math.Max(2, (int)Math.Round(Math.Max(w, h) * 1.5f));
                CephePencereleriCiz(g, kokX, kokY, r0, c0, r1, c1, vitrinUst + 6.0f, yuk - 1.5f,
                    ustKatSayisi, pencereSutun, Color.FromArgb(124, 178, 206));
            }
        }

        /// <summary>
        /// GÖRSEL: İş Merkezi / Ticaret Plazası — gerçek BoyutSatir x BoyutSutun tabanına tam oturur.
        /// Granit podyum, çok katlı mavi cam cephe, kademeli üst kat, çatı bahçesi + klima üniteleri ve gece ışıkları.
        /// </summary>
        private void GorselIsMerkeziCiz(Graphics g, IsMerkezi y, int gr, int gc, float kokX, float kokY)
        {
            float h = Math.Max(1, y.BoyutSatir);
            float w = Math.Max(1, y.BoyutSutun);
            float pR0 = gr + 0.04f, pR1 = gr + h - 0.04f;
            float pC0 = gc + 0.04f, pC1 = gc + w - 0.04f;

            float padR = Math.Min(0.28f, h * 0.10f);
            float padC = Math.Min(0.28f, w * 0.10f);
            float r0 = gr + padR, r1 = gr + h - padR;
            float c0 = gc + padC, c1 = gc + w - padC;

            float podyumYuk = 3.0f;
            float lobiYuk = 11.5f;
            float anaYuk = 38.0f + Math.Min(32.0f, (h + w - 2.0f) * 4.2f) + (y.Seviye - 1) * 9.0f;
            float ustKatYuk = anaYuk + 10.0f;

            bool gece = (aktifGunZamani == GunZamani.Gece);
            Color camSol = gece ? Color.FromArgb(46, 68, 98) : Color.FromArgb(92, 152, 198);
            Color camSag = gece ? Color.FromArgb(34, 52, 78) : Color.FromArgb(64, 118, 166);
            Color kolonUst = Color.FromArgb(226, 232, 240);

            // 1) Granit plaza podyumu
            IzometrikKutuCiz(g, kokX, kokY, pR0, pC0, pR1, pC1, 0f, podyumYuk,
                Color.FromArgb(212, 218, 226), Color.FromArgb(174, 182, 194), Color.FromArgb(142, 152, 166));

            // 2) Giriş lobisi cam kaide
            IzometrikKutuCiz(g, kokX, kokY, r0 - 0.02f, c0 - 0.02f, r1 + 0.02f, c1 + 0.02f, podyumYuk, lobiYuk,
                Color.FromArgb(204, 214, 226),
                gece ? Color.FromArgb(250, 226, 134) : Color.FromArgb(118, 178, 212),
                gece ? Color.FromArgb(214, 188, 98) : Color.FromArgb(88, 142, 178));

            // Giriş cam kanopi
            bool rPosGorunur = (camCos - camSin) >= 0f;
            float kMidC = (c0 + c1) * 0.5f;
            float kYari = Math.Min(0.45f, (c1 - c0) * 0.28f);
            float krA = rPosGorunur ? r1 : r0 - 0.14f;
            float krB = rPosGorunur ? r1 + 0.14f : r0;
            IzometrikKutuCiz(g, kokX, kokY, krA, kMidC - kYari, krB, kMidC + kYari, lobiYuk - 1.5f, lobiYuk - 0.2f,
                Color.FromArgb(186, 230, 253), Color.FromArgb(125, 211, 252), Color.FromArgb(56, 189, 248));

            // 3) Ana çok katlı cam plaza kulesi
            IzometrikKutuCiz(g, kokX, kokY, r0, c0, r1, c1, lobiYuk, anaYuk, kolonUst, camSol, camSag);

            // Çok katlı pencere ızgarası (gece sıcak/parlak ofis ışıkları)
            int katSayisi = Math.Max(4, (int)Math.Round((anaYuk - lobiYuk) / 7.5f));
            int pencereSutun = Math.Max(2, (int)Math.Round(Math.Max(h, w) * 1.8f));
            CephePencereleriCiz(g, kokX, kokY, r0, c0, r1, c1, lobiYuk + 1.0f, anaYuk - 1.0f,
                katSayisi, pencereSutun, Color.FromArgb(168, 218, 248));

            // 4) Işıklı taç şeridi
            Color tacRenk = y.AkilliIklimlendirmeVar
                ? Color.FromArgb(52, 211, 153)
                : (gece ? Color.FromArgb(56, 189, 248) : Color.FromArgb(203, 213, 225));
            IzometrikKutuCiz(g, kokX, kokY, r0 - 0.015f, c0 - 0.015f, r1 + 0.015f, c1 + 0.015f, anaYuk - 1.4f, anaYuk + 1.2f,
                kolonUst, tacRenk, Color.FromArgb(Math.Max(0, tacRenk.R - 30), Math.Max(0, tacRenk.G - 30), Math.Max(0, tacRenk.B - 30)));

            // 5) Kademeli çatı katı + yeşil çatı bahçesi + klima üniteleri
            float icR = (r1 - r0) * 0.16f;
            float icC = (c1 - c0) * 0.16f;
            // Çatı teras yeşilliği (eko bahçe şeridi)
            IzometrikKutuCiz(g, kokX, kokY, r0 + icR * 0.35f, c0 + icC * 0.35f, r1 - icR * 0.35f, c1 - icC * 0.35f, anaYuk + 1.2f, anaYuk + 2.3f,
                Color.FromArgb(74, 178, 96), Color.FromArgb(54, 148, 76), Color.FromArgb(42, 120, 62));

            // Üst ofis / mekanik çekirdek
            IzometrikKutuCiz(g, kokX, kokY, r0 + icR, c0 + icC, r1 - icR, c1 - icC, anaYuk + 2.3f, ustKatYuk,
                Color.FromArgb(236, 242, 248), Color.FromArgb(196, 210, 224), Color.FromArgb(156, 172, 188));
            CephePencereleriCiz(g, kokX, kokY, r0 + icR, c0 + icC, r1 - icR, c1 - icC, anaYuk + 3.0f, ustKatYuk - 1.0f,
                1, Math.Max(2, pencereSutun - 1), Color.FromArgb(186, 230, 253));

            // Çatı klima dış üniteleri (çift HVAC)
            if (Zoom >= 0.45f)
            {
                float cUz = Math.Min(0.32f, (r1 - r0 - 2f * icR) * 0.34f);
                IzometrikKutuCiz(g, kokX, kokY, r0 + icR + 0.04f, c0 + icC + 0.04f, r0 + icR + 0.04f + cUz, c0 + icC + 0.04f + cUz, ustKatYuk, ustKatYuk + 3.8f,
                    Color.FromArgb(218, 224, 232), Color.FromArgb(176, 186, 198), Color.FromArgb(142, 152, 166));
                if (w >= 2.0f && h >= 2.0f)
                {
                    IzometrikKutuCiz(g, kokX, kokY, r1 - icR - cUz - 0.04f, c0 + icC + 0.04f, r1 - icR - 0.04f, c0 + icC + 0.04f + cUz, ustKatYuk, ustKatYuk + 3.4f,
                        Color.FromArgb(218, 224, 232), Color.FromArgb(176, 186, 198), Color.FromArgb(142, 152, 166));
                }

                // İnce çatı anteni + gece kırmızı ikaz ışığı
                PointF antenDip = IzometrikNokta(r0 + icR + 0.14f, c1 - icC - 0.14f, ustKatYuk, kokX, kokY);
                PointF antenUst = new PointF(antenDip.X, antenDip.Y - 12f * Zoom);
                using (Pen ap = new Pen(Color.FromArgb(148, 163, 184), Math.Max(1.1f, 1.5f * Zoom)))
                {
                    g.DrawLine(ap, antenDip, antenUst);
                }
                if (gece && (AnimasyonAdimi / 8) % 2 == 0)
                {
                    using (Brush ikaz = new SolidBrush(Color.FromArgb(239, 68, 68)))
                    {
                        float ir = Math.Max(1.8f, 2.4f * Zoom);
                        g.FillEllipse(ikaz, antenUst.X - ir, antenUst.Y - ir, ir * 2f, ir * 2f);
                    }
                }
            }
        }

        /// <summary>
        /// GÖRSEL: Sanayi Atölyesi (Orta/Hafif Üretim) — gerçek BoyutSatir x BoyutSutun tabanına tam oturur.
        /// Beton saha, testere dişli (sawtooth) ışıklıklı çatı, geniş yükleme kapısı, çatı klima, baca ve HEPA filtre şeridi.
        /// </summary>
        private void GorselSanayiAtolyesiCiz(Graphics g, SanayiAtolyesi y, int gr, int gc, float kokX, float kokY)
        {
            float h = Math.Max(1, y.BoyutSatir);
            float w = Math.Max(1, y.BoyutSutun);
            float r0 = gr + 0.08f, r1 = gr + h - 0.18f;
            float c0 = gc + 0.08f, c1 = gc + w - 0.12f;

            float duvarAltH = 6.5f;
            float duvarUstH = 14.0f + Math.Min(10.0f, (h + w - 2.0f) * 1.4f) + (y.Seviye - 1) * 3.5f;

            // 1) Beton endüstriyel saha zemini
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.02f, gc + 0.02f, gr + h - 0.02f, gc + w - 0.02f, 0f, 1.5f,
                Color.FromArgb(182, 186, 192), Color.FromArgb(156, 160, 168), Color.FromArgb(132, 136, 144));

            // 2) Alt tuğla/antrasit subasman + üst oluklu açık gri çelik gövde
            IzometrikKutuCiz(g, kokX, kokY, r0, c0, r1, c1, 1.5f, duvarAltH,
                Color.FromArgb(156, 118, 98), Color.FromArgb(168, 116, 94), Color.FromArgb(134, 92, 74));
            IzometrikKutuCiz(g, kokX, kokY, r0, c0, r1, c1, duvarAltH, duvarUstH,
                Color.FromArgb(186, 192, 200), Color.FromArgb(204, 210, 218), Color.FromArgb(164, 172, 182));

            // 3) Ön yükleme kapısı (sarı güvenlik çerçeveli kepenk)
            float kapiGen = Math.Min(0.85f, (c1 - c0) * 0.42f);
            float kMidC = c0 + (c1 - c0) * 0.48f;
            IzometrikKutuCiz(g, kokX, kokY, r1 - 0.02f, kMidC - kapiGen * 0.55f, r1 + 0.04f, kMidC + kapiGen * 0.55f, 1.5f, Math.Min(10.5f, duvarUstH - 2.0f),
                Color.FromArgb(245, 158, 11), Color.FromArgb(234, 179, 8), Color.FromArgb(180, 120, 8));
            IzometrikKutuCiz(g, kokX, kokY, r1, kMidC - kapiGen * 0.46f, r1 + 0.05f, kMidC + kapiGen * 0.46f, 1.5f, Math.Min(9.4f, duvarUstH - 3.0f),
                Color.FromArgb(71, 85, 105), Color.FromArgb(51, 65, 85), Color.FromArgb(30, 41, 59));

            // 4) Testere dişli (sawtooth) ışıklıklı endüstriyel çatı
            int bolmeSayisi = Math.Max(2, Math.Min(5, (int)Math.Round(h * 1.4f)));
            float bolmeR = (r1 - r0) / bolmeSayisi;
            float catiTepe = duvarUstH + 5.8f;
            Color camIsik = (aktifGunZamani == GunZamani.Gece)
                ? Color.FromArgb(254, 240, 138)
                : Color.FromArgb(124, 162, 186);

            using (Brush catiB = new SolidBrush(Color.FromArgb(148, 156, 168)))
            using (Brush camB = new SolidBrush(camIsik))
            using (Pen kenarP = new Pen(Color.FromArgb(82, 92, 104), 0.9f))
            {
                for (int i = 0; i < bolmeSayisi; i++)
                {
                    float br0 = r0 + i * bolmeR;
                    float br1 = br0 + bolmeR * 0.96f;
                    PointF[] egim = new PointF[]
                    {
                        IzometrikNokta(br0, c0, duvarUstH, kokX, kokY),
                        IzometrikNokta(br0, c1, duvarUstH, kokX, kokY),
                        IzometrikNokta(br1, c1, catiTepe, kokX, kokY),
                        IzometrikNokta(br1, c0, catiTepe, kokX, kokY)
                    };
                    PointF[] camBant = new PointF[]
                    {
                        IzometrikNokta(br0 + bolmeR * 0.25f, c0 + 0.06f, duvarUstH + 1.8f, kokX, kokY),
                        IzometrikNokta(br0 + bolmeR * 0.25f, c1 - 0.06f, duvarUstH + 1.8f, kokX, kokY),
                        IzometrikNokta(br1 - bolmeR * 0.12f, c1 - 0.06f, catiTepe - 0.7f, kokX, kokY),
                        IzometrikNokta(br1 - bolmeR * 0.12f, c0 + 0.06f, catiTepe - 0.7f, kokX, kokY)
                    };
                    g.FillPolygon(catiB, egim);
                    g.DrawPolygon(kenarP, egim);
                    g.FillPolygon(camB, camBant);
                }
            }

            // 5) Arka sağ köşede endüstriyel baca (duman noktasıyla birebir aynı koordinat!)
            float bacaMr = gr + h * 0.24f;
            float bacaMc = gc + w * 0.78f;
            float bacaYari = Math.Min(0.11f, Math.Min(h, w) * 0.055f);
            float bacaUstZ = duvarUstH + 17.0f;
            IzometrikKutuCiz(g, kokX, kokY,
                bacaMr - bacaYari, bacaMc - bacaYari, bacaMr + bacaYari, bacaMc + bacaYari,
                duvarUstH - 2.0f, bacaUstZ,
                Color.FromArgb(148, 156, 168), Color.FromArgb(196, 200, 206), Color.FromArgb(148, 152, 160));

            // HEPA filtre takıldıysa yeşil eko-filtre başlık, değilse klasik turuncu-kırmızı ikaz şeridi
            Color seritUst = y.HepaFiltreVar ? Color.FromArgb(52, 211, 153) : Color.FromArgb(234, 88, 12);
            Color seritKoyu = y.HepaFiltreVar ? Color.FromArgb(16, 148, 112) : Color.FromArgb(180, 62, 16);
            IzometrikKutuCiz(g, kokX, kokY,
                bacaMr - bacaYari - 0.01f, bacaMc - bacaYari - 0.01f, bacaMr + bacaYari + 0.01f, bacaMc + bacaYari + 0.01f,
                bacaUstZ - 3.6f, bacaUstZ - 0.6f,
                seritUst, seritUst, seritKoyu);

            // 6) Çatı klima / havalandırma kutusu ve ön avluda ahşap kasa paleti
            if (Zoom >= 0.45f)
            {
                float kr0 = r0 + (r1 - r0) * 0.14f;
                float kc0 = c0 + (c1 - c0) * 0.16f;
                float kBoy = Math.Min(0.32f, Math.Min(r1 - r0, c1 - c0) * 0.24f);
                IzometrikKutuCiz(g, kokX, kokY, kr0, kc0, kr0 + kBoy, kc0 + kBoy, catiTepe - 0.4f, catiTepe + 3.0f,
                    Color.FromArgb(218, 224, 232), Color.FromArgb(182, 190, 200), Color.FromArgb(148, 156, 168));

                IzometrikKutuCiz(g, kokX, kokY, gr + h - 0.16f, gc + 0.12f, gr + h - 0.05f, gc + 0.26f, 1.5f, 4.8f,
                    Color.FromArgb(204, 168, 114), Color.FromArgb(178, 142, 92), Color.FromArgb(146, 114, 70));
            }
        }

        // =========================================================================
        // LOW-POLY 3D AĞAÇLAR, YOLLAR, ŞANTİYE VE ARAZİ METOTLARI
        // =========================================================================

        // Önceden hesaplanmış low-poly küre trigonometri tabloları & yeniden kullanılan tamponlar (0 GC tahsisi)
        private static readonly float[] KureDisX = new float[] { 0.000f, 0.713f, 1.018f, 0.636f, -0.034f, -0.699f, -1.009f, -0.674f };
        private static readonly float[] KureDisY = new float[] { -0.940f, -0.604f, 0.067f, 0.664f, 0.921f, 0.591f, -0.033f, -0.656f };
        private static readonly float[] KureIcX = new float[] { -0.087f, 0.457f, 0.347f, -0.280f, -0.476f };
        private static readonly float[] KureIcY = new float[] { -0.473f, -0.195f, 0.345f, 0.398f, -0.148f };
        private readonly PointF[] kureDisBuf = new PointF[8];
        private readonly PointF[] kureIcBuf = new PointF[5];
        private readonly PointF[] kureUcgenBuf = new PointF[3];

        private void LowPolyKureCiz(Graphics g, float cx, float cy, float r, Color[] palet, int golgeKaymasi)
        {
            if (r < 0.9f) return;

            Brush[] fircalar = (palet == LowPolyPembePalet)
                ? (aktifAgacPembeFircalar[0] != null ? aktifAgacPembeFircalar : LowPolyPembeFircalar)
                : (aktifAgacYesilFircalar[0] != null ? aktifAgacYesilFircalar : LowPolyYesilFircalar);
            Pen[] kalemler = (palet == LowPolyPembePalet)
                ? (aktifAgacPembeKalemler[0] != null ? aktifAgacPembeKalemler : LowPolyPembeKalemler)
                : (aktifAgacYesilKalemler[0] != null ? aktifAgacYesilKalemler : LowPolyYesilKalemler);

            if (r < 3.6f)
            {
                int bi = Math.Max(0, Math.Min(fircalar.Length - 1, 1 + golgeKaymasi));
                g.FillEllipse(fircalar[bi], cx - r, cy - r, r * 2f, r * 2f);
                return;
            }

            for (int i = 0; i < 8; i++)
            {
                kureDisBuf[i] = new PointF(cx + KureDisX[i] * r, cy + KureDisY[i] * r);
            }

            // Düşük grafikte hızlı tek-ton küre, Orta/Yüksekte gölgeli low-poly küre
            if (OyunAyarlari.Grafik == GrafikKalitesi.Dusuk || r < 12.0f)
            {
                if (OyunAyarlari.Grafik == GrafikKalitesi.Dusuk)
                {
                    int bi = Math.Max(0, Math.Min(fircalar.Length - 1, 2 + golgeKaymasi));
                    g.FillPolygon(fircalar[bi], kureDisBuf);
                    return;
                }
                PointF odak = new PointF(cx - r * 0.18f, cy - r * 0.18f);
                for (int i = 0; i < 8; i++)
                {
                    int j = (i + 1) & 7;
                    PointF p2 = kureDisBuf[i];
                    PointF p3 = kureDisBuf[j];
                    float mx = (odak.X + p2.X + p3.X) * 0.333333f;
                    float my = (odak.Y + p2.Y + p3.Y) * 0.333333f;
                    float isik = (-(mx - cx) * 0.62f - (my - cy) * 0.78f) / r;
                    int idx = isik > 0.52f ? 0 : (isik > 0.24f ? 1 : (isik > -0.02f ? 2 : (isik > -0.28f ? 3 : (isik > -0.54f ? 4 : 5))));
                    idx += golgeKaymasi;
                    if (idx < 0) idx = 0;
                    else if (idx >= fircalar.Length) idx = fircalar.Length - 1;
                    kureUcgenBuf[0] = odak;
                    kureUcgenBuf[1] = p2;
                    kureUcgenBuf[2] = p3;
                    g.FillPolygon(fircalar[idx], kureUcgenBuf);
                }
                return;
            }

            PointF tepe = new PointF(cx - r * 0.14f, cy - r * 0.18f);
            for (int i = 0; i < 5; i++)
            {
                kureIcBuf[i] = new PointF(cx + KureIcX[i] * r, cy + KureIcY[i] * r);
            }

            for (int i = 0; i < 5; i++)
            {
                LowPolyUcgenDoldur(g, tepe, kureIcBuf[i], kureIcBuf[(i + 1) % 5], cx, cy, r, palet, golgeKaymasi);
            }

            LowPolyUcgenDoldur(g, kureDisBuf[0], kureDisBuf[1], kureIcBuf[0], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, kureIcBuf[0], kureDisBuf[1], kureIcBuf[1], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, kureDisBuf[1], kureDisBuf[2], kureIcBuf[1], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, kureDisBuf[2], kureDisBuf[3], kureIcBuf[1], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, kureIcBuf[1], kureDisBuf[3], kureIcBuf[2], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, kureDisBuf[3], kureDisBuf[4], kureIcBuf[2], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, kureIcBuf[2], kureDisBuf[4], kureIcBuf[3], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, kureDisBuf[4], kureDisBuf[5], kureIcBuf[3], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, kureDisBuf[5], kureDisBuf[6], kureIcBuf[3], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, kureIcBuf[3], kureDisBuf[6], kureIcBuf[4], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, kureDisBuf[6], kureDisBuf[7], kureIcBuf[4], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, kureIcBuf[4], kureDisBuf[7], kureIcBuf[0], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, kureDisBuf[7], kureDisBuf[0], kureIcBuf[0], cx, cy, r, palet, golgeKaymasi);
        }

        private void LowPolyUcgenDoldur(Graphics g, PointF p1, PointF p2, PointF p3,
            float cx, float cy, float r, Color[] palet, int golgeKaymasi)
        {
            float mx = (p1.X + p2.X + p3.X) * 0.333333f;
            float my = (p1.Y + p2.Y + p3.Y) * 0.333333f;

            float nx = (mx - cx) / r;
            float ny = (my - cy) / r;
            float isik = (-nx * 0.62f) + (-ny * 0.78f);

            int idx;
            if (isik > 0.52f) idx = 0;
            else if (isik > 0.24f) idx = 1;
            else if (isik > -0.02f) idx = 2;
            else if (isik > -0.28f) idx = 3;
            else if (isik > -0.54f) idx = 4;
            else idx = 5;

            idx += golgeKaymasi;
            if (idx < 0) idx = 0;
            else if (idx >= palet.Length) idx = palet.Length - 1;

            kureUcgenBuf[0] = p1;
            kureUcgenBuf[1] = p2;
            kureUcgenBuf[2] = p3;
            Brush[] fircalar = (palet == LowPolyPembePalet)
                ? (aktifAgacPembeFircalar[0] != null ? aktifAgacPembeFircalar : LowPolyPembeFircalar)
                : (aktifAgacYesilFircalar[0] != null ? aktifAgacYesilFircalar : LowPolyYesilFircalar);
            Pen[] kalemler = (palet == LowPolyPembePalet)
                ? (aktifAgacPembeKalemler[0] != null ? aktifAgacPembeKalemler : LowPolyPembeKalemler)
                : (aktifAgacYesilKalemler[0] != null ? aktifAgacYesilKalemler : LowPolyYesilKalemler);
            g.FillPolygon(fircalar[idx], kureUcgenBuf);
            g.DrawPolygon(kalemler[idx], kureUcgenBuf);
        }

        private void LowPolyAgacCiz(Graphics g, float kokX, float kokY, float mr, float mc, float olcek, bool pembeCicekli)
        {
            PointF taban = IzometrikNokta(mr, mc, 0f, kokX, kokY);
            float s = Zoom * olcek * 0.72f;

            int agacHash = Math.Abs((int)Math.Round(mr * 73f + mc * 197f));
            bool inceAgac = (!pembeCicekli && (agacHash % 5 == 0));
            Bitmap agacBmp = BinaSpriteGetir(inceAgac ? "agac_2" : "agac_1");
            if (agacBmp != null)
            {
                // Yumuşak doğal temas gölgesi (ev boyuna orantılı küçük ağaçlar)
                float gw = (inceAgac ? 10f : 16f) * s;
                float gh = (inceAgac ? 4.5f : 7f) * s;
                g.FillEllipse(AgacSpriteGolgeFircasi, taban.X - gw * 0.42f, taban.Y - gh * 0.55f, gw, gh);

                float hedefH = (inceAgac ? 26f : 22f) * s;
                float hedefW = hedefH * ((float)agacBmp.Width / agacBmp.Height);
                RectangleF hedefRect = new RectangleF(taban.X - hedefW * 0.5f, taban.Y - hedefH + 2.0f * s, hedefW, hedefH);
                g.DrawImage(agacBmp, hedefRect);
                return;
            }

            Brush golgeF = aktifAgacGolgeFircasi ?? AgacGolgeFircasi;
            Brush govdeAcik = aktifAgacGovdeAcikFirca ?? AgacAcikKahveFircasi;
            Brush govdeOrta = aktifAgacGovdeOrtaFirca ?? AgacOrtaKahveFircasi;
            Brush govdeKoyu = aktifAgacGovdeKoyuFirca ?? AgacKoyuKahveFircasi;

            // Uzaklaştırma (LOD): çok hızlı, dolgun ve mevsimsel stilize ağaç (FPS <15ms!)
            if (s < 0.34f)
            {
                Brush[] fircalar = pembeCicekli
                    ? (aktifAgacPembeFircalar[0] != null ? aktifAgacPembeFircalar : LowPolyPembeFircalar)
                    : (aktifAgacYesilFircalar[0] != null ? aktifAgacYesilFircalar : LowPolyYesilFircalar);
                float gr = Math.Max(3.2f, 16.0f * s);
                float govdeH = Math.Max(2.4f, 13.0f * s);
                g.FillEllipse(golgeF, taban.X - gr * 0.9f, taban.Y - gr * 0.28f, gr * 1.9f, gr * 0.65f);
                g.FillRectangle(govdeKoyu, taban.X - Math.Max(0.8f, 1.6f * s), taban.Y - govdeH, Math.Max(1.6f, 3.2f * s), govdeH);
                g.FillEllipse(fircalar[3], taban.X - gr * 0.95f, taban.Y - govdeH - gr * 1.15f, gr * 1.95f, gr * 1.55f);
                g.FillEllipse(fircalar[1], taban.X - gr * 0.72f, taban.Y - govdeH - gr * 1.48f, gr * 1.45f, gr * 1.18f);
                return;
            }

            Color[] palet = pembeCicekli ? LowPolyPembePalet : LowPolyYesilPalet;
            g.FillEllipse(golgeF, taban.X - 13f * s, taban.Y - 5f * s, 28f * s, 11f * s);

            float govdeBoy = 17.5f * s;
            float tabanYari = 3.6f * s;
            float ustYari = 2.3f * s;

            PointF[] solGovde = new PointF[]
            {
                new PointF(taban.X - tabanYari, taban.Y),
                new PointF(taban.X + 0.3f * s, taban.Y + 1.4f * s),
                new PointF(taban.X + 0.2f * s, taban.Y - govdeBoy),
                new PointF(taban.X - ustYari, taban.Y - govdeBoy)
            };
            PointF[] sagGovde = new PointF[]
            {
                new PointF(taban.X + 0.3f * s, taban.Y + 1.4f * s),
                new PointF(taban.X + tabanYari, taban.Y - 0.3f * s),
                new PointF(taban.X + ustYari, taban.Y - govdeBoy),
                new PointF(taban.X + 0.2f * s, taban.Y - govdeBoy)
            };
            PointF[] solDal = new PointF[]
            {
                new PointF(taban.X - 1.2f * s, taban.Y - govdeBoy * 0.62f),
                new PointF(taban.X - 0.5f * s, taban.Y - govdeBoy * 0.80f),
                new PointF(taban.X - 9.2f * s, taban.Y - govdeBoy * 1.22f),
                new PointF(taban.X - 10.0f * s, taban.Y - govdeBoy * 1.08f)
            };
            PointF[] sagDal = new PointF[]
            {
                new PointF(taban.X + 1.0f * s, taban.Y - govdeBoy * 0.56f),
                new PointF(taban.X + 1.8f * s, taban.Y - govdeBoy * 0.72f),
                new PointF(taban.X + 9.5f * s, taban.Y - govdeBoy * 1.12f),
                new PointF(taban.X + 8.6f * s, taban.Y - govdeBoy * 0.96f)
            };

            g.FillPolygon(govdeOrta, solDal);
            g.FillPolygon(govdeKoyu, sagDal);
            g.FillPolygon(govdeAcik, solGovde);
            g.FillPolygon(govdeKoyu, sagGovde);

            float tacY = taban.Y - govdeBoy * 1.35f;
            LowPolyKureCiz(g, taban.X - 7.5f * s, tacY - 3.0f * s, 8.2f * s, palet, 1);
            LowPolyKureCiz(g, taban.X + 8.2f * s, tacY - 1.5f * s, 8.0f * s, palet, 2);
            LowPolyKureCiz(g, taban.X - 0.3f * s, tacY - 7.2f * s, 11.2f * s, palet, 0);
            LowPolyKureCiz(g, taban.X - 8.4f * s, tacY + 2.5f * s, 8.4f * s, palet, 0);
            LowPolyKureCiz(g, taban.X + 7.2f * s, tacY + 3.6f * s, 7.8f * s, palet, 1);
        }

        private void LowPolyCaliCiz(Graphics g, float kokX, float kokY, float mr, float mc, float olcek)
        {
            float s = Zoom * olcek;
            if (s < 0.42f) return;
            PointF p = IzometrikNokta(mr, mc, 0f, kokX, kokY);

            int h = Math.Abs((int)Math.Round(mr * 53f + mc * 131f));
            Bitmap caliBmp = BinaSpriteGetir((h % 2 == 0) ? "cali_1" : "cali_2");
            if (caliBmp != null)
            {
                float gw = 9f * s;
                float gh = 4f * s;
                g.FillEllipse(AgacSpriteGolgeFircasi, p.X - gw * 0.45f, p.Y - gh * 0.55f, gw, gh);
                float hedefH = 7.5f * s;
                float hedefW = hedefH * ((float)caliBmp.Width / caliBmp.Height);
                g.DrawImage(caliBmp, p.X - hedefW * 0.5f, p.Y - hedefH + 1.5f * s, hedefW, hedefH);
                return;
            }

            Brush golgeF = aktifAgacGolgeFircasi ?? CaliGolgeFircasi;
            g.FillEllipse(golgeF, p.X - 8f * s, p.Y - 3f * s, 17f * s, 7f * s);
            LowPolyKureCiz(g, p.X + 3.5f * s, p.Y - 3.8f * s, 5.0f * s, LowPolyYesilPalet, 1);
            LowPolyKureCiz(g, p.X - 2.2f * s, p.Y - 4.6f * s, 5.8f * s, LowPolyYesilPalet, 0);
        }

        private void OkyanusArkaPlaniCiz(Graphics g, int w, int h, HavaDurumu hava, GunZamani gunZamani)
        {
            Color ustDeniz = Color.FromArgb(62, 166, 198);
            Color altDeniz = Color.FromArgb(40, 128, 162);
            if (gunZamani == GunZamani.Gece)
            {
                ustDeniz = Color.FromArgb(12, 24, 46);
                altDeniz = Color.FromArgb(7, 14, 30);
            }
            else if (gunZamani == GunZamani.Aksam)
            {
                ustDeniz = Color.FromArgb(72, 68, 108);
                altDeniz = Color.FromArgb(38, 46, 78);
            }
            else if (hava == HavaDurumu.Firtinali)
            {
                ustDeniz = Color.FromArgb(68, 128, 152);
                altDeniz = Color.FromArgb(48, 98, 122);
            }
            else if (hava == HavaDurumu.Yagmurlu)
            {
                ustDeniz = Color.FromArgb(84, 162, 184);
                altDeniz = Color.FromArgb(64, 140, 164);
            }
            else if (hava == HavaDurumu.Karli)
            {
                ustDeniz = Color.FromArgb(132, 174, 198);
                altDeniz = Color.FromArgb(98, 142, 168);
            }

            int cw = Math.Max(1, w);
            int ch = Math.Max(1, h);
            if (okyanusFircaCache == null || okyanusCacheW != cw || okyanusCacheH != ch ||
                okyanusCacheUst != ustDeniz || okyanusCacheAlt != altDeniz)
            {
                if (okyanusFircaCache != null) okyanusFircaCache.Dispose();
                okyanusFircaCache = new LinearGradientBrush(new Rectangle(0, 0, cw, ch), ustDeniz, altDeniz, 90f);
                okyanusCacheW = cw;
                okyanusCacheH = ch;
                okyanusCacheUst = ustDeniz;
                okyanusCacheAlt = altDeniz;
            }
            g.FillRectangle(okyanusFircaCache, 0, 0, w, h);
        }

        private void OkyanusDalgalariCiz(Graphics g, int w, int h)
        {
            int kayma = (AnimasyonAdimi / 2) % 60;
            for (int y = 35; y < h; y += 65)
            {
                for (int x = -60 + kayma; x < w; x += 130)
                {
                    g.DrawArc(DenizDalgaKalemi, x, y, 36, 10, 0, 180);
                }
            }
        }

        private static Color MevsimAnaKaraRengi(Mevsim mevsim, HavaDurumu hava)
        {
            if (hava == HavaDurumu.Karli)
            {
                return Color.FromArgb(204, 212, 218);
            }
            switch (mevsim)
            {
                case Mevsim.Yaz:
                    return Color.FromArgb(112, 128, 84);
                case Mevsim.Sonbahar:
                    return Color.FromArgb(132, 122, 86);
                case Mevsim.Kis:
                    return Color.FromArgb(132, 142, 136);
                case Mevsim.Ilkbahar:
                default:
                    return Color.FromArgb(116, 134, 92);
            }
        }

        private static Color[] MevsimYamaRenkleri(Mevsim mevsim, HavaDurumu hava)
        {
            if (hava == HavaDurumu.Karli)
            {
                return new Color[]
                {
                    Color.FromArgb(192, 202, 210),
                    Color.FromArgb(216, 222, 228),
                    Color.FromArgb(198, 208, 216)
                };
            }
            switch (mevsim)
            {
                case Mevsim.Yaz:
                    return new Color[]
                    {
                        Color.FromArgb(100, 118, 76),
                        Color.FromArgb(124, 138, 92),
                        Color.FromArgb(108, 124, 80)
                    };
                case Mevsim.Sonbahar:
                    return new Color[]
                    {
                        Color.FromArgb(124, 110, 74),
                        Color.FromArgb(142, 130, 92),
                        Color.FromArgb(118, 116, 78)
                    };
                case Mevsim.Kis:
                    return new Color[]
                    {
                        Color.FromArgb(122, 134, 128),
                        Color.FromArgb(144, 152, 146),
                        Color.FromArgb(128, 138, 132)
                    };
                case Mevsim.Ilkbahar:
                default:
                    return new Color[]
                    {
                        Color.FromArgb(104, 124, 84),
                        Color.FromArgb(128, 144, 100),
                        Color.FromArgb(110, 128, 88)
                    };
            }
        }

        private void KarasalArkaPlaniCiz(Graphics g, int w, int h, Mevsim mevsim, HavaDurumu hava, GunZamani gunZamani)
        {
            Color baz = MevsimAnaKaraRengi(mevsim, hava);
            Color ustKara = AtmosferliKaraRengi(baz, hava, gunZamani);
            Color altBaz = Color.FromArgb(
                Math.Max(0, baz.R - 14),
                Math.Max(0, baz.G - 12),
                Math.Max(0, baz.B - 12));
            Color altKara = AtmosferliKaraRengi(altBaz, hava, gunZamani);

            int cw = Math.Max(1, w);
            int ch = Math.Max(1, h);
            if (okyanusFircaCache == null || okyanusCacheW != cw || okyanusCacheH != ch ||
                okyanusCacheUst != ustKara || okyanusCacheAlt != altKara)
            {
                if (okyanusFircaCache != null) okyanusFircaCache.Dispose();
                okyanusFircaCache = new LinearGradientBrush(new Rectangle(0, 0, cw, ch), ustKara, altKara, 90f);
                okyanusCacheW = cw;
                okyanusCacheH = ch;
                okyanusCacheUst = ustKara;
                okyanusCacheAlt = altKara;
            }
            g.FillRectangle(okyanusFircaCache, 0, 0, w, h);
        }

        private static int CevreHash(int tohum, int a, int b)
        {
            unchecked
            {
                int h = tohum * 374761393 + a * 668265263 + b * 2147483647;
                h = (h ^ (h >> 13)) * 1274126177;
                return h ^ (h >> 16);
            }
        }

        private bool SektorKaraMi(SehirMotoru motor, int sr, int sc)
        {
            // sr, sc ∈ {-1, 0, 1}; (0,0) oynanabilir merkez her zaman kara
            if (sr == 0 && sc == 0) return true;
            if (sr == -1 && sc == 0) return !motor.KuzeyDenizMi;
            if (sr == 1 && sc == 0) return !motor.GuneyDenizMi;
            if (sr == 0 && sc == -1) return !motor.BatiDenizMi;
            if (sr == 0 && sc == 1) return !motor.DoguDenizMi;
            // Köşe sektörleri: her iki komşu kenar da karaysa kara
            bool rKara = (sr == -1) ? !motor.KuzeyDenizMi : !motor.GuneyDenizMi;
            bool cKara = (sc == -1) ? !motor.BatiDenizMi : !motor.DoguDenizMi;
            return rKara && cKara;
        }

        private Color AtmosferliKaraRengi(Color baz, HavaDurumu hava, GunZamani gunZamani)
        {
            float r = baz.R;
            float gr = baz.G;
            float b = baz.B;
            if (gunZamani == GunZamani.Gece)
            {
                r *= 0.24f; gr *= 0.30f; b *= 0.34f;
            }
            else if (gunZamani == GunZamani.Aksam)
            {
                r *= 0.72f; gr *= 0.68f; b *= 0.66f;
            }
            else if (hava == HavaDurumu.Firtinali)
            {
                r *= 0.74f; gr *= 0.78f; b *= 0.78f;
            }
            else if (hava == HavaDurumu.Yagmurlu)
            {
                r *= 0.84f; gr *= 0.88f; b *= 0.86f;
            }
            return Color.FromArgb(
                Math.Max(0, Math.Min(255, (int)r)),
                Math.Max(0, Math.Min(255, (int)gr)),
                Math.Max(0, Math.Min(255, (int)b)));
        }

        private float KiyiDalgaOfseti(int tohum, int kenarId, float t, float ekPay)
        {
            float faz1 = ((Math.Abs(CevreHash(tohum, kenarId, 17)) % 628) / 100.0f);
            float faz2 = ((Math.Abs(CevreHash(tohum, kenarId, 53)) % 628) / 100.0f);
            float w = (float)(Math.Sin(t * Math.PI * 2.0 * 1.6 + faz1) * 0.55
                + Math.Cos(t * Math.PI * 2.0 * 3.1 + faz2) * 0.25);
            return ekPay + 1.15f + w;
        }

        /// <summary>
        /// Şehrin kara/deniz coğrafyasına göre organik, kıvrımlı dev kıta çokgeni üretir.
        /// Kara kenarları ufka (dis karo) uzanır; deniz kenarları yumuşak sinüs kıvrımlı doğal sahil oluşturur.
        /// </summary>
        private PointF[] OrganikKitaPoligonuOlustur(SehirMotoru motor, int n, float kokX, float kokY, float dis, float kiyiEkPay)
        {
            int tohum = motor.HaritaTohmu;
            int adim = 20;
            List<PointF> noktalar = new List<PointF>(adim * 4 + 16);

            bool kDen = motor.KuzeyDenizMi;
            bool dDen = motor.DoguDenizMi;
            bool gDen = motor.GuneyDenizMi;
            bool bDen = motor.BatiDenizMi;

            float minR = kDen ? 0f : -dis;
            float maxR = gDen ? n : n + dis;
            float minC = bDen ? 0f : -dis;
            float maxC = dDen ? n : n + dis;

            // 1) Kuzey kenarı (Batı -> Doğu)
            for (int i = 0; i <= adim; i++)
            {
                float u = i / (float)adim;
                float c = minC + (maxC - minC) * u;
                float r;
                if (kDen)
                {
                    float kenarYumusat = 1.0f;
                    if (bDen && u < 0.14f) kenarYumusat = 0.35f + 0.65f * (u / 0.14f);
                    if (dDen && u > 0.86f) kenarYumusat = 0.35f + 0.65f * ((1f - u) / 0.14f);
                    r = -KiyiDalgaOfseti(tohum, 0, Math.Max(0f, Math.Min(1f, c / n)), kiyiEkPay) * kenarYumusat;
                }
                else
                {
                    r = -dis;
                }
                noktalar.Add(IzometrikNokta(r, c, 0f, kokX, kokY));
            }

            // 2) Doğu kenarı (Kuzey -> Güney)
            for (int i = 1; i <= adim; i++)
            {
                float u = i / (float)adim;
                float r = minR + (maxR - minR) * u;
                float c;
                if (dDen)
                {
                    float kenarYumusat = 1.0f;
                    if (kDen && u < 0.14f) kenarYumusat = 0.35f + 0.65f * (u / 0.14f);
                    if (gDen && u > 0.86f) kenarYumusat = 0.35f + 0.65f * ((1f - u) / 0.14f);
                    c = n + KiyiDalgaOfseti(tohum, 1, Math.Max(0f, Math.Min(1f, r / n)), kiyiEkPay) * kenarYumusat;
                }
                else
                {
                    c = n + dis;
                }
                noktalar.Add(IzometrikNokta(r, c, 0f, kokX, kokY));
            }

            // 3) Güney kenarı (Doğu -> Batı)
            for (int i = 1; i <= adim; i++)
            {
                float u = i / (float)adim;
                float c = maxC - (maxC - minC) * u;
                float r;
                if (gDen)
                {
                    float kenarYumusat = 1.0f;
                    if (dDen && u < 0.14f) kenarYumusat = 0.35f + 0.65f * (u / 0.14f);
                    if (bDen && u > 0.86f) kenarYumusat = 0.35f + 0.65f * ((1f - u) / 0.14f);
                    r = n + KiyiDalgaOfseti(tohum, 2, Math.Max(0f, Math.Min(1f, c / n)), kiyiEkPay) * kenarYumusat;
                }
                else
                {
                    r = n + dis;
                }
                noktalar.Add(IzometrikNokta(r, c, 0f, kokX, kokY));
            }

            // 4) Batı kenarı (Güney -> Kuzey)
            for (int i = 1; i < adim; i++)
            {
                float u = i / (float)adim;
                float r = maxR - (maxR - minR) * u;
                float c;
                if (bDen)
                {
                    float kenarYumusat = 1.0f;
                    if (gDen && u < 0.14f) kenarYumusat = 0.35f + 0.65f * (u / 0.14f);
                    if (kDen && u > 0.86f) kenarYumusat = 0.35f + 0.65f * ((1f - u) / 0.14f);
                    c = -KiyiDalgaOfseti(tohum, 3, Math.Max(0f, Math.Min(1f, r / n)), kiyiEkPay) * kenarYumusat;
                }
                else
                {
                    c = -dis;
                }
                noktalar.Add(IzometrikNokta(r, c, 0f, kokX, kokY));
            }

            return noktalar.ToArray();
        }

        private void DisKaraSektorleriniCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY)
        {
            float dis = 96.0f;
            int tohum = motor.HaritaTohmu;
            AktifZeminFircalariniGuncelle(motor.MevcutMevsim, motor.MevcutHava, motor.MevcutGunZamani);

            // 1) Deniz varsa sığ turkuaz su halesi ve hafif köpük dalga katmanı
            if (motor.DenizKenarSayisi > 0)
            {
                float nefes = (float)Math.Sin(AnimasyonAdimi * 0.08) * 0.16f;
                PointF[] derinSig = OrganikKitaPoligonuOlustur(motor, n, kokX, kokY, dis, 3.6f);
                PointF[] ortaSig = OrganikKitaPoligonuOlustur(motor, n, kokX, kokY, dis, 1.85f + nefes * 0.5f);
                PointF[] kopukHat = OrganikKitaPoligonuOlustur(motor, n, kokX, kokY, dis, 0.32f + nefes * 0.35f);

                Color derinTurkuaz = motor.MevcutGunZamani == GunZamani.Gece
                    ? Color.FromArgb(16, 48, 72)
                    : (motor.MevcutGunZamani == GunZamani.Aksam ? Color.FromArgb(52, 108, 134) : Color.FromArgb(88, 198, 214));
                Color acikTurkuaz = motor.MevcutGunZamani == GunZamani.Gece
                    ? Color.FromArgb(24, 68, 92)
                    : (motor.MevcutGunZamani == GunZamani.Aksam ? Color.FromArgb(72, 138, 158) : Color.FromArgb(128, 224, 232));

                using (Brush bDerin = new SolidBrush(derinTurkuaz))
                using (Brush bAcik = new SolidBrush(acikTurkuaz))
                using (Pen kopukPen = new Pen(Color.FromArgb(165, 236, 252, 255), Math.Max(2f, 4.5f * Zoom)))
                {
                    g.FillPolygon(bDerin, derinSig);
                    g.FillPolygon(bAcik, ortaSig);
                    g.DrawPolygon(kopukPen, kopukHat);
                }

                // 2) Kıvrımlı sıcak kumsal sahil şeridi
                PointF[] kumsal = OrganikKitaPoligonuOlustur(motor, n, kokX, kokY, dis, 0.0f);
                Color kumRenk = AtmosferliKaraRengi(Color.FromArgb(234, 222, 184), motor.MevcutHava, motor.MevcutGunZamani);
                using (Brush kumFirca = new SolidBrush(kumRenk))
                {
                    g.FillPolygon(kumFirca, kumsal);
                }
            }

            // 3) Oyun alanıyla %100 aynı tonda, kesintisiz organik ana kara/çayır örtüsü
            PointF[] kara = OrganikKitaPoligonuOlustur(motor, n, kokX, kokY, dis, -0.78f);
            Color anaCayir = AtmosferliKaraRengi(MevsimAnaKaraRengi(motor.MevcutMevsim, motor.MevcutHava), motor.MevcutHava, motor.MevcutGunZamani);
            using (Brush karaFirca = new SolidBrush(anaCayir))
            {
                g.FillPolygon(karaFirca, kara);
            }

            // 4) Yumuşak organik çayır/koruluk ton yamaları (önbellekli mevsim fırçalarıyla 0 tahsis)
            for (int sr = -1; sr <= 1; sr++)
            {
                for (int sc = -1; sc <= 1; sc++)
                {
                    if (sr == 0 && sc == 0) continue;
                    if (!SektorKaraMi(motor, sr, sc)) continue;

                    float r0 = (sr == -1) ? -42f : (sr == 0 ? 0f : n);
                    float r1 = (sr == -1) ? 0f : (sr == 0 ? n : n + 42f);
                    float c0 = (sc == -1) ? -42f : (sc == 0 ? 0f : n);
                    float c1 = (sc == -1) ? 0f : (sc == 0 ? n : n + 42f);

                    int yamaSayi = (sr == 0 || sc == 0) ? 18 : 12;
                    for (int i = 0; i < yamaSayi; i++)
                    {
                        int h1 = Math.Abs(CevreHash(tohum + 19, sr * 17 + i, sc * 29));
                        int h2 = Math.Abs(CevreHash(tohum + 43, sr * 31, sc * 13 + i));
                        float mr = r0 + 2f + (h1 % 100) / 100f * Math.Max(4f, (r1 - r0) - 4f);
                        float mc = c0 + 2f + (h2 % 100) / 100f * Math.Max(4f, (c1 - c0) - 4f);
                        float rx = 2.6f + (h1 % 5);
                        float rc = 2.6f + (h2 % 5);

                        PointF[] blob = new PointF[10];
                        for (int k = 0; k < 10; k++)
                        {
                            double ang = (k / 10.0) * Math.PI * 2.0;
                            float jitter = 0.78f + ((Math.Abs(CevreHash(h1, k, h2)) % 45) / 100f);
                            float br = mr + (float)Math.Sin(ang) * rx * jitter;
                            float bc = mc + (float)Math.Cos(ang) * rc * jitter;
                            blob[k] = IzometrikNokta(br, bc, 0f, kokX, kokY);
                        }
                        Brush yb = aktifYamaFircaCache[(h1 + i) % 3] ?? YamaFircaIlkbahar[(h1 + i) % 3];
                        g.FillPolygon(yb, blob);
                    }
                }
            }

            // 5) Yalnızca harita kenarında GERÇEKTEN yol olan karelerden, birebir aynı genişlik/renk/şeritle dışarı uzat
            DisBaglantiYollariniCiz(g, motor, n, kokX, kokY, dis);

            float vw = g.VisibleClipBounds.Width;
            float vh = g.VisibleClipBounds.Height;

            // 6) Sınırın hemen dışından başlayarak içerisiyle uyumlu low-poly ağaçlar
            //    (Sürekli sıradağların içine düşen ağaçlar elenir; dağ eteğindeki çamları AraziAgi çizer!)
            AraziAgiVerileriniHazirla(motor);
            List<PointF> agacNoktalari = new List<PointF>(420);
            for (int sr = -1; sr <= 1; sr++)
            {
                for (int sc = -1; sc <= 1; sc++)
                {
                    if (sr == 0 && sc == 0) continue;
                    if (!SektorKaraMi(motor, sr, sc)) continue;

                    float r0 = (sr == -1) ? -32f : (sr == 0 ? 0.2f : n + 0.6f);
                    float r1 = (sr == -1) ? -0.6f : (sr == 0 ? n - 0.2f : n + 32f);
                    float c0 = (sc == -1) ? -32f : (sc == 0 ? 0.2f : n + 0.6f);
                    float c1 = (sc == -1) ? -0.6f : (sc == 0 ? n - 0.2f : n + 32f);

                    int adet = (sr == 0 || sc == 0) ? 340 : 180;
                    for (int i = 0; i < adet; i++)
                    {
                        int ha = Math.Abs(CevreHash(tohum + 73, sr * 41 + i * 3, sc * 29 + i));
                        int hb = Math.Abs(CevreHash(tohum + 109, sr * 19 + i, sc * 47 + i * 5));
                        float ar = r0 + (ha % 1000) / 1000f * Math.Max(0.5f, r1 - r0);
                        float ac = c0 + (hb % 1000) / 1000f * Math.Max(0.5f, c1 - c0);

                        // Kenarda gerçek bir yol uzantısı varsa o yolun üstüne ağaç koyma!
                        if (sr == -1 && motor.YolVarMi(0, Math.Max(0, Math.Min(n - 1, (int)ac)))) continue;
                        if (sr == 1 && motor.YolVarMi(n - 1, Math.Max(0, Math.Min(n - 1, (int)ac)))) continue;
                        if (sc == -1 && motor.YolVarMi(Math.Max(0, Math.Min(n - 1, (int)ar)), 0)) continue;
                        if (sc == 1 && motor.YolVarMi(Math.Max(0, Math.Min(n - 1, (int)ar)), n - 1)) continue;

                        // Sadece düz/vadi dış bölgesine ağaç yerleştir (sıradağ üzerini AraziAgi çamlarıyla doldurur)
                        if (SurekliYukseklikGetir(ar, ac) > 3.5f) continue;

                        PointF ekran = IzometrikNokta(ar, ac, 0f, kokX, kokY);
                        if (vw > 0 && vh > 0 && (ekran.X < -120 || ekran.X > vw + 120 || ekran.Y < -140 || ekran.Y > vh + 140))
                        {
                            continue;
                        }
                        agacNoktalari.Add(new PointF(ar, ac));
                    }
                }
            }

            // Ekran Y koordinatına göre arkadan öne sırala (360° kamera uyumlu)
            agacNoktalari.Sort((a, b) =>
            {
                float ya = IzometrikNokta(a.X, a.Y, 0f, kokX, kokY).Y;
                float yb = IzometrikNokta(b.X, b.Y, 0f, kokX, kokY).Y;
                return ya.CompareTo(yb);
            });

            for (int i = 0; i < agacNoktalari.Count; i++)
            {
                PointF ap = agacNoktalari[i];
                int h = Math.Abs(CevreHash(tohum + 131, (int)(ap.X * 10), (int)(ap.Y * 10)));
                float olcek = 0.78f + (h % 34) / 100f;
                bool pembe = (h % 14 == 0);
                LowPolyAgacCiz(g, kokX, kokY, ap.X, ap.Y, olcek, pembe);
            }
        }

        private void DisBaglantiYollariniCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY, float dis)
        {
            // Sadece kara kenarında GERÇEKTEN yol olan karelerden, birebir aynı genişlik, kaldırım, asfalt ve şeritlerle devam et!
            if (!motor.KuzeyDenizMi)
            {
                for (int c = 0; c < n; c++)
                {
                    AraziTipi t = motor.AraziTipiGetir(0, c);
                    if (t == AraziTipi.TekSeritliYol || t == AraziTipi.CiftSeritliYol)
                        KenarYolUzantisiCiz(g, motor, -dis, c, 0f, c + 1f, true, t == AraziTipi.CiftSeritliYol, kokX, kokY);
                }
            }
            if (!motor.GuneyDenizMi)
            {
                for (int c = 0; c < n; c++)
                {
                    AraziTipi t = motor.AraziTipiGetir(n - 1, c);
                    if (t == AraziTipi.TekSeritliYol || t == AraziTipi.CiftSeritliYol)
                        KenarYolUzantisiCiz(g, motor, n, c, n + dis, c + 1f, true, t == AraziTipi.CiftSeritliYol, kokX, kokY);
                }
            }
            if (!motor.BatiDenizMi)
            {
                for (int r = 0; r < n; r++)
                {
                    AraziTipi t = motor.AraziTipiGetir(r, 0);
                    if (t == AraziTipi.TekSeritliYol || t == AraziTipi.CiftSeritliYol)
                        KenarYolUzantisiCiz(g, motor, r, -dis, r + 1f, 0f, false, t == AraziTipi.CiftSeritliYol, kokX, kokY);
                }
            }
            if (!motor.DoguDenizMi)
            {
                for (int r = 0; r < n; r++)
                {
                    AraziTipi t = motor.AraziTipiGetir(r, n - 1);
                    if (t == AraziTipi.TekSeritliYol || t == AraziTipi.CiftSeritliYol)
                        KenarYolUzantisiCiz(g, motor, r, n, r + 1f, n + dis, false, t == AraziTipi.CiftSeritliYol, kokX, kokY);
                }
            }
        }

        private void KenarYolUzantisiCiz(Graphics g, SehirMotoru motor,
            float r0, float c0, float r1, float c1, bool rYonluMu, bool ciftSeritMi, float kokX, float kokY)
        {
            Color kaldirimRenk = ciftSeritMi ? Color.FromArgb(166, 170, 174) : Color.FromArgb(154, 158, 162);
            Color asfaltRenk = ciftSeritMi ? Color.FromArgb(50, 52, 56) : Color.FromArgb(68, 70, 74);
            float pay = ciftSeritMi ? 0.04f : 0.14f;

            PointF[] kaldirim = new PointF[]
            {
                IzometrikNokta(r0, c0, 0f, kokX, kokY),
                IzometrikNokta(r0, c1, 0f, kokX, kokY),
                IzometrikNokta(r1, c1, 0f, kokX, kokY),
                IzometrikNokta(r1, c0, 0f, kokX, kokY)
            };
            using (Brush kf = new SolidBrush(AtmosferliKaraRengi(kaldirimRenk, motor.MevcutHava, motor.MevcutGunZamani)))
            {
                g.FillPolygon(kf, kaldirim);
            }

            float ar0 = rYonluMu ? r0 : r0 + pay;
            float ar1 = rYonluMu ? r1 : r1 - pay;
            float ac0 = rYonluMu ? c0 + pay : c0;
            float ac1 = rYonluMu ? c1 - pay : c1;

            PointF[] asfalt = new PointF[]
            {
                IzometrikNokta(ar0, ac0, 0.5f, kokX, kokY),
                IzometrikNokta(ar0, ac1, 0.5f, kokX, kokY),
                IzometrikNokta(ar1, ac1, 0.5f, kokX, kokY),
                IzometrikNokta(ar1, ac0, 0.5f, kokX, kokY)
            };
            using (Brush af = new SolidBrush(AtmosferliKaraRengi(asfaltRenk, motor.MevcutHava, motor.MevcutGunZamani)))
            {
                g.FillPolygon(af, asfalt);
            }

            if (ciftSeritMi)
            {
                using (Pen sariRefuj = new Pen(Color.FromArgb(250, 204, 21), Math.Max(1.2f, 1.8f * Zoom)))
                using (Pen beyazSerit = new Pen(Color.FromArgb(225, 248, 250, 252), Math.Max(1f, 1.3f * Zoom)))
                {
                    beyazSerit.DashStyle = DashStyle.Dash;
                    if (rYonluMu)
                    {
                        g.DrawLine(sariRefuj, IzometrikNokta(r0, c0 + 0.48f, 0.7f, kokX, kokY), IzometrikNokta(r1, c0 + 0.48f, 0.7f, kokX, kokY));
                        g.DrawLine(sariRefuj, IzometrikNokta(r0, c0 + 0.52f, 0.7f, kokX, kokY), IzometrikNokta(r1, c0 + 0.52f, 0.7f, kokX, kokY));
                        g.DrawLine(beyazSerit, IzometrikNokta(r0, c0 + 0.26f, 0.7f, kokX, kokY), IzometrikNokta(r1, c0 + 0.26f, 0.7f, kokX, kokY));
                        g.DrawLine(beyazSerit, IzometrikNokta(r0, c0 + 0.74f, 0.7f, kokX, kokY), IzometrikNokta(r1, c0 + 0.74f, 0.7f, kokX, kokY));
                    }
                    else
                    {
                        g.DrawLine(sariRefuj, IzometrikNokta(r0 + 0.48f, c0, 0.7f, kokX, kokY), IzometrikNokta(r0 + 0.48f, c1, 0.7f, kokX, kokY));
                        g.DrawLine(sariRefuj, IzometrikNokta(r0 + 0.52f, c0, 0.7f, kokX, kokY), IzometrikNokta(r0 + 0.52f, c1, 0.7f, kokX, kokY));
                        g.DrawLine(beyazSerit, IzometrikNokta(r0 + 0.26f, c0, 0.7f, kokX, kokY), IzometrikNokta(r0 + 0.26f, c1, 0.7f, kokX, kokY));
                        g.DrawLine(beyazSerit, IzometrikNokta(r0 + 0.74f, c0, 0.7f, kokX, kokY), IzometrikNokta(r0 + 0.74f, c1, 0.7f, kokX, kokY));
                    }
                }
            }
            else
            {
                using (Pen serit = new Pen(Color.FromArgb(225, 248, 250, 252), Math.Max(1f, 1.4f * Zoom)))
                {
                    serit.DashStyle = DashStyle.Dash;
                    if (rYonluMu)
                        g.DrawLine(serit, IzometrikNokta(r0, c0 + 0.5f, 0.6f, kokX, kokY), IzometrikNokta(r1, c0 + 0.5f, 0.6f, kokX, kokY));
                    else
                        g.DrawLine(serit, IzometrikNokta(r0 + 0.5f, c0, 0.6f, kokX, kokY), IzometrikNokta(r0 + 0.5f, c1, 0.6f, kokX, kokY));
                }
            }
        }

        private void KiyiVeSinirCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY)
        {
            // Güney denizse kıyıya bağlı küçük ahşap iskele
            if (motor.GuneyDenizMi)
            {
                IzometrikKutuCiz(g, kokX, kokY, n + 0.1f, 9.7f, n + 1.55f, 10.35f, -2f, 2f,
                    Color.FromArgb(196, 148, 96), Color.FromArgb(160, 116, 70), Color.FromArgb(136, 96, 56));
            }
        }

        private void OyunSiniriCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY)
        {
            // İç ve dış alan kesintisiz tek bir kıta gibi görünsün diye yapay kesik çizgi sınırı kaldırıldı.
        }

        private void AnaOyunZeminiCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY)
        {
            PointF cUst = IzometrikNokta(0f, 0f, 0f, kokX, kokY);
            PointF cSag = IzometrikNokta(0f, n, 0f, kokX, kokY);
            PointF cAlt = IzometrikNokta(n, n, 0f, kokX, kokY);
            PointF cSol = IzometrikNokta(n, 0f, 0f, kokX, kokY);
            Color zeminRenk = AtmosferliKaraRengi(MevsimAnaKaraRengi(motor.MevcutMevsim, motor.MevcutHava), motor.MevcutHava, motor.MevcutGunZamani);
            using (Brush anaCayir = new SolidBrush(zeminRenk))
            {
                g.FillPolygon(anaCayir, new PointF[] { cUst, cSag, cAlt, cSol });
            }
        }

        private void YelkenliTekneleriCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY)
        {
            if (motor.DenizKenarSayisi == 0) return;

            float salinim = (float)Math.Sin(AnimasyonAdimi * 0.08) * 0.18f;
            if (motor.GuneyDenizMi)
            {
                YelkenliTekneCiz(g, kokX, kokY, n + 4.4f + salinim, 11.4f);
                YelkenliTekneCiz(g, kokX, kokY, n + 5.2f, 8.2f - salinim);
            }
            if (motor.KuzeyDenizMi)
            {
                YelkenliTekneCiz(g, kokX, kokY, -4.6f - salinim, 9.8f);
            }
            if (motor.DoguDenizMi)
            {
                YelkenliTekneCiz(g, kokX, kokY, 10.5f, n + 4.6f + salinim);
            }
            if (motor.BatiDenizMi)
            {
                YelkenliTekneCiz(g, kokX, kokY, 8.8f + salinim, -4.6f);
            }
        }

        private void YelkenliTekneCiz(Graphics g, float kokX, float kokY, float gr, float gc)
        {
            PointF p = IzometrikNokta(gr, gc, -4f, kokX, kokY);
            float s = Zoom;
            PointF[] govde = new PointF[]
            {
                new PointF(p.X - 9f * s, p.Y),
                new PointF(p.X + 9f * s, p.Y),
                new PointF(p.X + 5f * s, p.Y + 4f * s),
                new PointF(p.X - 5f * s, p.Y + 4f * s)
            };
            PointF[] yelken = new PointF[]
            {
                new PointF(p.X, p.Y - 13f * s),
                new PointF(p.X + 7f * s, p.Y - 1f * s),
                new PointF(p.X, p.Y - 1f * s)
            };
            using (Brush tekneFirca = new SolidBrush(Color.FromArgb(214, 104, 74)))
            {
                g.FillPolygon(tekneFirca, govde);
            }
            g.FillPolygon(Brushes.White, yelken);
        }

        private void AraziYamacYuzleriniCiz(Graphics g, SehirMotoru motor, int n, int r, int c, int yuk, float zUst, float kokX, float kokY)
        {
            // 4 komşu kenar: Kuzey (r-1), Güney (r+1), Batı (c-1), Doğu (c+1)
            // Yalnızca komşudan yüksek olan kenarlarda izometrik kaya/toprak falez yüzü çiz.
            int[] komsuR = new int[] { r - 1, r + 1, r, r };
            int[] komsuC = new int[] { c, c, c - 1, c + 1 };
            float[] k0r = new float[] { r, r + 1f, r, r };
            float[] k0c = new float[] { c, c + 1f, c, c + 1f };
            float[] k1r = new float[] { r, r + 1f, r + 1f, r + 1f };
            float[] k1c = new float[] { c + 1f, c, c, c + 1f };
            // Dışa bakan kenar normalleri (güneş yönü: (-0.60, -0.50))
            float[] normR = new float[] { -1f, 1f, 0f, 0f };
            float[] normC = new float[] { 0f, 0f, -1f, 1f };

            Brush ustBand = aktifFalezUstFirca;
            float bandYuk = Math.Min(4.5f, zUst * 0.28f);

            for (int d = 0; d < 4; d++)
            {
                int kr = komsuR[d];
                int kc = komsuC[d];
                // Dış harita sınırında yapay kare duvar oluşturma! (İç ve dış arazi dikişsiz birleşir)
                if (kr < 0 || kr >= n || kc < 0 || kc >= n) continue;
                int komsuYuk = motor.YukseklikGetir(kr, kc);
                if (komsuYuk >= yuk) continue;

                float zAlt = ZeminYukPx(komsuYuk);
                float isik = normR[d] * (-0.62f) + normC[d] * (-0.50f);
                Brush yuzFirca;
                if (yuk == 1)
                {
                    // Alçak yeşil tepeler: yumuşak çim/kar yamacı (koyu duvar izi oluşturmaz!)
                    yuzFirca = isik > 0.25f ? aktifTepeYuzAcikFirca : (isik > -0.25f ? aktifTepeYuzOrtaFirca : aktifTepeYuzKoyuFirca);
                }
                else
                {
                    yuzFirca = isik > 0.25f ? aktifFalezAcikFirca : (isik > -0.25f ? aktifFalezOrtaFirca : aktifFalezKoyuFirca);
                }

                // Anti-alias dikiş çizgisini önlemek için üst kenarı 0.8f yukarı, alt kenarı 0.4f aşağı hafif taşır
                PointF u0 = IzometrikNokta(k0r[d], k0c[d], zUst + 0.8f, kokX, kokY);
                PointF u1 = IzometrikNokta(k1r[d], k1c[d], zUst + 0.8f, kokX, kokY);
                PointF a1 = IzometrikNokta(k1r[d], k1c[d], zAlt - 0.4f, kokX, kokY);
                PointF a0 = IzometrikNokta(k0r[d], k0c[d], zAlt - 0.4f, kokX, kokY);

                kureQuadBuf[0] = u0;
                kureQuadBuf[1] = u1;
                kureQuadBuf[2] = a1;
                kureQuadBuf[3] = a0;
                g.FillPolygon(yuzFirca, kureQuadBuf);

                // Kaya falez üstünde ince çim/kar şapka bandı
                if (yuk >= 2 && ustBand != null && (zUst - zAlt) >= 5f)
                {
                    float zBand = zUst - bandYuk;
                    kureQuadBuf[0] = u0;
                    kureQuadBuf[1] = u1;
                    kureQuadBuf[2] = IzometrikNokta(k1r[d], k1c[d], zBand, kokX, kokY);
                    kureQuadBuf[3] = IzometrikNokta(k0r[d], k0c[d], zBand, kokX, kokY);
                    g.FillPolygon(ustBand, kureQuadBuf);
                }
            }
        }

        private readonly PointF[] kureQuadBuf = new PointF[4];

        /// <summary>
        /// 3D dünya uzayında gerçek yüzey normalleri ve güneş gölgelendirmesiyle
        /// çok yüzeyli (faceted) low-poly dağ zirvesi çizer.
        /// 90°/360° kamera dönüşünde yüz sırası, ışık/gölge ve kar şapkası bozulmaz.
        /// </summary>
        private void LowPolyDagZirvesiCiz(Graphics g, float kokX, float kokY, float mr, float mc,
            float zTaban, float yukseklik, float yaricap, int tohum, Mevsim mevsim, HavaDurumu hava, bool omuzEkle)
        {
            const int KENAR = 6;
            float[] vr = new float[KENAR];
            float[] vc = new float[KENAR];
            PointF[] tabanP = new PointF[KENAR];

            float faz = ((Math.Abs(tohum) % 360) / 180f) * (float)Math.PI;
            for (int i = 0; i < KENAR; i++)
            {
                float aci = faz + i * (float)(Math.PI * 2.0 / KENAR);
                float j = 0.78f + ((Math.Abs(CevreHash(tohum, i, 17)) % 46) / 100f);
                vr[i] = mr + (float)Math.Sin(aci) * yaricap * j;
                vc[i] = mc + (float)Math.Cos(aci) * yaricap * j;
                tabanP[i] = IzometrikNokta(vr[i], vc[i], zTaban, kokX, kokY);
            }

            // Taban gölgesi (hafif yumuşak oturma)
            if (Zoom >= 0.35f)
            {
                g.FillPolygon(DagGolgeFircasi, tabanP);
            }

            // Zirve (hafif asimetrik sırt)
            float tepeR = mr + (((Math.Abs(tohum >> 3) % 100) - 50) / 100f) * yaricap * 0.24f;
            float tepeC = mc + (((Math.Abs(tohum >> 9) % 100) - 50) / 100f) * yaricap * 0.24f;
            float zTepe = zTaban + yukseklik;
            PointF tepeP = IzometrikNokta(tepeR, tepeC, zTepe, kokX, kokY);

            // Mevsimsel ve hava duyarlı kar sınırı (0 = taban, 1 = tepe)
            float karBas;
            if (hava == HavaDurumu.Karli)
            {
                karBas = 0.22f;
            }
            else if (mevsim == Mevsim.Kis)
            {
                karBas = yukseklik >= 48f ? 0.38f : 0.62f;
            }
            else if (mevsim == Mevsim.Sonbahar)
            {
                karBas = yukseklik >= 64f ? 0.56f : (yukseklik >= 46f ? 0.74f : 1.08f);
            }
            else
            {
                // İlkbahar / Yaz: yüksek dağ zirvelerinde alpin kar şapkası
                karBas = yukseklik >= 72f ? 0.58f : (yukseklik >= 52f ? 0.74f : 1.08f);
            }

            float etekUst = (hava == HavaDurumu.Karli) ? 0.14f : (yukseklik >= 60f ? 0.26f : 0.36f);

            // Yüzleri kamera derinliğine göre arkadan öne sırala
            int[] yuzSira = new int[KENAR];
            float[] yuzDerin = new float[KENAR];
            int n = Sabitler.HARITA_SATIR;
            for (int i = 0; i < KENAR; i++)
            {
                int j = (i + 1) % KENAR;
                yuzSira[i] = i;
                yuzDerin[i] = IzometrikDerinlik(
                    (vr[i] + vr[j] + tepeR) * 0.3333f,
                    (vc[i] + vc[j] + tepeC) * 0.3333f,
                    n);
            }
            Array.Sort(yuzDerin, yuzSira, 0, KENAR);

            // Sabit dünya güneş ışığı vektörü
            const float Lr = -0.60f;
            const float Lc = -0.48f;
            const float Lz = 0.64f;

            Pen kenarP = (Zoom >= 0.42f) ? aktifDagKenarKalemi : null;

            for (int s = 0; s < KENAR; s++)
            {
                int i = yuzSira[s];
                int j = (i + 1) % KENAR;

                // Üçgen dünya normali: (vJ - vI) × (tepe - vI)
                float ax = vr[j] - vr[i];
                float ay = vc[j] - vc[i];
                float bx = tepeR - vr[i];
                float by = tepeC - vc[i];
                float bz = yukseklik * 0.04f; // r,c birimlerine orantılı yükseklik

                float nr = ay * bz;
                float nc = -ax * bz;
                float nz = ax * by - ay * bx;
                // Normali dışa doğru yönlendir
                float ortaR = (vr[i] + vr[j]) * 0.5f - mr;
                float ortaC = (vc[i] + vc[j]) * 0.5f - mc;
                if (nr * ortaR + nc * ortaC < 0f)
                {
                    nr = -nr; nc = -nc; nz = -nz;
                }
                float nLen = (float)Math.Sqrt(nr * nr + nc * nc + nz * nz);
                if (nLen < 0.0001f) continue;
                float ndl = (nr * Lr + nc * Lc + nz * Lz) / nLen;
                float isik01 = Math.Max(0f, Math.Min(1f, (ndl + 0.72f) / 1.60f));

                int kayaIdx = (int)Math.Round((1f - isik01) * 4f);
                if (kayaIdx < 0) kayaIdx = 0;
                else if (kayaIdx > 4) kayaIdx = 4;

                int karIdx = (int)Math.Round((1f - isik01) * 3f);
                if (karIdx < 0) karIdx = 0;
                else if (karIdx > 3) karIdx = 3;

                int etekIdx = (int)Math.Round((1f - isik01) * 2f);
                if (etekIdx < 0) etekIdx = 0;
                else if (etekIdx > 2) etekIdx = 2;

                // Doğal testere-dişi geçiş oranları
                float jE = ((Math.Abs(CevreHash(tohum + 5, i, 29)) % 14) - 7) * 0.012f;
                float jK = ((Math.Abs(CevreHash(tohum + 9, i, 43)) % 16) - 8) * 0.012f;
                float eI = Math.Max(0.08f, Math.Min(0.45f, etekUst + jE));
                float eJ = Math.Max(0.08f, Math.Min(0.45f, etekUst - jE));
                float kI = Math.Max(eI + 0.08f, karBas + jK);
                float kJ = Math.Max(eJ + 0.08f, karBas - jK);

                // Ana kaya yüzeyi
                kureUcgenBuf[0] = tabanP[i];
                kureUcgenBuf[1] = tabanP[j];
                kureUcgenBuf[2] = tepeP;
                g.FillPolygon(aktifDagKayaFircalar[kayaIdx], kureUcgenBuf);

                // Alt mevsimsel etek bandı
                PointF ePI = IzometrikNokta(vr[i] + (tepeR - vr[i]) * eI, vc[i] + (tepeC - vc[i]) * eI, zTaban + yukseklik * eI, kokX, kokY);
                PointF ePJ = IzometrikNokta(vr[j] + (tepeR - vr[j]) * eJ, vc[j] + (tepeC - vc[j]) * eJ, zTaban + yukseklik * eJ, kokX, kokY);
                kureQuadBuf[0] = tabanP[i];
                kureQuadBuf[1] = tabanP[j];
                kureQuadBuf[2] = ePJ;
                kureQuadBuf[3] = ePI;
                g.FillPolygon(aktifDagEtekFircalar[etekIdx], kureQuadBuf);

                // Üst kar şapkası
                if (karBas < 0.99f)
                {
                    float ckI = Math.Min(0.95f, kI);
                    float ckJ = Math.Min(0.95f, kJ);
                    PointF kPI = IzometrikNokta(vr[i] + (tepeR - vr[i]) * ckI, vc[i] + (tepeC - vc[i]) * ckI, zTaban + yukseklik * ckI, kokX, kokY);
                    PointF kPJ = IzometrikNokta(vr[j] + (tepeR - vr[j]) * ckJ, vc[j] + (tepeC - vc[j]) * ckJ, zTaban + yukseklik * ckJ, kokX, kokY);
                    kureUcgenBuf[0] = kPI;
                    kureUcgenBuf[1] = kPJ;
                    kureUcgenBuf[2] = tepeP;
                    g.FillPolygon(aktifDagKarFircalar[karIdx], kureUcgenBuf);
                }

                if (kenarP != null)
                {
                    g.DrawLine(kenarP, tabanP[i], tepeP);
                }
            }

            // İkincil küçük omuz zirvesi (daha doğal Alp silüeti için)
            if (omuzEkle && yukseklik >= 72f && Zoom >= 0.42f)
            {
                float oAci = faz + 2.1f;
                float oR = mr + (float)Math.Sin(oAci) * yaricap * 0.62f;
                float oC = mc + (float)Math.Cos(oAci) * yaricap * 0.62f;
                LowPolyDagZirvesiCiz(g, kokX, kokY, oR, oC, zTaban, yukseklik * 0.54f, yaricap * 0.58f, tohum + 997, mevsim, hava, false);
            }
        }

        private void DagCamiCiz(Graphics g, float kokX, float kokY, float mr, float mc, float olcek, bool karliMi)
        {
            PointF taban = IzometrikNokta(mr, mc, 0f, kokX, kokY);
            float s = Zoom * olcek * 0.88f;
            if (s < 0.16f) return;

            Brush golgeF = aktifAgacGolgeFircasi ?? AgacGolgeFircasi;
            Brush govdeF = aktifAgacGovdeKoyuFirca ?? AgacKoyuKahveFircasi;
            Brush acikF = karliMi ? (aktifDagCamAcikFirca ?? DagCamKarFirca) : (aktifDagCamAcikFirca ?? DagCamAcikFirca);
            Brush koyuF = aktifDagCamKoyuFirca ?? DagCamKoyuFirca;

            g.FillEllipse(golgeF, taban.X - 6.5f * s, taban.Y - 2.4f * s, 13f * s, 5.2f * s);

            // Gövde
            kureQuadBuf[0] = new PointF(taban.X - 1.3f * s, taban.Y);
            kureQuadBuf[1] = new PointF(taban.X + 1.3f * s, taban.Y);
            kureQuadBuf[2] = new PointF(taban.X + 0.9f * s, taban.Y - 6.5f * s);
            kureQuadBuf[3] = new PointF(taban.X - 0.9f * s, taban.Y - 6.5f * s);
            g.FillPolygon(govdeF, kureQuadBuf);

            // 3 katlı doğal ladin/çam silüeti (sol güneşli, sağ gölgeli + karlı havada kar şapkalı uçlar)
            for (int k = 0; k < 3; k++)
            {
                float altY = taban.Y - (4.5f + k * 6.0f) * s;
                float tepeY = altY - (10.5f - k * 1.1f) * s;
                float gen = (9.2f - k * 2.1f) * s;

                kureUcgenBuf[0] = new PointF(taban.X - gen, altY);
                kureUcgenBuf[1] = new PointF(taban.X, altY + 2.0f * s);
                kureUcgenBuf[2] = new PointF(taban.X, tepeY);
                g.FillPolygon(acikF, kureUcgenBuf);

                kureUcgenBuf[0] = new PointF(taban.X, altY + 2.0f * s);
                kureUcgenBuf[1] = new PointF(taban.X + gen, altY);
                kureUcgenBuf[2] = new PointF(taban.X, tepeY);
                g.FillPolygon(koyuF, kureUcgenBuf);

                if (karliMi && s >= 0.28f)
                {
                    float ky = altY - (altY - tepeY) * 0.45f;
                    kureUcgenBuf[0] = new PointF(taban.X - gen * 0.56f, ky);
                    kureUcgenBuf[1] = new PointF(taban.X + gen * 0.56f, ky);
                    kureUcgenBuf[2] = new PointF(taban.X, tepeY);
                    g.FillPolygon(DagCamKarFirca, kureUcgenBuf);
                }
            }
        }

        private void ZeminKarosuCiz(Graphics g, SehirMotoru motor, int gr, int gc, int dr, int dc, int yuk,
            float kokX, float kokY)
        {
            PointF pUst = IzometrikNokta(gr, gc, 0f, kokX, kokY);
            PointF pSag = IzometrikNokta(gr, gc + 1f, 0f, kokX, kokY);
            PointF pAlt = IzometrikNokta(gr + 1f, gc + 1f, 0f, kokX, kokY);
            PointF pSol = IzometrikNokta(gr + 1f, gc, 0f, kokX, kokY);
            PointF[] karo = new PointF[] { pUst, pSag, pAlt, pSol };

            AraziTipi arazi = motor.AraziTipiGetir(dr, dc);
            Yapi bina = motor.HaritaHucresiGetir(dr, dc);

            if (yuk >= 2)
            {
                Brush dagZemin = (motor.MevcutHava == HavaDurumu.Karli || (yuk >= 3 && motor.MevcutMevsim == Mevsim.Kis))
                    ? aktifDagZeminKarFirca
                    : (yuk == 2 ? (aktifDagZeminEtekFirca ?? aktifFalezAcikFirca) : aktifDagZeminKayaFirca);
                g.FillPolygon(dagZemin ?? aktifFalezAcikFirca, karo);
                return;
            }

            if (yuk == 1)
            {
                // Tepe platosunun taban rengi ana zeminle aynı ton (alçak komşular üzerinde keskin geçiş yerine temiz dolgu)
                g.FillPolygon(aktifTepeYuzAcikFirca ?? aktifFalezUstFirca, karo);
            }

            if (arazi == AraziTipi.TekSeritliYol && bina == null)
            {
                TekSeritliYolKarosuCiz(g, motor, gr, gc, kokX, kokY, karo);
            }
            else if (arazi == AraziTipi.CiftSeritliYol && bina == null)
            {
                CiftSeritliBulvarKarosuCiz(g, motor, gr, gc, kokX, kokY, karo);
            }
            else if (arazi == AraziTipi.YikilmisBinaTopragi && bina == null)
            {
                YikilmisBinaTopragiZeminiCiz(g, gr, gc, dr, dc, kokX, kokY, karo);
            }
            else
            {
                DogalAciliYesilZeminCiz(g, gr, gc, dr, dc, kokX, kokY, bina == null);
            }
        }

        private void TekSeritliYolKarosuCiz(Graphics g, SehirMotoru motor, int gr, int gc, float kokX, float kokY, PointF[] karo)
        {
            bool kuzey = (gr > 0 && motor.YolVarMi(gr - 1, gc)) || (gr == 0 && !motor.KuzeyDenizMi);
            bool guney = (gr < Sabitler.HARITA_SATIR - 1 && motor.YolVarMi(gr + 1, gc)) || (gr == Sabitler.HARITA_SATIR - 1 && !motor.GuneyDenizMi);
            bool bati = (gc > 0 && motor.YolVarMi(gr, gc - 1)) || (gc == 0 && !motor.BatiDenizMi);
            bool dogu = (gc < Sabitler.HARITA_SUTUN - 1 && motor.YolVarMi(gr, gc + 1)) || (gc == Sabitler.HARITA_SUTUN - 1 && !motor.DoguDenizMi);

            // Kaldırım tabanı + ince bordür çizgisi
            using (Brush kaldirim = new SolidBrush(Color.FromArgb(154, 158, 162)))
            using (Pen bordur = new Pen(Color.FromArgb(72, 34, 36, 40), Math.Max(0.8f, 1.0f * Zoom)))
            {
                g.FillPolygon(kaldirim, karo);
                g.DrawPolygon(bordur, karo);
            }

            // Asfalt komşu yol olan kenarlarda tam birleşir (kesintisiz görünüm!)
            float rMin = kuzey ? 0.0f : 0.14f;
            float rMax = guney ? 1.0f : 0.86f;
            float cMin = bati ? 0.0f : 0.14f;
            float cMax = dogu ? 1.0f : 0.86f;

            PointF aUst = IzometrikNokta(gr + rMin, gc + cMin, 0.4f, kokX, kokY);
            PointF aSag = IzometrikNokta(gr + rMin, gc + cMax, 0.4f, kokX, kokY);
            PointF aAlt = IzometrikNokta(gr + rMax, gc + cMax, 0.4f, kokX, kokY);
            PointF aSol = IzometrikNokta(gr + rMax, gc + cMin, 0.4f, kokX, kokY);
            using (Brush asfalt = new SolidBrush(Color.FromArgb(68, 70, 74)))
            {
                g.FillPolygon(asfalt, new PointF[] { aUst, aSag, aAlt, aSol });
            }

            // Dönüş/bağlantı kollarını kesintisiz tamamlamak için çapraz asfalt şeritleri
            using (Brush asfalt = new SolidBrush(Color.FromArgb(68, 70, 74)))
            {
                if (kuzey || guney)
                {
                    g.FillPolygon(asfalt, new PointF[]
                    {
                        IzometrikNokta(gr + rMin, gc + 0.14f, 0.4f, kokX, kokY),
                        IzometrikNokta(gr + rMin, gc + 0.86f, 0.4f, kokX, kokY),
                        IzometrikNokta(gr + rMax, gc + 0.86f, 0.4f, kokX, kokY),
                        IzometrikNokta(gr + rMax, gc + 0.14f, 0.4f, kokX, kokY)
                    });
                }
                if (bati || dogu)
                {
                    g.FillPolygon(asfalt, new PointF[]
                    {
                        IzometrikNokta(gr + 0.14f, gc + cMin, 0.4f, kokX, kokY),
                        IzometrikNokta(gr + 0.14f, gc + cMax, 0.4f, kokX, kokY),
                        IzometrikNokta(gr + 0.86f, gc + cMax, 0.4f, kokX, kokY),
                        IzometrikNokta(gr + 0.86f, gc + cMin, 0.4f, kokX, kokY)
                    });
                }
            }

            PointF merkez = IzometrikNokta(gr + 0.5f, gc + 0.5f, 0.6f, kokX, kokY);
            using (Pen serit = new Pen(Color.FromArgb(208, 214, 218, 222), Math.Max(1f, 1.3f * Zoom)))
            {
                serit.DashStyle = DashStyle.Dash;
                if (kuzey) g.DrawLine(serit, merkez, IzometrikNokta(gr, gc + 0.5f, 0.6f, kokX, kokY));
                if (guney) g.DrawLine(serit, merkez, IzometrikNokta(gr + 1f, gc + 0.5f, 0.6f, kokX, kokY));
                if (bati) g.DrawLine(serit, merkez, IzometrikNokta(gr + 0.5f, gc, 0.6f, kokX, kokY));
                if (dogu) g.DrawLine(serit, merkez, IzometrikNokta(gr + 0.5f, gc + 1f, 0.6f, kokX, kokY));
            }
            YolYonuOkuCiz(g, motor.YolYonuGetir(gr, gc), gr, gc, kokX, kokY);
        }

        private void YolYonuOkuCiz(Graphics g, YolYonu yon, int gr, int gc, float kokX, float kokY)
        {
            if (yon == YolYonu.CiftYonlu) return;

            float dr = 0f, dc = 0f;
            if (yon == YolYonu.Kuzey) dr = -1f;
            else if (yon == YolYonu.Guney) dr = 1f;
            else if (yon == YolYonu.Dogu) dc = 1f;
            else if (yon == YolYonu.Bati) dc = -1f;

            float sagR = dc;
            float sagC = -dr;

            float mr = gr + 0.5f;
            float mc = gc + 0.5f;
            PointF uc = IzometrikNokta(mr + dr * 0.28f, mc + dc * 0.28f, 1.1f, kokX, kokY);
            PointF sol = IzometrikNokta(mr - dr * 0.14f - sagR * 0.20f, mc - dc * 0.14f - sagC * 0.20f, 1.1f, kokX, kokY);
            PointF sag = IzometrikNokta(mr - dr * 0.14f + sagR * 0.20f, mc - dc * 0.14f + sagC * 0.20f, 1.1f, kokX, kokY);
            PointF govdeBasi = IzometrikNokta(mr - dr * 0.28f, mc - dc * 0.28f, 1.1f, kokX, kokY);
            PointF govdeSonu = IzometrikNokta(mr - dr * 0.08f, mc - dc * 0.08f, 1.1f, kokX, kokY);

            using (Pen okSap = new Pen(Color.FromArgb(240, 255, 255, 255), Math.Max(1.6f, 2.8f * Zoom)))
            using (SolidBrush okBas = new SolidBrush(Color.FromArgb(245, 56, 189, 248)))
            using (Pen okKenar = new Pen(Color.FromArgb(245, 255, 255, 255), Math.Max(0.9f, 1.2f * Zoom)))
            {
                g.DrawLine(okSap, govdeBasi, govdeSonu);
                PointF[] ucgen = { uc, sol, sag };
                g.FillPolygon(okBas, ucgen);
                g.DrawPolygon(okKenar, ucgen);
            }
        }

        private void CiftSeritliBulvarKarosuCiz(Graphics g, SehirMotoru motor, int gr, int gc, float kokX, float kokY, PointF[] karo)
        {
            bool kuzey = (gr > 0 && motor.YolVarMi(gr - 1, gc)) || (gr == 0 && !motor.KuzeyDenizMi);
            bool guney = (gr < Sabitler.HARITA_SATIR - 1 && motor.YolVarMi(gr + 1, gc)) || (gr == Sabitler.HARITA_SATIR - 1 && !motor.GuneyDenizMi);
            bool bati = (gc > 0 && motor.YolVarMi(gr, gc - 1)) || (gc == 0 && !motor.BatiDenizMi);
            bool dogu = (gc < Sabitler.HARITA_SUTUN - 1 && motor.YolVarMi(gr, gc + 1)) || (gc == Sabitler.HARITA_SUTUN - 1 && !motor.DoguDenizMi);
            int komsuSayisi = (kuzey ? 1 : 0) + (guney ? 1 : 0) + (bati ? 1 : 0) + (dogu ? 1 : 0);

            using (Brush kaldirim = new SolidBrush(Color.FromArgb(166, 170, 174)))
            using (Pen bordur = new Pen(Color.FromArgb(72, 34, 36, 40), Math.Max(0.8f, 1.0f * Zoom)))
            {
                g.FillPolygon(kaldirim, karo);
                g.DrawPolygon(bordur, karo);
            }

            // Çift şeritli bulvar asfaltı komşu yola kesintisiz bağlanır
            float rMin = kuzey ? 0.0f : 0.04f;
            float rMax = guney ? 1.0f : 0.96f;
            float cMin = bati ? 0.0f : 0.04f;
            float cMax = dogu ? 1.0f : 0.96f;

            PointF aUst = IzometrikNokta(gr + rMin, gc + cMin, 0.5f, kokX, kokY);
            PointF aSag = IzometrikNokta(gr + rMin, gc + cMax, 0.5f, kokX, kokY);
            PointF aAlt = IzometrikNokta(gr + rMax, gc + cMax, 0.5f, kokX, kokY);
            PointF aSol = IzometrikNokta(gr + rMax, gc + cMin, 0.5f, kokX, kokY);
            using (Brush koyuAsfalt = new SolidBrush(Color.FromArgb(50, 52, 56)))
            {
                g.FillPolygon(koyuAsfalt, new PointF[] { aUst, aSag, aAlt, aSol });
            }

            if (komsuSayisi == 0) { kuzey = true; guney = true; }

            using (Pen sariRefuj = new Pen(Color.FromArgb(212, 178, 72), Math.Max(1.1f, 1.6f * Zoom)))
            using (Pen beyazSerit = new Pen(Color.FromArgb(208, 214, 218, 222), Math.Max(0.9f, 1.2f * Zoom)))
            {
                beyazSerit.DashStyle = DashStyle.Dash;

                if (kuzey)
                {
                    g.DrawLine(sariRefuj, IzometrikNokta(gr + 0.46f, gc + 0.48f, 0.7f, kokX, kokY), IzometrikNokta(gr, gc + 0.48f, 0.7f, kokX, kokY));
                    g.DrawLine(sariRefuj, IzometrikNokta(gr + 0.46f, gc + 0.52f, 0.7f, kokX, kokY), IzometrikNokta(gr, gc + 0.52f, 0.7f, kokX, kokY));
                    g.DrawLine(beyazSerit, IzometrikNokta(gr + 0.44f, gc + 0.26f, 0.7f, kokX, kokY), IzometrikNokta(gr, gc + 0.26f, 0.7f, kokX, kokY));
                    g.DrawLine(beyazSerit, IzometrikNokta(gr + 0.44f, gc + 0.74f, 0.7f, kokX, kokY), IzometrikNokta(gr, gc + 0.74f, 0.7f, kokX, kokY));
                }
                if (guney)
                {
                    g.DrawLine(sariRefuj, IzometrikNokta(gr + 0.54f, gc + 0.48f, 0.7f, kokX, kokY), IzometrikNokta(gr + 1f, gc + 0.48f, 0.7f, kokX, kokY));
                    g.DrawLine(sariRefuj, IzometrikNokta(gr + 0.54f, gc + 0.52f, 0.7f, kokX, kokY), IzometrikNokta(gr + 1f, gc + 0.52f, 0.7f, kokX, kokY));
                    g.DrawLine(beyazSerit, IzometrikNokta(gr + 0.56f, gc + 0.26f, 0.7f, kokX, kokY), IzometrikNokta(gr + 1f, gc + 0.26f, 0.7f, kokX, kokY));
                    g.DrawLine(beyazSerit, IzometrikNokta(gr + 0.56f, gc + 0.74f, 0.7f, kokX, kokY), IzometrikNokta(gr + 1f, gc + 0.74f, 0.7f, kokX, kokY));
                }
                if (bati)
                {
                    g.DrawLine(sariRefuj, IzometrikNokta(gr + 0.48f, gc + 0.46f, 0.7f, kokX, kokY), IzometrikNokta(gr + 0.48f, gc, 0.7f, kokX, kokY));
                    g.DrawLine(sariRefuj, IzometrikNokta(gr + 0.52f, gc + 0.46f, 0.7f, kokX, kokY), IzometrikNokta(gr + 0.52f, gc, 0.7f, kokX, kokY));
                    g.DrawLine(beyazSerit, IzometrikNokta(gr + 0.26f, gc + 0.44f, 0.7f, kokX, kokY), IzometrikNokta(gr + 0.26f, gc, 0.7f, kokX, kokY));
                    g.DrawLine(beyazSerit, IzometrikNokta(gr + 0.74f, gc + 0.44f, 0.7f, kokX, kokY), IzometrikNokta(gr + 0.74f, gc, 0.7f, kokX, kokY));
                }
                if (dogu)
                {
                    g.DrawLine(sariRefuj, IzometrikNokta(gr + 0.48f, gc + 0.54f, 0.7f, kokX, kokY), IzometrikNokta(gr + 0.48f, gc + 1f, 0.7f, kokX, kokY));
                    g.DrawLine(sariRefuj, IzometrikNokta(gr + 0.52f, gc + 0.54f, 0.7f, kokX, kokY), IzometrikNokta(gr + 0.52f, gc + 1f, 0.7f, kokX, kokY));
                    g.DrawLine(beyazSerit, IzometrikNokta(gr + 0.26f, gc + 0.56f, 0.7f, kokX, kokY), IzometrikNokta(gr + 0.26f, gc + 1f, 0.7f, kokX, kokY));
                    g.DrawLine(beyazSerit, IzometrikNokta(gr + 0.74f, gc + 0.56f, 0.7f, kokX, kokY), IzometrikNokta(gr + 0.74f, gc + 1f, 0.7f, kokX, kokY));
                }
            }

            if (komsuSayisi >= 3)
            {
                using (Pen zebra = new Pen(Color.FromArgb(225, 255, 255, 255), Math.Max(1.4f, 2.2f * Zoom)))
                {
                    zebra.DashStyle = DashStyle.Dot;
                    g.DrawPolygon(zebra, new PointF[]
                    {
                        IzometrikNokta(gr + 0.16f, gc + 0.16f, 0.8f, kokX, kokY),
                        IzometrikNokta(gr + 0.16f, gc + 0.84f, 0.8f, kokX, kokY),
                        IzometrikNokta(gr + 0.84f, gc + 0.84f, 0.8f, kokX, kokY),
                        IzometrikNokta(gr + 0.84f, gc + 0.16f, 0.8f, kokX, kokY)
                    });
                }
            }
            YolYonuOkuCiz(g, motor.YolYonuGetir(gr, gc), gr, gc, kokX, kokY);
        }

        private void DogalAciliYesilZeminCiz(Graphics g, int gr, int gc, int dr, int dc, float kokX, float kokY, bool bosMu)
        {
            int h1 = ParselHash(dr, dc, 1);
            int varyasyon = (h1 % 3);

            float o1 = ((h1 % 30) - 15) * 0.012f;
            float o2 = (((h1 >> 5) % 30) - 15) * 0.012f;
            float o3 = (((h1 >> 10) % 30) - 15) * 0.012f;

            Brush yamaFirca = aktifYamaFircaCache[varyasyon] ?? YamaFircaIlkbahar[varyasyon];
            Pen otKalem = aktifOtKalemCache ?? OtKalemIlkbahar;

            float r0y = Math.Max(0.0f, 0.02f + Math.Abs(o1) * 0.4f);
            float c0y = Math.Max(0.0f, 0.02f + Math.Abs(o2) * 0.4f);
            float r1y = Math.Min(1.0f, 0.98f - Math.Abs(o3) * 0.4f);
            float c1y = Math.Min(1.0f, 0.98f - Math.Abs(o1) * 0.4f);

            PointF[] dogalYama = new PointF[]
            {
                IzometrikNokta(gr + r0y, gc + 0.22f + Math.Abs(o2) * 0.5f, 0f, kokX, kokY),
                IzometrikNokta(gr + 0.20f + Math.Abs(o2) * 0.5f, gc + c1y, 0f, kokX, kokY),
                IzometrikNokta(gr + 0.84f - Math.Abs(o3) * 0.4f, gc + c1y, 0f, kokX, kokY),
                IzometrikNokta(gr + r1y, gc + 0.58f + o1 * 0.5f, 0f, kokX, kokY),
                IzometrikNokta(gr + 0.80f - Math.Abs(o1) * 0.4f, gc + c0y, 0f, kokX, kokY)
            };

            g.FillPolygon(yamaFirca, dogalYama);

            // Dış harita sınırında yapay kare kesikliği olmaması için otları uzak zoomda gizle
            if (bosMu && Zoom >= 0.56f)
            {
                // Kareye hafif çim esintisi: birden fazla doğal, yumuşak ot tutamı ve ince çayır benekleri
                float s = Math.Max(0.85f, Zoom);
                int tutamSayisi = 2 + (h1 % 3); // Her boş karede 2-4 doğal ot tutamı
                for (int t = 0; t < tutamSayisi; t++)
                {
                    int ht = ParselHash(dr, dc, 31 + t * 7);
                    float cr = gr + 0.14f + (ht % 72) * 0.01f;
                    float cc = gc + 0.14f + ((ht >> 7) % 72) * 0.01f;
                    PointF ot = IzometrikNokta(cr, cc, 0.2f, kokX, kokY);
                    Pen kal = (ht % 2 == 0) ? KoyuOtKalemi : AcikOtKalemi;
                    g.DrawLine(kal, ot.X, ot.Y, ot.X - 2.6f * s, ot.Y - 3.6f * s);
                    g.DrawLine(kal, ot.X, ot.Y, ot.X + 0.4f * s, ot.Y - 4.4f * s);
                    g.DrawLine(kal, ot.X, ot.Y, ot.X + 2.8f * s, ot.Y - 3.2f * s);
                }
                if (h1 % 2 == 0)
                {
                    PointF benek = IzometrikNokta(gr + 0.2f + (h1 % 60) * 0.01f, gc + 0.2f + ((h1 >> 8) % 60) * 0.01f, 0.15f, kokX, kokY);
                    g.FillEllipse(CayirBenekFircasi, benek.X - 3.0f * s, benek.Y - 1.5f * s, 6.0f * s, 3.0f * s);
                }
            }
        }

        private void DogalBitkiOrtusuCiz(Graphics g, int gr, int gc, int dr, int dc, float kokX, float kokY)
        {
            int h = ParselHash(dr, dc, 7);
            int tur = h % 100;

            float du = 0.26f + ((h >> 4) % 48) * 0.01f;
            float dv = 0.26f + ((h >> 10) % 48) * 0.01f;

            if (tur < 42)
            {
                float boyOlcek = 0.85f + ((h % 5) * 0.09f);
                LowPolyAgacCiz(g, kokX, kokY, gr + du, gc + dv, boyOlcek, false);

                if (tur < 12)
                {
                    LowPolyCaliCiz(g, kokX, kokY,
                        gr + Math.Min(0.84f, du + 0.25f),
                        gc + Math.Max(0.18f, dv - 0.20f), 0.85f);
                }
            }
            else if (tur < 66)
            {
                LowPolyCaliCiz(g, kokX, kokY, gr + du, gc + dv, 1.0f);
                if (tur % 2 == 0)
                {
                    LowPolyCaliCiz(g, kokX, kokY,
                        gr + Math.Max(0.18f, du - 0.22f),
                        gc + Math.Min(0.82f, dv + 0.22f), 0.78f);
                }
            }
        }

        private void YikilmisBinaTopragiZeminiCiz(Graphics g, int gr, int gc, int dr, int dc, float kokX, float kokY, PointF[] karo)
        {
            using (Brush toprakAna = new SolidBrush(Color.FromArgb(156, 130, 98)))
            {
                g.FillPolygon(toprakAna, karo);
            }

            int h = ParselHash(dr, dc, 19);
            float a = ((h % 16) - 8) * 0.01f;
            PointF[] icToprak = new PointF[]
            {
                IzometrikNokta(gr + 0.10f + a, gc + 0.20f, 0.1f, kokX, kokY),
                IzometrikNokta(gr + 0.16f, gc + 0.88f - a, 0.1f, kokX, kokY),
                IzometrikNokta(gr + 0.86f - a, gc + 0.90f, 0.1f, kokX, kokY),
                IzometrikNokta(gr + 0.92f, gc + 0.45f + a, 0.1f, kokX, kokY),
                IzometrikNokta(gr + 0.65f, gc + 0.10f, 0.1f, kokX, kokY)
            };
            using (Brush koyuToprak = new SolidBrush(Color.FromArgb(132, 106, 78)))
            using (Pen catlakKalem = new Pen(Color.FromArgb(98, 78, 56), 1.2f))
            {
                g.FillPolygon(koyuToprak, icToprak);
                g.DrawLines(catlakKalem, new PointF[]
                {
                    IzometrikNokta(gr + 0.25f, gc + 0.30f, 0.2f, kokX, kokY),
                    IzometrikNokta(gr + 0.52f, gc + 0.58f, 0.2f, kokX, kokY),
                    IzometrikNokta(gr + 0.78f, gc + 0.48f, 0.2f, kokX, kokY)
                });
            }
        }

        private void YikintiMolozlariCiz(Graphics g, int gr, int gc, int dr, int dc, float kokX, float kokY)
        {
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.18f, gc + 0.18f, gr + 0.54f, gc + 0.30f, 0f, 4.5f,
                Color.FromArgb(168, 162, 158), Color.FromArgb(138, 132, 126), Color.FromArgb(110, 104, 98));
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.58f, gc + 0.54f, gr + 0.78f, gc + 0.74f, 0f, 3.8f,
                Color.FromArgb(185, 118, 92), Color.FromArgb(156, 94, 72), Color.FromArgb(128, 76, 58));
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.32f, gc + 0.62f, gr + 0.48f, gc + 0.78f, 0f, 2.8f,
                Color.FromArgb(180, 175, 168), Color.FromArgb(146, 140, 134), Color.FromArgb(118, 112, 106));
        }

        private void InsaatSantiyeCiz(Graphics g, Yapi y, int gr, int gc, float kokX, float kokY, bool seciliMi)
        {
            float hedefYuk = BinaYuksekligiGetir(y);
            float oran = (float)(y.InsaatYuzdesi / 100.0);
            float vincTepeZ = hedefYuk + 12f;

            binaOlcekAktif = true;
            binaKokR = gr;
            binaKokC = gc;
            binaOlcekR = y.BoyutSatir;
            binaOlcekC = y.BoyutSutun;
            binaOlcekZ = BinaYukseklikCarpani(y);

            try
            {
                PointF[] santiyeToprak = new PointF[]
                {
                    IzometrikNokta(gr + 0.06f, gc + 0.06f, 0.1f, kokX, kokY),
                    IzometrikNokta(gr + 0.06f, gc + 0.94f, 0.1f, kokX, kokY),
                    IzometrikNokta(gr + 0.94f, gc + 0.94f, 0.1f, kokX, kokY),
                    IzometrikNokta(gr + 0.94f, gc + 0.06f, 0.1f, kokX, kokY)
                };
                using (Brush sb = new SolidBrush(Color.FromArgb(148, 118, 86)))
                {
                    g.FillPolygon(sb, santiyeToprak);
                }

                IzometrikKutuCiz(g, kokX, kokY, gr + 0.14f, gc + 0.14f, gr + 0.86f, gc + 0.86f, 0f, 3.0f,
                    Color.FromArgb(182, 188, 196), Color.FromArgb(148, 156, 166), Color.FromArgb(120, 128, 138));

                float anlikYuk = 3.5f + (hedefYuk - 3.5f) * oran;

                Color kabaUst = Color.FromArgb(214, 211, 204);
                Color kabaSol = Color.FromArgb(
                    (y.TemaRengi.R + 160) / 2,
                    (y.TemaRengi.G + 160) / 2,
                    (y.TemaRengi.B + 160) / 2);
                Color kabaSag = Color.FromArgb(
                    Math.Max(0, kabaSol.R - 28),
                    Math.Max(0, kabaSol.G - 28),
                    Math.Max(0, kabaSol.B - 28));

                IzometrikKutuCiz(g, kokX, kokY, gr + 0.20f, gc + 0.20f, gr + 0.80f, gc + 0.80f, 3.0f, anlikYuk,
                    kabaUst, kabaSol, kabaSag);

                float iskeleYuk = anlikYuk + 4f;
                using (Pen iskeleKalem = new Pen(Color.FromArgb(217, 148, 68), Math.Max(1.2f, 1.6f * Zoom)))
                {
                    PointF b1 = IzometrikNokta(gr + 0.16f, gc + 0.84f, 3f, kokX, kokY);
                    PointF t1 = IzometrikNokta(gr + 0.16f, gc + 0.84f, iskeleYuk, kokX, kokY);
                    PointF b2 = IzometrikNokta(gr + 0.84f, gc + 0.84f, 3f, kokX, kokY);
                    PointF t2 = IzometrikNokta(gr + 0.84f, gc + 0.84f, iskeleYuk, kokX, kokY);
                    PointF b3 = IzometrikNokta(gr + 0.84f, gc + 0.16f, 3f, kokX, kokY);
                    PointF t3 = IzometrikNokta(gr + 0.84f, gc + 0.16f, iskeleYuk, kokX, kokY);

                    g.DrawLine(iskeleKalem, b1, t1);
                    g.DrawLine(iskeleKalem, b2, t2);
                    g.DrawLine(iskeleKalem, b3, t3);

                    for (float kz = 9f; kz <= iskeleYuk; kz += 9f)
                    {
                        PointF k1 = IzometrikNokta(gr + 0.16f, gc + 0.84f, kz, kokX, kokY);
                        PointF k2 = IzometrikNokta(gr + 0.84f, gc + 0.84f, kz, kokX, kokY);
                        PointF k3 = IzometrikNokta(gr + 0.84f, gc + 0.16f, kz, kokX, kokY);
                        g.DrawLine(iskeleKalem, k1, k2);
                        g.DrawLine(iskeleKalem, k2, k3);
                    }
                }

                PointF vincTaban = IzometrikNokta(gr + 0.14f, gc + 0.14f, 3f, kokX, kokY);
                PointF vincTepe = IzometrikNokta(gr + 0.14f, gc + 0.14f, vincTepeZ, kokX, kokY);
                float salinim = (float)Math.Sin(AnimasyonAdimi * 0.35) * 0.18f;
                PointF vincUc = IzometrikNokta(gr + 0.62f + salinim, gc + 0.62f - salinim, vincTepeZ, kokX, kokY);
                PointF halatUc = IzometrikNokta(gr + 0.62f + salinim, gc + 0.62f - salinim, anlikYuk + 2f, kokX, kokY);

                using (Pen vincKalem = new Pen(Color.FromArgb(245, 180, 18), Math.Max(2f, 2.8f * Zoom)))
                using (Pen halatKalem = new Pen(Color.FromArgb(226, 232, 240), 1.2f))
                {
                    g.DrawLine(vincKalem, vincTaban, vincTepe);
                    g.DrawLine(vincKalem, vincTepe, vincUc);
                    g.DrawLine(halatKalem, vincUc, halatUc);
                }
            }
            finally
            {
                binaOlcekAktif = false;
            }

            PointF etiketNokta = IzometrikNokta(gr + y.BoyutSatir * 0.5f, gc + y.BoyutSutun * 0.5f, (vincTepeZ + 6f) * BinaYukseklikCarpani(y), kokX, kokY);
            int barW = Math.Max(38, (int)(48 * Zoom));
            int barH = 6;
            int bx = (int)etiketNokta.X - barW / 2;
            int by = (int)etiketNokta.Y;

            g.FillRectangle(Brushes.Black, bx - 1, by - 1, barW + 2, barH + 2);
            using (Brush ib = new SolidBrush(Color.FromArgb(250, 204, 21)))
            {
                g.FillRectangle(ib, bx, by, (int)(barW * oran), barH);
            }

            if (Zoom >= 0.55f)
            {
                using (Font f = new Font("Segoe UI", 7.5F, FontStyle.Bold))
                using (Brush arka = new SolidBrush(Color.FromArgb(210, 15, 23, 42)))
                {
                    string yazi = string.Format("İNŞAAT %{0:F0}", y.InsaatYuzdesi);
                    SizeF boy = g.MeasureString(yazi, f);
                    RectangleF kutu = new RectangleF(etiketNokta.X - boy.Width / 2 - 3, by - boy.Height - 3, boy.Width + 6, boy.Height + 1);
                    g.FillRectangle(arka, kutu);
                    g.DrawString(yazi, f, Brushes.Gold, kutu.X + 3, kutu.Y);
                }
            }
        }

        private void IzometrikKutuCiz(Graphics g, float kokX, float kokY,
            float gr0, float gc0, float gr1, float gc1, float zAlt, float zUst,
            Color ustRenk, Color solRenk, Color sagRenk)
        {
            PointF t00 = IzometrikNokta(gr0, gc0, zUst, kokX, kokY);
            PointF t01 = IzometrikNokta(gr0, gc1, zUst, kokX, kokY);
            PointF t11 = IzometrikNokta(gr1, gc1, zUst, kokX, kokY);
            PointF t10 = IzometrikNokta(gr1, gc0, zUst, kokX, kokY);

            PointF b00 = IzometrikNokta(gr0, gc0, zAlt, kokX, kokY);
            PointF b01 = IzometrikNokta(gr0, gc1, zAlt, kokX, kokY);
            PointF b11 = IzometrikNokta(gr1, gc1, zAlt, kokX, kokY);
            PointF b10 = IzometrikNokta(gr1, gc0, zAlt, kokX, kokY);

            bool rPosGorunur = (camCos - camSin) >= 0f;
            bool cPosGorunur = (camCos + camSin) >= 0f;

            PointF[] rYuz = rPosGorunur
                ? new PointF[] { t10, t11, b11, b10 }
                : new PointF[] { t00, t01, b01, b00 };
            PointF[] cYuz = cPosGorunur
                ? new PointF[] { t11, t01, b01, b11 }
                : new PointF[] { t00, t10, b10, b00 };
            PointF[] ustYuz = new PointF[] { t00, t01, t11, t10 };

            float rMerkezX = (rYuz[0].X + rYuz[1].X) * 0.5f;
            float cMerkezX = (cYuz[0].X + cYuz[1].X) * 0.5f;
            Color rRenk = (rMerkezX <= cMerkezX) ? solRenk : sagRenk;
            Color cRenk = (rMerkezX <= cMerkezX) ? sagRenk : solRenk;

            using (Brush rFirca = new SolidBrush(rRenk))
            using (Brush cFirca = new SolidBrush(cRenk))
            using (Brush ustFirca = new SolidBrush(ustRenk))
            using (Pen kenar = new Pen(Color.FromArgb(55, 15, 23, 42), 1f))
            {
                g.FillPolygon(rFirca, rYuz);
                g.FillPolygon(cFirca, cYuz);
                g.FillPolygon(ustFirca, ustYuz);

                g.DrawPolygon(kenar, rYuz);
                g.DrawPolygon(kenar, cYuz);
                g.DrawPolygon(kenar, ustYuz);
            }
        }

        private void CephePencereleriCiz(Graphics g, float kokX, float kokY,
            float gr0, float gc0, float gr1, float gc1, float zAlt, float zUst,
            int katSayisi, int sutunSayisi, Color pencereRengi)
        {
            if (Zoom < 0.50f) return;

            Color efektifRenk = pencereRengi;
            if (aktifGunZamani == GunZamani.Gece)
            {
                efektifRenk = Color.FromArgb(254, 240, 138); // Gece sıcak yanan pencere ışığı
            }
            else if (aktifGunZamani == GunZamani.Aksam)
            {
                efektifRenk = Color.FromArgb(253, 215, 110);
            }

            float rYuzKonum = ((camCos - camSin) >= 0f) ? gr1 : gr0;
            float cYuzKonum = ((camCos + camSin) >= 0f) ? gc1 : gc0;

            using (Brush pf = new SolidBrush(efektifRenk))
            {
                float katBoy = (zUst - zAlt - 4f) / Math.Max(1, katSayisi);
                for (int k = 0; k < katSayisi; k++)
                {
                    float pz0 = zAlt + 2.5f + k * katBoy;
                    float pz1 = pz0 + katBoy * 0.55f;

                    for (int s = 0; s < sutunSayisi; s++)
                    {
                        float t0 = 0.14f + (0.72f * s / sutunSayisi);
                        float t1 = t0 + (0.50f / sutunSayisi);

                        float cA = gc0 + (gc1 - gc0) * t0;
                        float cB = gc0 + (gc1 - gc0) * t1;
                        PointF[] rPencere = new PointF[]
                        {
                            IzometrikNokta(rYuzKonum, cA, pz1, kokX, kokY),
                            IzometrikNokta(rYuzKonum, cB, pz1, kokX, kokY),
                            IzometrikNokta(rYuzKonum, cB, pz0, kokX, kokY),
                            IzometrikNokta(rYuzKonum, cA, pz0, kokX, kokY)
                        };
                        g.FillPolygon(pf, rPencere);

                        float rA = gr0 + (gr1 - gr0) * t0;
                        float rB = gr0 + (gr1 - gr0) * t1;
                        PointF[] cPencere = new PointF[]
                        {
                            IzometrikNokta(rA, cYuzKonum, pz1, kokX, kokY),
                            IzometrikNokta(rB, cYuzKonum, pz1, kokX, kokY),
                            IzometrikNokta(rB, cYuzKonum, pz0, kokX, kokY),
                            IzometrikNokta(rA, cYuzKonum, pz0, kokX, kokY)
                        };
                        g.FillPolygon(pf, cPencere);
                    }
                }
            }
        }

        /// <summary>
        /// Yalnızca Boru Hattı veya Su Pompası inşa modunda yer altındaki boru ağını
        /// yarı saydam mavi anahat/silüet (outline) olarak çizer. Normal modda hiç çağrılmaz.
        /// </summary>
        private void BoruHattiSiluetCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY, int w, int h)
        {
            using (SolidBrush boruZemin = new SolidBrush(Color.FromArgb(62, 14, 165, 233)))
            using (Pen boruDis = new Pen(Color.FromArgb(165, 12, 74, 110), Math.Max(4.5f, 8.2f * Zoom)))
            using (Pen boruIc = new Pen(Color.FromArgb(205, 56, 189, 248), Math.Max(2.2f, 4.4f * Zoom)))
            using (Pen boruParlak = new Pen(Color.FromArgb(160, 224, 242, 254), Math.Max(0.9f, 1.4f * Zoom)))
            using (SolidBrush eklemFirca = new SolidBrush(Color.FromArgb(215, 56, 189, 248)))
            {
                boruDis.StartCap = LineCap.Round; boruDis.EndCap = LineCap.Round;
                boruIc.StartCap = LineCap.Round; boruIc.EndCap = LineCap.Round;
                boruParlak.StartCap = LineCap.Round; boruParlak.EndCap = LineCap.Round;

                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++)
                    {
                        if (!motor.BoruVarMi(r, c)) continue;
                        PointF merkez = IzometrikNokta(r + 0.5f, c + 0.5f, 1.2f, kokX, kokY);
                        if (!EkranIcindeMi(merkez, w, h)) continue;

                        PointF[] karo = new PointF[]
                        {
                            IzometrikNokta(r, c, 0.8f, kokX, kokY),
                            IzometrikNokta(r, c + 1f, 0.8f, kokX, kokY),
                            IzometrikNokta(r + 1f, c + 1f, 0.8f, kokX, kokY),
                            IzometrikNokta(r + 1f, c, 0.8f, kokX, kokY)
                        };
                        g.FillPolygon(boruZemin, karo);

                        bool bagli = false;
                        int[] drs = { -1, 1, 0, 0 };
                        int[] dcs = { 0, 0, -1, 1 };
                        for (int d = 0; d < 4; d++)
                        {
                            int nr = r + drs[d];
                            int nc = c + dcs[d];
                            if (motor.BoruVarMi(nr, nc))
                            {
                                PointF orta = IzometrikNokta(r + 0.5f + drs[d] * 0.5f, c + 0.5f + dcs[d] * 0.5f, 1.2f, kokX, kokY);
                                g.DrawLine(boruDis, merkez, orta);
                                g.DrawLine(boruIc, merkez, orta);
                                g.DrawLine(boruParlak, merkez, orta);
                                bagli = true;
                            }
                        }

                        float er = Math.Max(3.2f, 5.2f * Zoom);
                        g.FillEllipse(eklemFirca, merkez.X - er, merkez.Y - er * 0.6f, er * 2f, er * 1.2f);
                        if (!bagli)
                        {
                            using (Pen halka = new Pen(Color.FromArgb(200, 224, 242, 254), Math.Max(1f, 1.4f * Zoom)))
                            {
                                g.DrawEllipse(halka, merkez.X - er, merkez.Y - er * 0.6f, er * 2f, er * 1.2f);
                            }
                        }
                    }
                }
            }
        }

        private void TekSokakLambasiCiz(Graphics g, GunZamani gunZamani,
            float tabanR, float tabanC, float fenerR, float fenerC, float kokX, float kokY)
        {
            bool isikAcik = (gunZamani != GunZamani.Gunduz);
            bool gece = (gunZamani == GunZamani.Gece);
            int koniUstAlfa = gece ? 96 : 52;
            int zeminAlfa = gece ? 82 : 40;
            // Zarif şehir ölçeği (eski boyutun ~%60'ı)
            float s = Zoom * 0.60f;

            PointF taban = IzometrikNokta(tabanR, tabanC, 0.5f, kokX, kokY);
            float direkYuk = 18f * s;
            PointF direkUst = new PointF(taban.X, taban.Y - direkYuk);
            PointF fenerAski = IzometrikNokta(fenerR, fenerC, 11.2f, kokX, kokY);
            PointF kolDirsek = new PointF(
                taban.X + (fenerAski.X - taban.X) * 0.32f,
                Math.Min(direkUst.Y, fenerAski.Y) - 3.2f * s);
            PointF fenerMerkez = new PointF(fenerAski.X, fenerAski.Y + 3.6f * s);

            if (isikAcik)
            {
                PointF isikZemin = IzometrikNokta(fenerR, fenerC, 0.6f, kokX, kokY);
                float koniYariGen = 15.5f * s;
                float havuzYariYuk = 6.2f * s;

                PointF[] koni = new PointF[]
                {
                    new PointF(fenerMerkez.X - 2.6f * s, fenerMerkez.Y + 1.5f * s),
                    new PointF(fenerMerkez.X + 2.6f * s, fenerMerkez.Y + 1.5f * s),
                    new PointF(isikZemin.X + koniYariGen, isikZemin.Y + havuzYariYuk * 0.25f),
                    new PointF(isikZemin.X - koniYariGen, isikZemin.Y + havuzYariYuk * 0.25f)
                };
                using (LinearGradientBrush koniFirca = new LinearGradientBrush(
                    new PointF(fenerMerkez.X, fenerMerkez.Y),
                    new PointF(isikZemin.X, isikZemin.Y + havuzYariYuk * 0.4f),
                    Color.FromArgb(koniUstAlfa, 255, 224, 130),
                    Color.FromArgb(0, 255, 198, 88)))
                {
                    g.FillPolygon(koniFirca, koni);
                }

                using (GraphicsPath havuzYol = new GraphicsPath())
                {
                    havuzYol.AddEllipse(isikZemin.X - koniYariGen, isikZemin.Y - havuzYariYuk,
                        koniYariGen * 2f, havuzYariYuk * 2f);
                    using (PathGradientBrush havuzFirca = new PathGradientBrush(havuzYol))
                    {
                        havuzFirca.CenterColor = Color.FromArgb(zeminAlfa, 255, 220, 120);
                        havuzFirca.SurroundColors = new Color[] { Color.FromArgb(0, 255, 196, 80) };
                        g.FillPath(havuzFirca, havuzYol);
                    }
                }
            }

            using (Pen kaidePen = new Pen(Color.FromArgb(230, 38, 44, 52), Math.Max(2.2f, 4.2f * s)))
            using (Pen direkPen = new Pen(Color.FromArgb(240, 48, 56, 66), Math.Max(1.3f, 2.1f * s)))
            using (Pen kolPen = new Pen(Color.FromArgb(240, 54, 64, 74), Math.Max(1.2f, 1.8f * s)))
            using (SolidBrush sapkaFirca = new SolidBrush(Color.FromArgb(245, 36, 42, 50)))
            using (SolidBrush camFirca = new SolidBrush(isikAcik ? Color.FromArgb(248, 255, 232, 150) : Color.FromArgb(220, 182, 200, 212)))
            using (SolidBrush cekirdekFirca = new SolidBrush(Color.FromArgb(255, 255, 250, 224)))
            {
                direkPen.StartCap = LineCap.Round;
                direkPen.EndCap = LineCap.Round;
                kolPen.LineJoin = LineJoin.Round;

                g.DrawLine(kaidePen, taban.X, taban.Y + 0.5f * s, taban.X, taban.Y - 4.2f * s);
                g.DrawLine(direkPen, taban.X, taban.Y, direkUst.X, direkUst.Y);
                g.DrawLines(kolPen, new PointF[] { direkUst, kolDirsek, fenerAski });

                PointF[] camGovde = new PointF[]
                {
                    new PointF(fenerAski.X - 3.0f * s, fenerAski.Y + 1.8f * s),
                    new PointF(fenerAski.X + 3.0f * s, fenerAski.Y + 1.8f * s),
                    new PointF(fenerAski.X + 2.0f * s, fenerAski.Y + 6.4f * s),
                    new PointF(fenerAski.X - 2.0f * s, fenerAski.Y + 6.4f * s)
                };
                g.FillPolygon(camFirca, camGovde);
                if (isikAcik)
                {
                    g.FillEllipse(cekirdekFirca, fenerMerkez.X - 1.5f * s, fenerMerkez.Y - 1.5f * s, 3.0f * s, 3.0f * s);
                }

                PointF[] sapka = new PointF[]
                {
                    new PointF(fenerAski.X, fenerAski.Y - 1.2f * s),
                    new PointF(fenerAski.X + 4.2f * s, fenerAski.Y + 2.0f * s),
                    new PointF(fenerAski.X - 4.2f * s, fenerAski.Y + 2.0f * s)
                };
                g.FillPolygon(sapkaFirca, sapka);
                using (Pen fenerAlt = new Pen(sapkaFirca, Math.Max(0.8f, 1.0f * s)))
                {
                    g.DrawPolygon(fenerAlt, camGovde);
                }
            }
        }

        private void GeceAksamAtmosferiCiz(Graphics g, int w, int h, GunZamani gunZamani)
        {
            AtmosferEfektRenderer.GeceAksamAtmosferiCiz(g, w, h, gunZamani, AnimasyonAdimi);
        }

        private void HavaAtmosferiCiz(Graphics g, int w, int h, HavaDurumu hava)
        {
            if (hava == HavaDurumu.Karli)
            {
                // İki katmanlı, rüzgarla hafifçe süzülen canlı kar taneleri
                float t = AnimasyonAdimi * 0.22f;
                int yKaymaArka = (AnimasyonAdimi * 3) % 52;
                int yKaymaOn = (AnimasyonAdimi * 5) % 68;
                using (Brush arkaKar = new SolidBrush(Color.FromArgb(140, 240, 248, 255)))
                using (Brush onKar = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
                {
                    for (int x = -10; x < w + 30; x += 50)
                    {
                        int sutun = x / 50;
                        float ruzgar = (float)Math.Sin(t + sutun * 0.9f) * 8f;
                        for (int y = -52 + yKaymaArka; y < h + 16; y += 52)
                        {
                            int ofset = ((sutun * 23 + (y / 52) * 17) & 31);
                            float fx = x + ruzgar + (ofset - 15) * 0.8f;
                            float fy = y + ((sutun & 3) * 11);
                            g.FillEllipse(arkaKar, fx, fy, 3.0f, 3.0f);
                        }
                    }

                    for (int x = 16; x < w + 40; x += 74)
                    {
                        int sutun = x / 74;
                        float ruzgar = (float)Math.Sin(t * 1.15f + sutun * 1.3f + 1.2f) * 12f;
                        for (int y = -68 + yKaymaOn; y < h + 20; y += 68)
                        {
                            int ofset = ((sutun * 31 + (y / 68) * 13) & 31);
                            float fx = x + ruzgar + (ofset - 15) * 1.1f;
                            float fy = y + ((sutun % 3) * 18);
                            g.FillEllipse(onKar, fx, fy, 4.6f, 4.6f);
                        }
                    }
                }
            }
            else if (hava == HavaDurumu.Yagmurlu || hava == HavaDurumu.Firtinali)
            {
                AtmosferEfektRenderer.YagmurVeFirtinaCiz(
                    g, w, h, hava == HavaDurumu.Firtinali, AnimasyonAdimi);
            }
            else if (hava == HavaDurumu.Sisli)
            {
                // Binaları bulanıklaştırmamak için tam ekran beyaz sis örtüsü yerine
                // yalnızca ekranın üst ve alt kenarlarında hafif atmosferik pus şeritleri çizilir.
                int ustYuk = Math.Min(90, Math.Max(40, h / 8));
                using (LinearGradientBrush ustSis = new LinearGradientBrush(
                    new Rectangle(0, 0, w, ustYuk),
                    Color.FromArgb(28, 226, 238, 248),
                    Color.FromArgb(0, 226, 238, 248),
                    LinearGradientMode.Vertical))
                {
                    g.FillRectangle(ustSis, 0, 0, w, ustYuk);
                }
            }
        }

        private void ParselSuruklemeOnizlemeCiz(Graphics g, int n, float kokX, float kokY)
        {
            int r0 = Math.Max(0, Math.Min(parselOnizR0, parselOnizR1));
            int r1 = Math.Min(n - 1, Math.Max(parselOnizR0, parselOnizR1));
            int c0 = Math.Max(0, Math.Min(parselOnizC0, parselOnizC1));
            int c1 = Math.Min(n - 1, Math.Max(parselOnizC0, parselOnizC1));

            Color dolgu;
            Color kenar;
            if (!parselOnizUygun)
            {
                dolgu = Color.FromArgb(115, 239, 68, 68);
                kenar = Color.FromArgb(248, 113, 113);
            }
            else if (parselOnizTip == BolgeTipi.Yok)
            {
                dolgu = Color.FromArgb(95, 34, 197, 94);
                kenar = Color.FromArgb(74, 222, 128);
            }
            else
            {
                dolgu = BolgelemeSistemi.BolgeRengi(parselOnizTip, 115);
                kenar = BolgelemeSistemi.BolgeRengi(parselOnizTip, 240);
            }

            PointF[] quad = new PointF[4];
            float z = SurekliYukseklikGetir((r0 + r1) * 0.5f, (c0 + c1) * 0.5f);
            quad[0] = IzometrikNokta(r0, c0, z + 0.3f, kokX, kokY);
            quad[1] = IzometrikNokta(r0, c1 + 1, z + 0.3f, kokX, kokY);
            quad[2] = IzometrikNokta(r1 + 1, c1 + 1, z + 0.3f, kokX, kokY);
            quad[3] = IzometrikNokta(r1 + 1, c0, z + 0.3f, kokX, kokY);

            using (SolidBrush sb = new SolidBrush(dolgu))
            using (Pen pn = new Pen(kenar, 2.2f))
            {
                pn.DashStyle = DashStyle.Dash;
                g.FillPolygon(sb, quad);
                g.DrawPolygon(pn, quad);
            }

            PointF orta = new PointF((quad[0].X + quad[2].X) * 0.5f, (quad[0].Y + quad[2].Y) * 0.5f);
            string etiket = string.Format("{0}×{1}", r1 - r0 + 1, c1 - c0 + 1);
            using (Font f = new Font("Segoe UI", 9.0f, FontStyle.Bold))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(205, 15, 23, 42)))
            {
                SizeF sz = g.MeasureString(etiket, f);
                g.FillRectangle(bg, orta.X - sz.Width * 0.5f - 5, orta.Y - sz.Height * 0.5f - 2, sz.Width + 10, sz.Height + 4);
                g.DrawString(etiket, f, Brushes.White, orta.X - sz.Width * 0.5f, orta.Y - sz.Height * 0.5f);
            }
        }

        private void BolgeParselleriniCiz(Graphics g, int w, int h, SehirMotoru motor, int n, float kokX, float kokY)
        {
            float marj = 60f * Zoom + 32f;
            PointF[] quad = new PointF[4];
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    BolgeTipi tip = motor.Bolgeleme.BolgeGetir(r, c);
                    if (tip == BolgeTipi.Yok) continue;
                    if (motor.HaritaHucresiGetir(r, c) != null || motor.YolVarMi(r, c)) continue;

                    float z = SurekliYukseklikGetir(r + 0.5f, c + 0.5f);
                    PointF merkez = IzometrikNokta(r + 0.5f, c + 0.5f, z, kokX, kokY);
                    if (merkez.X < -marj || merkez.X > w + marj || merkez.Y < -marj || merkez.Y > h + marj)
                        continue;

                    quad[0] = IzometrikNokta(r + 0.06f, c + 0.06f, z + 0.2f, kokX, kokY);
                    quad[1] = IzometrikNokta(r + 0.06f, c + 0.94f, z + 0.2f, kokX, kokY);
                    quad[2] = IzometrikNokta(r + 0.94f, c + 0.94f, z + 0.2f, kokX, kokY);
                    quad[3] = IzometrikNokta(r + 0.94f, c + 0.06f, z + 0.2f, kokX, kokY);

                    using (SolidBrush sb = new SolidBrush(BolgelemeSistemi.BolgeRengi(tip, 88)))
                    using (Pen pn = new Pen(BolgelemeSistemi.BolgeRengi(tip, 200), 1.1f))
                    {
                        g.FillPolygon(sb, quad);
                        g.DrawPolygon(pn, quad);
                    }
                }
            }
        }

        private void PluginYapiCiz(Graphics g, PluginYapi py, int gr, int gc, float kokX, float kokY)
        {
            Color baz = py.Tanim.RenkGetir();
            Color acik = Color.FromArgb(Math.Min(255, baz.R + 36), Math.Min(255, baz.G + 36), Math.Min(255, baz.B + 36));
            Color orta = baz;
            Color koyu = Color.FromArgb(Math.Max(0, baz.R - 38), Math.Max(0, baz.G - 38), Math.Max(0, baz.B - 38));
            Color cam = (aktifGunZamani == GunZamani.Gece)
                ? Color.FromArgb(254, 240, 138)
                : Color.FromArgb(186, 230, 253);

            float br = py.BoyutSatir;
            float bc = py.BoyutSutun;
            float yuk = 18f + py.Seviye * 9f;

            // Temel platform
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.04f, gc + 0.04f, gr + br - 0.04f, gc + bc - 0.04f, 0f, 3.0f,
                Color.FromArgb(203, 213, 225), Color.FromArgb(148, 163, 184), Color.FromArgb(100, 116, 139));
            // Ana gövde
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.12f, gc + 0.12f, gr + br - 0.12f, gc + bc - 0.12f, 3.0f, yuk,
                acik, orta, koyu);
            // Cam kat şeridi
            float katY = 3.0f + (yuk - 3.0f) * 0.55f;
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.10f, gc + 0.10f, gr + br - 0.10f, gc + bc - 0.10f, katY, katY + 4.5f,
                acik, cam, cam);
            // Çatı bahçesi / eko-panel
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.24f, gc + 0.24f, gr + br - 0.24f, gc + bc - 0.24f, yuk, yuk + 3.0f,
                Color.FromArgb(52, 211, 153), Color.FromArgb(16, 185, 129), Color.FromArgb(5, 150, 105));
        }

        private void HaritaHudKatmaniCiz(Graphics g, int w, int h, SehirMotoru motor, int seciliSatir, int seciliSutun)
        {
            RectSolDondur = Rectangle.Empty;
            RectSagDondur = Rectangle.Empty;
            RectMiniHarita = Rectangle.Empty;
            RectKameraSifirla = Rectangle.Empty;
        }

        private static void RciTekBarCiz(Graphics g, int x, int y, string harf, int talep, Color renk, Font font)
        {
            g.DrawString(harf, font, Brushes.White, x, y - 1);
            Rectangle ray = new Rectangle(x + 16, y + 1, 130, 8);
            using (SolidBrush rayBg = new SolidBrush(Color.FromArgb(90, 51, 65, 85)))
            {
                g.FillRectangle(rayBg, ray);
            }
            int ortaX = ray.X + ray.Width / 2;
            float oran = Math.Max(-100, Math.Min(100, talep)) / 100f;
            int barGen = (int)Math.Round(Math.Abs(oran) * (ray.Width * 0.5f));
            if (barGen > 0)
            {
                Rectangle dolgu = (oran >= 0)
                    ? new Rectangle(ortaX, ray.Y, barGen, ray.Height)
                    : new Rectangle(ortaX - barGen, ray.Y, barGen, ray.Height);
                using (SolidBrush db = new SolidBrush(oran >= 0 ? renk : Color.FromArgb(239, 68, 68)))
                {
                    g.FillRectangle(db, dolgu);
                }
            }
            g.DrawLine(Pens.LightGray, ortaX, ray.Y, ortaX, ray.Bottom);
        }
    }
}
