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
        // Her Zoom seviyesinde (0.64x..2.60x) çalışır; dış kara/ağaçlar + 56x56 zemin/ağaç/binaları tek sefer çizer.
        // Boşta, trafik/animasyon akarken ve ±256px sürüklemede sıfır yeniden çizim (<1ms DrawImageUnscaled)!
        private const int CACHE_MARJIN = 256;
        private Bitmap statikSahneCache;
        private int statikSahneImza;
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

        private void AktifZeminFircalariniGuncelle(Mevsim mevsim, HavaDurumu hava, GunZamani gunZamani)
        {
            int anahtar = ((int)mevsim * 100) + ((int)hava * 10) + (int)gunZamani;
            if (aktifYamaAnahtar == anahtar && aktifOtKalemCache != null) return;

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
            SokakLambasi = 4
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
            Zoom = 0.90f;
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
            hedefKameraAcisi += yonFarki * (float)(Math.PI * 0.5);
        }

        public void KamerayiDondurRadyan(float deltaRadyan)
        {
            hedefKameraAcisi += deltaRadyan;
            kameraAcisi += (hedefKameraAcisi - kameraAcisi) * 0.75f;
            CamTrigGuncelle();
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

        private const float MIN_ZOOM = 0.64f;
        private const float MAX_ZOOM = 2.60f;

        public void KamerayiSinirla()
        {
            if (Zoom < MIN_ZOOM) Zoom = MIN_ZOOM;
            if (Zoom > MAX_ZOOM) Zoom = MAX_ZOOM;

            int n = Sabitler.HARITA_SATIR;
            float merkezPanY = -n * TEMEL_KARO_YARIM_YUK * Zoom;
            // Merkezden her yöne güvenli kaydırma -> tüm 56x56 ana kara erişilebilir ama dış boşluk görünmez
            float maksPanX = n * 0.30f * TEMEL_KARO_YARIM_GEN * Zoom;
            float maksPanY = n * 0.30f * TEMEL_KARO_YARIM_YUK * Zoom;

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
            float sy = merkezEkranY + rotY * th - (z * Zoom);
            return new PointF(sx, sy);
        }

        private bool EkranIcindeMi(PointF merkez, int w, int h)
        {
            float payX = 165f * Zoom + 85f;
            float payYust = 240f * Zoom + 85f;
            float payYalt = 165f * Zoom + 100f;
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

                float binaYuk = BinaEfektifYuksekligi(b);
                if (b.InsaatHalindeMi) binaYuk = Math.Max(14f, binaYuk * (float)(b.InsaatYuzdesi / 100.0));

                PointF p00u = IzometrikNokta(r0, c0, binaYuk, kokX, kokY);
                PointF p01u = IzometrikNokta(r0, c1, binaYuk, kokX, kokY);
                PointF p11u = IzometrikNokta(r1, c1, binaYuk, kokX, kokY);
                PointF p10u = IzometrikNokta(r1, c0, binaYuk, kokX, kokY);

                PointF p00a = IzometrikNokta(r0, c0, 0f, kokX, kokY);
                PointF p01a = IzometrikNokta(r0, c1, 0f, kokX, kokY);
                PointF p11a = IzometrikNokta(r1, c1, 0f, kokX, kokY);
                PointF p10a = IzometrikNokta(r1, c0, 0f, kokX, kokY);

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

            return EkrandanZeminKaresiBul(ekranW, ekranH, fare, out satir, out sutun);
        }

        public bool EkrandanZeminKaresiBul(int ekranW, int ekranH, Point fare, out int satir, out int sutun)
        {
            float kokX = ekranW * 0.5f + PanX;
            float kokY = ekranH * 0.5f + PanY;
            float tw = TEMEL_KARO_YARIM_GEN * Zoom;
            float th = TEMEL_KARO_YARIM_YUK * Zoom;
            int n = Sabitler.HARITA_SATIR;
            float merkez = n * 0.5f;
            float merkezEkranY = kokY + n * th;

            float rotX = (fare.X - kokX) / tw;
            float rotY = (fare.Y - merkezEkranY) / th;
            float bX = rotX * camCos + rotY * camSin;
            float bY = -rotX * camSin + rotY * camCos;

            float dc = (bY + bX) * 0.5f;
            float dr = (bY - bX) * 0.5f;

            int r = (int)Math.Floor(dr + merkez);
            int c = (int)Math.Floor(dc + merkez);

            if (r >= 0 && r < n && c >= 0 && c < n)
            {
                satir = r;
                sutun = c;
                return true;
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
            if (y is SanayiTesisi) return 24f + y.Seviye * 5f;
            if (y is GeriDonusumMerkezi) return 20f + y.Seviye * 4f;
            if (y is SuPompasi) return 20f + y.Seviye * 4f;
            if (y is MustakilEv) return 22f + (y.Seviye - 1) * 4f;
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

            // Oynanabilir bölgenin temel mevsimsel zemini (dış kara/deniz sektörleriyle birebir aynı ton)
            AnaOyunZeminiCiz(sg, motor, n, kokX, kokY);

            // Zemin Karoları (çim, yol, şerit çizgisi, yön oku, toprak) — her zaman tüm 3D nesnelerin altında!
            // Binalar, ağaçlar ve araçlar ise tek sıralı derinlik (painter's algorithm) katmanında çizilir.
            for (int dr = 0; dr < n; dr++)
            {
                for (int dc = 0; dc < n; dc++)
                {
                    if (kirp)
                    {
                        PointF merkez = IzometrikNokta(dr + 0.5f, dc + 0.5f, 0f, kokX, kokY);
                        if (!EkranIcindeMi(merkez, gorunumW, gorunumH)) continue;
                    }
                    ZeminKarosuCiz(sg, motor, dr, dc, dr, dc, kokX, kokY);
                }
            }
        }

        private void StatikSahneOnbelleginiGuncelle(SehirMotoru motor, int ekranW, int ekranH)
        {
            int imza = SahneImzasiHesapla(motor);
            bool zoomAyni = Math.Abs(statikCacheOlcek - Zoom) < 0.001f;
            bool aciAyni = Math.Abs(statikCacheAci - kameraAcisi) < 0.0005f;
            bool boyutAyni = (statikCacheEkranW == ekranW && statikCacheEkranH == ekranH);
            bool panIcinde = (Math.Abs(PanX - statikCachePanX) <= CACHE_MARJIN &&
                              Math.Abs(PanY - statikCachePanY) <= CACHE_MARJIN);

            if (statikCacheGecerli && statikSahneCache != null &&
                statikSahneImza == imza && zoomAyni && aciAyni && boyutAyni && panIcinde)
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
            }

            using (Graphics sg = Graphics.FromImage(statikSahneCache))
            {
                GrafikKalitesi gk = OyunAyarlari.Grafik;
                sg.SmoothingMode = (gk == GrafikKalitesi.Dusuk) ? SmoothingMode.HighSpeed : SmoothingMode.AntiAlias;
                sg.PixelOffsetMode = (gk == GrafikKalitesi.Yuksek) ? PixelOffsetMode.HighQuality : PixelOffsetMode.Default;
                sg.TextRenderingHint = (gk == GrafikKalitesi.Dusuk)
                    ? System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit
                    : System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                float cacheKokX = ekranW * 0.5f + PanX + CACHE_MARJIN;
                float cacheKokY = ekranH * 0.5f + PanY + CACHE_MARJIN;
                int n = Sabitler.HARITA_SATIR;

                // Arka plan, dış kara/ağaçlar ve tüm 56x56 statik sahne tek önbellek karesine kırpılarak çizilir!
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

            statikSahneImza = imza;
            statikCacheOlcek = Zoom;
            statikCachePanX = PanX;
            statikCachePanY = PanY;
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

            // İnşa modunda imleç çevresinde zarif yerel ızgara (tüm 56x56 alanı kirletmeden)
            if (insaModuAktif && fareSatir >= 0 && fareSutun >= 0)
            {
                int rMin = Math.Max(0, fareSatir - 6);
                int rMax = Math.Min(n - 1, fareSatir + 8);
                int cMin = Math.Max(0, fareSutun - 6);
                int cMax = Math.Min(n - 1, fareSutun + 8);
                using (Pen hedefKalem = new Pen(Color.FromArgb(60, 255, 255, 255), 1f))
                {
                    for (int dr = rMin; dr <= rMax; dr++)
                    {
                        for (int dc = cMin; dc <= cMax; dc++)
                        {
                            if (motor.HaritaHucresiGetir(dr, dc) != null) continue;
                            AraziTipi arazi = motor.AraziTipiGetir(dr, dc);
                            if (arazi == AraziTipi.TekSeritliYol || arazi == AraziTipi.CiftSeritliYol) continue;
                            PointF[] karo = new PointF[]
                            {
                                IzometrikNokta(dr, dc, 0f, kokX, kokY),
                                IzometrikNokta(dr, dc + 1f, 0f, kokX, kokY),
                                IzometrikNokta(dr + 1f, dc + 1f, 0f, kokX, kokY),
                                IzometrikNokta(dr + 1f, dc, 0f, kokX, kokY)
                            };
                            g.DrawPolygon(hedefKalem, karo);
                        }
                    }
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
            if (fareSatir >= 0 && fareSutun >= 0 && fareSatir < n && fareSutun < n)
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
                        uygun = (motor.HaritaHucresiGetir(fareSatir, fareSutun) == null);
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

                    // Çoklu-kare içindeki her alt kareyi boya (uygun/dolu durumuna göre!)
                    for (int dr = 0; dr < bR; dr++)
                    {
                        for (int dc = 0; dc < bC; dc++)
                        {
                            int rr = fareSatir + dr;
                            int cc = fareSutun + dc;
                            PointF[] altKaro = new PointF[]
                            {
                                IzometrikNokta(rr, cc, 0.3f, kokX, kokY),
                                IzometrikNokta(rr, cc + 1f, 0.3f, kokX, kokY),
                                IzometrikNokta(rr + 1f, cc + 1f, 0.3f, kokX, kokY),
                                IzometrikNokta(rr + 1f, cc, 0.3f, kokX, kokY)
                            };
                            bool hucreDolu = (aktifInsaTuru != "SIL" && aktifInsaTuru != "BORU") && (rr < 0 || rr >= n || cc < 0 || cc >= n || motor.HaritaHucresiGetir(rr, cc) != null || (!yolVeyaSil && motor.YolVarMi(rr, cc)));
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
                        IzometrikNokta(fareSatir, fareSutun, 0.4f, kokX, kokY),
                        IzometrikNokta(fareSatir, fareSutun + bC, 0.4f, kokX, kokY),
                        IzometrikNokta(fareSatir + bR, fareSutun + bC, 0.4f, kokX, kokY),
                        IzometrikNokta(fareSatir + bR, fareSutun, 0.4f, kokX, kokY)
                    };
                    using (Pen disP = new Pen(kenarRenk, 2.4f))
                    {
                        g.DrawPolygon(disP, disCerceve);
                    }

                    // Çoklu-kare boyut etiketi (ör. "3×3" veya "3×2")
                    if (!yolVeyaSil)
                    {
                        PointF orta = IzometrikNokta(fareSatir + bR * 0.5f, fareSutun + bC * 0.5f, 8f, kokX, kokY);
                        string boyutYazi = string.Format("{0}×{1}", bR, bC);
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
                }
                else if (seciliSatir != fareSatir || seciliSutun != fareSutun)
                {
                    Yapi bina = motor.HaritaHucresiGetir(fareSatir, fareSutun);
                    float r0 = bina != null ? bina.Satir : fareSatir;
                    float c0 = bina != null ? bina.Sutun : fareSutun;
                    float r1 = r0 + (bina != null ? bina.BoyutSatir : 1);
                    float c1 = c0 + (bina != null ? bina.BoyutSutun : 1);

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
                    (SahneImzasiHesapla(motor) == statikSahneImza);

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
            string aracTipi, bool gcYonundeMi, float aciRadyan = 0f)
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
            List<DerinlikNesne> nesneler = new List<DerinlikNesne>(700);

            // 1) Binalar, şantiyeler ve doğal ağaç/çalılar
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    Yapi bina = motor.HaritaHucresiGetir(r, c);
                    if (bina != null)
                    {
                        if (!bina.AnaHucreMi(r, c)) continue;
                        float mr = r + bina.BoyutSatir * 0.5f;
                        float mc = c + bina.BoyutSutun * 0.5f;
                        if (!EkranIcindeMi(IzometrikNokta(mr, mc, 0f, kokX, kokY), ekranW, ekranH)) continue;

                        nesneler.Add(new DerinlikNesne
                        {
                            Tur = DerinlikNesneTuru.Bina,
                            Bina = bina,
                            Satir = r,
                            Sutun = c,
                            Derinlik = IzometrikDerinlik(mr, mc, n)
                        });
                    }
                    else if (motor.AraziTipiGetir(r, c) == AraziTipi.DogalYesilAlan)
                    {
                        float mr = r + 0.5f;
                        float mc = c + 0.5f;
                        if (!EkranIcindeMi(IzometrikNokta(mr, mc, 0f, kokX, kokY), ekranW, ekranH)) continue;

                        nesneler.Add(new DerinlikNesne
                        {
                            Tur = DerinlikNesneTuru.Agac,
                            Satir = r,
                            Sutun = c,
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

                if (!EkranIcindeMi(IzometrikNokta(r, c, 0f, kokX, kokY), ekranW, ekranH)) continue;

                nesneler.Add(new DerinlikNesne
                {
                    Tur = DerinlikNesneTuru.SivilArac,
                    SivilAracRef = arac,
                    AracR = r,
                    AracC = c,
                    DirR = dirR,
                    DirC = dirC,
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
                if (!EkranIcindeMi(IzometrikNokta(gr, gc, 0f, kokX, kokY), ekranW, ekranH)) continue;

                nesneler.Add(new DerinlikNesne
                {
                    Tur = DerinlikNesneTuru.GorevAraci,
                    GorevAraciRef = arac,
                    AracR = gr,
                    AracC = gc,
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
                    Yapi b = item.Bina;
                    bool secili = (b.Satir == seciliSatir && b.Sutun == seciliSutun);
                    if (b.InsaatHalindeMi)
                    {
                        InsaatSantiyeCiz(g, b, item.Satir, item.Sutun, kokX, kokY, secili);
                    }
                    else
                    {
                        VoxelBinaCiz(g, motor, b, item.Satir, item.Sutun, kokX, kokY, false);
                        if (b.YanginVarMi)
                        {
                            BinaYanginEfektiCiz(g, b, item.Satir, item.Sutun, kokX, kokY);
                        }
                    }
                }
                else if (item.Tur == DerinlikNesneTuru.Agac)
                {
                    DogalBitkiOrtusuCiz(g, item.Satir, item.Sutun, item.Satir, item.Sutun, kokX, kokY);
                }
                else if (item.Tur == DerinlikNesneTuru.SivilArac)
                {
                    bool dunyaSutunYonu = Math.Abs(item.DirC) >= Math.Abs(item.DirR);
                    float aciRadyan = EkranYonuRadyanHesapla(item.DirR, item.DirC);
                    PrototipAracCiz(g, kokX, kokY, item.AracR, item.AracC, item.SivilAracRef.Tip, dunyaSutunYonu, aciRadyan);
                }
                else if (item.Tur == DerinlikNesneTuru.GorevAraci)
                {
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
        }

        private void ItfaiyeAraciCiz(Graphics g, GorevAraci arac, float gr, float gc, float kokX, float kokY)
        {
            bool gcYonu = Math.Abs(arac.BaktigiSutunYonu) >= Math.Abs(arac.BaktigiSatirYonu);
            float aciRadyan = EkranYonuRadyanHesapla(Math.Sign(arac.BaktigiSatirYonu), Math.Sign(arac.BaktigiSutunYonu));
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

            PointF k0 = IzometrikNokta(gr, gc, 0f, kokX, kokY);
            PointF k1 = IzometrikNokta(gr, gc + y.BoyutSutun, 0f, kokX, kokY);
            PointF k2 = IzometrikNokta(gr + y.BoyutSatir, gc + y.BoyutSutun, 0f, kokX, kokY);
            PointF k3 = IzometrikNokta(gr + y.BoyutSatir, gc, 0f, kokX, kokY);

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
            g.DrawImage(bmp, hedefRect);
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

                if (y is MustakilEv)
                {
                    binaOlcekAktif = false;
                    if (!GercekciBinaSpriteCiz(g, "ev", y, gr, gc, kokX, kokY, 1.06f))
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
                    if (!GercekciBinaSpriteCiz(g, "gokdelen", y, gr, gc, kokX, kokY, 1.06f))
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
                    if (!GercekciBinaSpriteCiz(g, "apartman", y, gr, gc, kokX, kokY, 1.04f))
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
                else if (y is ItfaiyeMerkezi)
                {
                    Gorsel2ItfaiyeMerkeziCiz(g, motor, y, gr, gc, kokX, kokY);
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
                    GorselAtikDeposuCiz(g, y, gr, gc, kokX, kokY);
                }
                else if (y is SuPompasi)
                {
                    GorselSuPompasiCiz(g, y, gr, gc, kokX, kokY);
                }
                else if (y is SanayiTesisi)
                {
                    GorselFabrikaCiz(g, y, gr, gc, kokX, kokY);
                }
                else if (y is AskeriKomutanlik)
                {
                    GorselAskeriUsCiz(g, y, gr, gc, kokX, kokY);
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
            if (!y.InsaatHalindeMi && !y.SuyaBagliMi && !(y is SuPompasi) && !(y is SehirParki) && Zoom >= 0.55f)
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
        /// GÖRSEL: Atık Deposu / Geri Dönüşüm Merkezi (GeriDonusumMerkezi)
        /// Asfalt avlu, sarı/kehribar ana depo + beyaz geri dönüşüm simgesi + konik sarı baca + duman,
        /// sol önde koyu antrasit çift beşik çatılı ayırma hangarı + önünde mavi/sarı/gri konteynerler.
        /// </summary>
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
            if (r < 2.2f) return;

            for (int i = 0; i < 8; i++)
            {
                kureDisBuf[i] = new PointF(cx + KureDisX[i] * r, cy + KureDisY[i] * r);
            }

            // Düşük grafikte hızlı tek-ton küre, Orta/Yüksekte gölgeli low-poly küre
            if (OyunAyarlari.Grafik == GrafikKalitesi.Dusuk || r < 12.0f)
            {
                if (OyunAyarlari.Grafik == GrafikKalitesi.Dusuk)
                {
                    Brush[] dusukFircalar = (palet == LowPolyPembePalet) ? LowPolyPembeFircalar : LowPolyYesilFircalar;
                    int bi = Math.Max(0, Math.Min(dusukFircalar.Length - 1, 2 + golgeKaymasi));
                    g.FillPolygon(dusukFircalar[bi], kureDisBuf);
                    return;
                }
                PointF odak = new PointF(cx - r * 0.18f, cy - r * 0.18f);
                Brush[] fircalar = (palet == LowPolyPembePalet) ? LowPolyPembeFircalar : LowPolyYesilFircalar;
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
            Brush[] fircalar = (palet == LowPolyPembePalet) ? LowPolyPembeFircalar : LowPolyYesilFircalar;
            Pen[] kalemler = (palet == LowPolyPembePalet) ? LowPolyPembeKalemler : LowPolyYesilKalemler;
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
                // Yumuşak doğal temas gölgesi (küçültülmüş ağaç boyuna orantılı)
                float gw = (inceAgac ? 13f : 23f) * s;
                float gh = (inceAgac ? 6f : 10f) * s;
                g.FillEllipse(AgacSpriteGolgeFircasi, taban.X - gw * 0.42f, taban.Y - gh * 0.55f, gw, gh);

                float hedefH = (inceAgac ? 38f : 31f) * s;
                float hedefW = hedefH * ((float)agacBmp.Width / agacBmp.Height);
                RectangleF hedefRect = new RectangleF(taban.X - hedefW * 0.5f, taban.Y - hedefH + 2.5f * s, hedefW, hedefH);
                g.DrawImage(agacBmp, hedefRect);
                return;
            }

            Color[] palet = pembeCicekli ? LowPolyPembePalet : LowPolyYesilPalet;

            g.FillEllipse(AgacGolgeFircasi, taban.X - 13f * s, taban.Y - 5f * s, 28f * s, 11f * s);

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

            g.FillPolygon(AgacOrtaKahveFircasi, solDal);
            g.FillPolygon(AgacKoyuKahveFircasi, sagDal);
            g.FillPolygon(AgacAcikKahveFircasi, solGovde);
            g.FillPolygon(AgacKoyuKahveFircasi, sagGovde);

            float tacY = taban.Y - govdeBoy * 1.35f;
            LowPolyKureCiz(g, taban.X - 7.5f * s, tacY - 3.0f * s, 8.2f * s, palet, 1);
            LowPolyKureCiz(g, taban.X + 8.2f * s, tacY - 1.5f * s, 8.0f * s, palet, 2);
            LowPolyKureCiz(g, taban.X - 0.3f * s, tacY - 7.2f * s, 11.2f * s, palet, 0);
            LowPolyKureCiz(g, taban.X - 8.4f * s, tacY + 2.5f * s, 8.4f * s, palet, 0);
            LowPolyKureCiz(g, taban.X + 7.2f * s, tacY + 3.6f * s, 7.8f * s, palet, 1);
        }

        private void LowPolyCaliCiz(Graphics g, float kokX, float kokY, float mr, float mc, float olcek)
        {
            PointF p = IzometrikNokta(mr, mc, 0f, kokX, kokY);
            float s = Zoom * olcek;
            g.FillEllipse(CaliGolgeFircasi, p.X - 8f * s, p.Y - 3f * s, 17f * s, 7f * s);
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
            float dis = 64.0f;
            int tohum = motor.HaritaTohmu;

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

            // 4) Yumuşak organik çayır/koruluk ton yamaları (oyun içi DogalAciliYesilZeminCiz ile birebir aynı palet & şeffaflık)
            Color[] bazYamalar = MevsimYamaRenkleri(motor.MevcutMevsim, motor.MevcutHava);
            Color[] yamaTonlari = new Color[]
            {
                Color.FromArgb(165, AtmosferliKaraRengi(bazYamalar[0], motor.MevcutHava, motor.MevcutGunZamani)),
                Color.FromArgb(165, AtmosferliKaraRengi(bazYamalar[1], motor.MevcutHava, motor.MevcutGunZamani)),
                Color.FromArgb(165, AtmosferliKaraRengi(bazYamalar[2], motor.MevcutHava, motor.MevcutGunZamani))
            };

            for (int sr = -1; sr <= 1; sr++)
            {
                for (int sc = -1; sc <= 1; sc++)
                {
                    if (sr == 0 && sc == 0) continue;
                    if (!SektorKaraMi(motor, sr, sc)) continue;

                    float r0 = (sr == -1) ? -28f : (sr == 0 ? 0f : n);
                    float r1 = (sr == -1) ? 0f : (sr == 0 ? n : n + 28f);
                    float c0 = (sc == -1) ? -28f : (sc == 0 ? 0f : n);
                    float c1 = (sc == -1) ? 0f : (sc == 0 ? n : n + 28f);

                    int yamaSayi = (sr == 0 || sc == 0) ? 7 : 4;
                    for (int i = 0; i < yamaSayi; i++)
                    {
                        int h1 = Math.Abs(CevreHash(tohum + 19, sr * 17 + i, sc * 29));
                        int h2 = Math.Abs(CevreHash(tohum + 43, sr * 31, sc * 13 + i));
                        float mr = r0 + 2f + (h1 % 100) / 100f * Math.Max(4f, (r1 - r0) - 4f);
                        float mc = c0 + 2f + (h2 % 100) / 100f * Math.Max(4f, (c1 - c0) - 4f);
                        float rx = 4.0f + (h1 % 5);
                        float rc = 4.0f + (h2 % 5);

                        PointF[] blob = new PointF[10];
                        for (int k = 0; k < 10; k++)
                        {
                            double ang = (k / 10.0) * Math.PI * 2.0;
                            float jitter = 0.78f + ((Math.Abs(CevreHash(h1, k, h2)) % 45) / 100f);
                            float br = mr + (float)Math.Sin(ang) * rx * jitter;
                            float bc = mc + (float)Math.Cos(ang) * rc * jitter;
                            blob[k] = IzometrikNokta(br, bc, 0f, kokX, kokY);
                        }
                        using (Brush yb = new SolidBrush(yamaTonlari[(h1 + i) % yamaTonlari.Length]))
                        {
                            g.FillPolygon(yb, blob);
                        }
                    }
                }
            }

            // 5) Yalnızca harita kenarında GERÇEKTEN yol olan karelerden, birebir aynı genişlik/renk/şeritle dışarı uzat
            DisBaglantiYollariniCiz(g, motor, n, kokX, kokY, dis);

            // 6) Sınırın hemen dışından başlayarak içerisiyle AYNI sıklıkta low-poly ağaçlar
            List<PointF> agacNoktalari = new List<PointF>(220);
            float vw = g.VisibleClipBounds.Width;
            float vh = g.VisibleClipBounds.Height;
            for (int sr = -1; sr <= 1; sr++)
            {
                for (int sc = -1; sc <= 1; sc++)
                {
                    if (sr == 0 && sc == 0) continue;
                    if (!SektorKaraMi(motor, sr, sc)) continue;

                    float r0 = (sr == -1) ? -14f : (sr == 0 ? 0.2f : n + 0.6f);
                    float r1 = (sr == -1) ? -0.6f : (sr == 0 ? n - 0.2f : n + 14f);
                    float c0 = (sc == -1) ? -14f : (sc == 0 ? 0.2f : n + 0.6f);
                    float c1 = (sc == -1) ? -0.6f : (sc == 0 ? n - 0.2f : n + 14f);

                    int adet = (sr == 0 || sc == 0) ? 46 : 18;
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

        private void ZeminKarosuCiz(Graphics g, SehirMotoru motor, int gr, int gc, int dr, int dc,
            float kokX, float kokY)
        {
            PointF pUst = IzometrikNokta(gr, gc, 0f, kokX, kokY);
            PointF pSag = IzometrikNokta(gr, gc + 1f, 0f, kokX, kokY);
            PointF pAlt = IzometrikNokta(gr + 1f, gc + 1f, 0f, kokX, kokY);
            PointF pSol = IzometrikNokta(gr + 1f, gc, 0f, kokX, kokY);
            PointF[] karo = new PointF[] { pUst, pSag, pAlt, pSol };

            AraziTipi arazi = motor.AraziTipiGetir(dr, dc);
            Yapi bina = motor.HaritaHucresiGetir(dr, dc);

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

            if (bosMu && Zoom >= 0.40f)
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
            Color ortu = (gunZamani == GunZamani.Gece)
                ? Color.FromArgb(64, 10, 18, 42)
                : Color.FromArgb(28, 120, 58, 72);
            using (Brush b = new SolidBrush(ortu))
            {
                g.FillRectangle(b, 0, 0, w, h);
            }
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
                bool firtina = (hava == HavaDurumu.Firtinali);
                int adimX = firtina ? 34 : 42;
                int adimY = firtina ? 38 : 44;
                int hizY = firtina ? 13 : 9;
                int egimX = firtina ? 12 : 8;
                int uzunlukY = firtina ? 19 : 16;
                int kayma = (AnimasyonAdimi * hizY) % adimY;
                Color yagmurRenk = firtina
                    ? Color.FromArgb(135, 224, 242, 254)
                    : Color.FromArgb(95, 224, 242, 254);

                using (Pen yp = new Pen(yagmurRenk, firtina ? 1.6f : 1.4f))
                {
                    for (int x = 10; x < w + 48; x += adimX)
                    {
                        for (int y = -adimY + kayma; y < h; y += adimY)
                        {
                            g.DrawLine(yp, x, y, x - egimX, y + uzunlukY);
                        }
                    }
                }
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

        private void HaritaHudKatmaniCiz(Graphics g, int w, int h, SehirMotoru motor, int seciliSatir, int seciliSutun)
        {
            RectSolDondur = Rectangle.Empty;
            RectSagDondur = Rectangle.Empty;
            RectMiniHarita = Rectangle.Empty;

            RectKameraSifirla = new Rectangle(w - 178, h - 46, 164, 32);
            using (Brush sifirlaArka = new SolidBrush(Color.FromArgb(195, 15, 39, 46)))
            using (Pen sifirlaKenar = new Pen(Color.FromArgb(94, 234, 212), 1.2f))
            using (Font f = new Font("Segoe UI", 8.5F, FontStyle.Bold))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.FillRectangle(sifirlaArka, RectKameraSifirla);
                g.DrawRectangle(sifirlaKenar, RectKameraSifirla);
                g.DrawString(string.Format("Merkeze Dön (%{0:F0})", Zoom * 100f), f, Brushes.White, RectKameraSifirla, sf);
            }
        }
    }
}
