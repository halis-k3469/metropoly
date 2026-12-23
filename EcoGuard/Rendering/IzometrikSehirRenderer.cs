using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        private const float TEMEL_KARO_YARIM_GEN = 42.0f;
        private const float TEMEL_KARO_YARIM_YUK = 21.0f;

        private static readonly Color[] LowPolyYesilPalet = new Color[]
        {
            Color.FromArgb(206, 233, 126),
            Color.FromArgb(180, 219, 106),
            Color.FromArgb(149, 201, 92),
            Color.FromArgb(122, 180, 77),
            Color.FromArgb(93, 152, 66),
            Color.FromArgb(69, 122, 52)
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

        // Performans: Sabit dünya-koordinat statik sahne Bitmap önbelleği (ada, zemin/yol, ağaçlar ve sabit binalar).
        // PanX/PanY ve Zoom değiştiğinde önbellek geçersiz kılınmaz; yalnızca DrawImage hedef dikdörtgeni güncellenir.
        private const float DUNYA_CACHE_OLCEK = 1.0f;
        private const float DUNYA_CACHE_SOL = -960.0f;
        private const float DUNYA_CACHE_UST = -220.0f;
        private const int DUNYA_CACHE_GEN = 1920;
        private const int DUNYA_CACHE_YUK = 1160;
        private const float DUNYA_CACHE_KOK_X = -DUNYA_CACHE_SOL;
        private const float DUNYA_CACHE_KOK_Y = -DUNYA_CACHE_UST;

        private Bitmap statikSahneCache;
        private int statikSahneImza;
        private bool statikCacheGecerli;

        // Zoom sabitken (tüm pan, hover ve animasyon karelerinde) DrawImageUnscaled (~3ms)
        // kullanabilmek için statikSahneCache'in aktif Zoom ölçeğine önceden örneklenmiş kopyası.
        // Yüksek zoom değerlerinde (>1.25x) dev bitmap ayırmamak için kırpmalı DrawImage kullanılır.
        private const float MAX_ZOOMLU_CACHE_OLCEK = 1.25f;
        private Bitmap zoomluSahneCache;
        private float zoomluCacheOlcek = -1f;
        private int zoomluCacheImza;
        private bool zoomluCacheGecerli;
        private float sonCizilenZoom = -1f;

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
        public int Rotasyon { get; private set; }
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
            PanY = -295f;
            Zoom = 0.72f;
            Rotasyon = 0;
        }

        public void AnimasyonIlerlet()
        {
            AnimasyonAdimi = (AnimasyonAdimi + 1) % 3600;
        }

        public void HaritayiDondur(int yonFarki)
        {
            Rotasyon = (Rotasyon + yonFarki) % 4;
            if (Rotasyon < 0) Rotasyon += 4;
        }

        public void ZoomUygula(int ekranGenislik, int ekranYukseklik, Point fareKonumu, int wheelDelta)
        {
            float eskiZoom = Zoom;
            float carpan = wheelDelta > 0 ? 1.13f : 0.885f;
            float yeniZoom = eskiZoom * carpan;
            if (yeniZoom < 0.36f) yeniZoom = 0.36f;
            if (yeniZoom > 2.35f) yeniZoom = 2.35f;

            if (Math.Abs(yeniZoom - eskiZoom) < 0.001f) return;

            float merkezX = ekranGenislik * 0.5f + PanX;
            float merkezY = ekranYukseklik * 0.5f + PanY;
            float dx = fareKonumu.X - merkezX;
            float dy = fareKonumu.Y - merkezY;

            float oran = yeniZoom / eskiZoom;
            PanX -= dx * (oran - 1.0f);
            PanY -= dy * (oran - 1.0f);
            Zoom = yeniZoom;
        }

        private int ParselHash(int r, int c, int tuz)
        {
            int h = (r * 374761393) ^ (c * 668265263) ^ (tuz * 1274126177);
            h = (h ^ (h >> 13)) * 1103515245;
            return h & 0x7FFFFFFF;
        }

        private void DunyadanDonmusGride(float r, float c, out float gr, out float gc)
        {
            float n = Sabitler.HARITA_SATIR;
            switch (Rotasyon)
            {
                case 1: gr = c; gc = n - r; break;
                case 2: gr = n - r; gc = n - c; break;
                case 3: gr = n - c; gc = r; break;
                default: gr = r; gc = c; break;
            }
        }

        private void DonmusGriddenDunyaya(int gr, int gc, out int r, out int c)
        {
            int n = Sabitler.HARITA_SATIR;
            switch (Rotasyon)
            {
                case 1: r = n - 1 - gc; c = gr; break;
                case 2: r = n - 1 - gr; c = n - 1 - gc; break;
                case 3: r = gc; c = n - 1 - gr; break;
                default: r = gr; c = gc; break;
            }
        }

        private PointF IzometrikNokta(float gr, float gc, float z, float kokX, float kokY)
        {
            float tw = TEMEL_KARO_YARIM_GEN * Zoom;
            float th = TEMEL_KARO_YARIM_YUK * Zoom;
            float sx = kokX + (gc - gr) * tw;
            float sy = kokY + (gc + gr) * th - (z * Zoom);
            return new PointF(sx, sy);
        }

        private bool EkranIcindeMi(PointF merkez, int w, int h)
        {
            float pay = 165f * Zoom + 85f;
            return merkez.X >= -pay && merkez.X <= w + pay &&
                   merkez.Y >= -pay && merkez.Y <= h + pay + 95f * Zoom;
        }

        public bool EkrandanHaritaKaresiBul(int ekranW, int ekranH, Point fare, SehirMotoru motor, out int satir, out int sutun)
        {
            float kokX = ekranW * 0.5f + PanX;
            float kokY = ekranH * 0.5f + PanY;
            int n = Sabitler.HARITA_SATIR;

            for (int toplam = (n - 1) * 2; toplam >= 0; toplam--)
            {
                for (int gr = 0; gr < n; gr++)
                {
                    int gc = toplam - gr;
                    if (gc < 0 || gc >= n) continue;

                    int dr, dc;
                    DonmusGriddenDunyaya(gr, gc, out dr, out dc);
                    Yapi b = motor.HaritaHucresiGetir(dr, dc);
                    if (b != null)
                    {
                        float binaYuk = BinaYuksekligiGetir(b);
                        if (b.InsaatHalindeMi) binaYuk = Math.Max(16f, binaYuk * (float)(b.InsaatYuzdesi / 100.0));

                        PointF ust = IzometrikNokta(gr, gc, binaYuk, kokX, kokY);
                        PointF sag = IzometrikNokta(gr, gc + 1f, 0f, kokX, kokY);
                        PointF alt = IzometrikNokta(gr + 1f, gc + 1f, 0f, kokX, kokY);
                        PointF sol = IzometrikNokta(gr + 1f, gc, 0f, kokX, kokY);

                        RectangleF kutu = RectangleF.FromLTRB(sol.X, ust.Y, sag.X, alt.Y);
                        if (kutu.Contains(fare.X, fare.Y))
                        {
                            satir = dr;
                            sutun = dc;
                            return true;
                        }
                    }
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

            float dx = fare.X - kokX;
            float dy = fare.Y - kokY;
            float fgc = (dy / th + dx / tw) * 0.5f;
            float fgr = (dy / th - dx / tw) * 0.5f;

            int igr = (int)Math.Floor(fgr);
            int igc = (int)Math.Floor(fgc);

            if (igr >= 0 && igr < n && igc >= 0 && igc < n)
            {
                DonmusGriddenDunyaya(igr, igc, out satir, out sutun);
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
            if (y is Gokdelen) return 54f + y.Seviye * 11f;
            if (y is EkoApartman) return 30f + y.Seviye * 11f;
            if (y is ItfaiyeMerkezi) return 34f;
            if (y is AskeriKomutanlik) return 28f + y.Seviye * 10f;
            if (y is PolisMerkezi) return 27f + (y.Seviye - 1) * 5f;
            if (y is SaglikVeEgitimMerkezi) return 26f + y.Seviye * 10f;
            if (y is SanayiTesisi) return 24f + y.Seviye * 8f;
            if (y is GeriDonusumMerkezi) return 20f + y.Seviye * 7f;
            if (y is MustakilEv) return 15f;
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
                hash = hash * 31 + Rotasyon;
                hash = hash * 31 + (int)motor.MevcutHava;
                hash = hash * 31 + (int)motor.MevcutGunZamani;

                int n = Sabitler.HARITA_SATIR;
                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++)
                    {
                        AraziTipi ar = motor.AraziTipiGetir(r, c);
                        Yapi b = motor.HaritaHucresiGetir(r, c);
                        hash = hash * 31 + (int)ar;
                        if (b != null)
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

        private void StatikSahneOnbelleginiGuncelle(SehirMotoru motor)
        {
            int imza = SahneImzasiHesapla(motor);

            if (statikCacheGecerli && statikSahneCache != null && statikSahneImza == imza)
            {
                return;
            }

            if (statikSahneCache == null)
            {
                statikSahneCache = new Bitmap(DUNYA_CACHE_GEN, DUNYA_CACHE_YUK, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            }

            float gercekZoom = Zoom;
            Zoom = DUNYA_CACHE_OLCEK;
            try
            {
                using (Graphics sg = Graphics.FromImage(statikSahneCache))
                {
                    sg.Clear(Color.Transparent);
                    sg.SmoothingMode = SmoothingMode.AntiAlias;
                    float kokX = DUNYA_CACHE_KOK_X;
                    float kokY = DUNYA_CACHE_KOK_Y;
                    int n = Sabitler.HARITA_SATIR;

                    AdaTabaniniCiz(sg, n, kokX, kokY);

                    // Zemin Karoları (çim, yol, şerit çizgisi, toprak)
                    for (int toplam = 0; toplam <= (n - 1) * 2; toplam++)
                    {
                        for (int gr = 0; gr < n; gr++)
                        {
                            int gc = toplam - gr;
                            if (gc < 0 || gc >= n) continue;

                            int dr, dc;
                            DonmusGriddenDunyaya(gr, gc, out dr, out dc);
                            ZeminKarosuCiz(sg, motor, gr, gc, dr, dc, kokX, kokY);
                        }
                    }

                    // Sabit 3D Binalar ve Low-Poly Ağaçlar / Çalılar (şantiye olmayan yapılar)
                    for (int toplam = 0; toplam <= (n - 1) * 2; toplam++)
                    {
                        for (int gr = 0; gr < n; gr++)
                        {
                            int gc = toplam - gr;
                            if (gc < 0 || gc >= n) continue;

                            int dr, dc;
                            DonmusGriddenDunyaya(gr, gc, out dr, out dc);
                            Yapi bina = motor.HaritaHucresiGetir(dr, dc);

                            if (bina != null)
                            {
                                if (!bina.InsaatHalindeMi)
                                {
                                    VoxelBinaCiz(sg, motor, bina, gr, gc, kokX, kokY, false);
                                }
                            }
                            else
                            {
                                AraziTipi arazi = motor.AraziTipiGetir(dr, dc);
                                if (arazi == AraziTipi.DogalYesilAlan)
                                {
                                    DogalBitkiOrtusuCiz(sg, gr, gc, dr, dc, kokX, kokY);
                                }
                            }
                        }
                    }
                }
            }
            finally
            {
                Zoom = gercekZoom;
            }

            statikSahneImza = imza;
            statikCacheGecerli = true;
            zoomluCacheGecerli = false;
        }

        private void ZoomluOnbellegiGuncelle()
        {
            if (statikSahneCache == null) return;
            if (zoomluCacheGecerli && zoomluSahneCache != null &&
                zoomluCacheImza == statikSahneImza &&
                Math.Abs(zoomluCacheOlcek - Zoom) < 0.0005f)
            {
                return;
            }

            float olcek = Zoom / DUNYA_CACHE_OLCEK;
            int zw = Math.Max(1, (int)Math.Round(DUNYA_CACHE_GEN * olcek));
            int zh = Math.Max(1, (int)Math.Round(DUNYA_CACHE_YUK * olcek));

            if (zoomluSahneCache == null || zoomluSahneCache.Width != zw || zoomluSahneCache.Height != zh)
            {
                if (zoomluSahneCache != null) zoomluSahneCache.Dispose();
                zoomluSahneCache = new Bitmap(zw, zh, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            }

            using (Graphics zg = Graphics.FromImage(zoomluSahneCache))
            {
                zg.Clear(Color.Transparent);
                zg.CompositingMode = CompositingMode.SourceCopy;
                zg.InterpolationMode = InterpolationMode.Bilinear;
                zg.PixelOffsetMode = PixelOffsetMode.Half;
                zg.DrawImage(statikSahneCache, 0, 0, zw, zh);
            }

            zoomluCacheOlcek = Zoom;
            zoomluCacheImza = statikSahneImza;
            zoomluCacheGecerli = true;
        }

        private void SecimVeHoverVurgulariniCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY,
            int seciliSatir, int seciliSutun, int fareSatir, int fareSutun, bool insaModuAktif)
        {
            Yapi seciliYapi = (seciliSatir >= 0 && seciliSutun >= 0)
                ? motor.HaritaHucresiGetir(seciliSatir, seciliSutun)
                : null;

            bool alanGoster = seciliYapi != null && !seciliYapi.InsaatHalindeMi &&
                (seciliYapi is IGuvenlikSaglayici || seciliYapi is SehirParki);

            if (insaModuAktif || alanGoster)
            {
                for (int gr = 0; gr < n; gr++)
                {
                    for (int gc = 0; gc < n; gc++)
                    {
                        int dr, dc;
                        DonmusGriddenDunyaya(gr, gc, out dr, out dc);
                        Yapi bina = motor.HaritaHucresiGetir(dr, dc);

                        if (insaModuAktif && bina == null)
                        {
                            AraziTipi arazi = motor.AraziTipiGetir(dr, dc);
                            if (arazi != AraziTipi.TekSeritliYol && arazi != AraziTipi.CiftSeritliYol && arazi != AraziTipi.YikilmisBinaTopragi)
                            {
                                PointF[] karo = new PointF[]
                                {
                                    IzometrikNokta(gr, gc, 0f, kokX, kokY),
                                    IzometrikNokta(gr, gc + 1f, 0f, kokX, kokY),
                                    IzometrikNokta(gr + 1f, gc + 1f, 0f, kokX, kokY),
                                    IzometrikNokta(gr + 1f, gc, 0f, kokX, kokY)
                                };
                                using (Pen hedefKalem = new Pen(Color.FromArgb(75, 255, 255, 255), 1f))
                                {
                                    g.DrawPolygon(hedefKalem, karo);
                                }
                            }
                        }

                        if (alanGoster)
                        {
                            int yaricap = (seciliYapi is IGuvenlikSaglayici)
                                ? ((IGuvenlikSaglayici)seciliYapi).KorumaYaricapi
                                : seciliYapi.EtkiYaricapi;

                            int mesafe = Math.Abs(dr - seciliYapi.Satir) + Math.Abs(dc - seciliYapi.Sutun);
                            if (mesafe <= yaricap)
                            {
                                PointF[] karo = new PointF[]
                                {
                                    IzometrikNokta(gr, gc, 0f, kokX, kokY),
                                    IzometrikNokta(gr, gc + 1f, 0f, kokX, kokY),
                                    IzometrikNokta(gr + 1f, gc + 1f, 0f, kokX, kokY),
                                    IzometrikNokta(gr + 1f, gc, 0f, kokX, kokY)
                                };
                                Color alanRengi = (seciliYapi is ItfaiyeMerkezi)
                                    ? Color.FromArgb(75, 239, 68, 68)
                                    : ((seciliYapi is IGuvenlikSaglayici)
                                        ? Color.FromArgb(80, 59, 130, 246)
                                        : Color.FromArgb(80, 34, 197, 94));
                                using (Brush ab = new SolidBrush(alanRengi))
                                {
                                    g.FillPolygon(ab, karo);
                                }
                            }
                        }
                    }
                }
            }

            if (seciliSatir >= 0 && seciliSutun >= 0 && seciliSatir < n && seciliSutun < n)
            {
                int rgr, rgc;
                switch (Rotasyon)
                {
                    case 1: rgr = seciliSutun; rgc = n - 1 - seciliSatir; break;
                    case 2: rgr = n - 1 - seciliSatir; rgc = n - 1 - seciliSutun; break;
                    case 3: rgr = n - 1 - seciliSutun; rgc = seciliSatir; break;
                    default: rgr = seciliSatir; rgc = seciliSutun; break;
                }
                PointF[] karo = new PointF[]
                {
                    IzometrikNokta(rgr, rgc, 0f, kokX, kokY),
                    IzometrikNokta(rgr, rgc + 1f, 0f, kokX, kokY),
                    IzometrikNokta(rgr + 1f, rgc + 1f, 0f, kokX, kokY),
                    IzometrikNokta(rgr + 1f, rgc, 0f, kokX, kokY)
                };
                using (Pen secimKalem = new Pen(Color.Gold, 2.8f))
                {
                    g.DrawPolygon(secimKalem, karo);
                }

                if (seciliYapi != null && !seciliYapi.InsaatHalindeMi)
                {
                    float tepeZ = BinaYuksekligiGetir(seciliYapi) + 14f;
                    PointF rozet = IzometrikNokta(rgr + 0.5f, rgc + 0.5f, tepeZ, kokX, kokY);

                    int barW = Math.Max(24, (int)(36 * Zoom));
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
                            string etiket = string.Format("{0} (Sv.{1})", seciliYapi.KisaEtiket, seciliYapi.Seviye);
                            SizeF boy = g.MeasureString(etiket, f);
                            RectangleF kutu = new RectangleF(rozet.X - boy.Width / 2 - 4, by - boy.Height - 4, boy.Width + 8, boy.Height + 2);
                            g.FillRectangle(arka, kutu);
                            g.DrawString(etiket, f, Brushes.Gold, kutu.X + 4, kutu.Y + 1);
                        }
                    }
                }
            }
            else if (fareSatir >= 0 && fareSutun >= 0 && fareSatir < n && fareSutun < n)
            {
                int rgr, rgc;
                switch (Rotasyon)
                {
                    case 1: rgr = fareSutun; rgc = n - 1 - fareSatir; break;
                    case 2: rgr = n - 1 - fareSatir; rgc = n - 1 - fareSutun; break;
                    case 3: rgr = n - 1 - fareSutun; rgc = fareSatir; break;
                    default: rgr = fareSatir; rgc = fareSutun; break;
                }
                Yapi bina = motor.HaritaHucresiGetir(fareSatir, fareSutun);
                Color vurgu = insaModuAktif && bina == null ? Color.FromArgb(34, 211, 238) : Color.White;
                PointF[] karo = new PointF[]
                {
                    IzometrikNokta(rgr, rgc, 0f, kokX, kokY),
                    IzometrikNokta(rgr, rgc + 1f, 0f, kokX, kokY),
                    IzometrikNokta(rgr + 1f, rgc + 1f, 0f, kokX, kokY),
                    IzometrikNokta(rgr + 1f, rgc, 0f, kokX, kokY)
                };
                using (Pen fareKalem = new Pen(vurgu, 2.0f))
                {
                    g.DrawPolygon(fareKalem, karo);
                }
            }
        }

        public void SahneyiCiz(Graphics g, int w, int h, SehirMotoru motor,
            int seciliSatir, int seciliSutun, int fareSatir, int fareSutun, bool insaModuAktif)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            aktifGunZamani = motor.MevcutGunZamani;

            float kokX = w * 0.5f + PanX;
            float kokY = h * 0.5f + PanY;
            int n = Sabitler.HARITA_SATIR;

            // 1) Okyanus arka plan gradyanı doğrudan ekrana çizilir (önbellekli LinearGradientBrush)
            OkyanusArkaPlaniCiz(g, w, h, motor.MevcutHava, motor.MevcutGunZamani);

            // 2) Hareketli deniz dalgaları (ada tabanının arkasında kalacak şekilde)
            OkyanusDalgalariCiz(g, w, h);

            // 3) Statik dünya-koordinat katmanını önbellekten PanX/PanY ofseti ve Zoom ölçeği ile çiz
            //    (harita içeriği/rotasyon/hava/gün zamanı değişmedikçe sıfır yeniden çizim!)
            StatikSahneOnbelleginiGuncelle(motor);
            if (statikSahneCache != null)
            {
                float olcek = Zoom / DUNYA_CACHE_OLCEK;
                float hedefX = kokX + DUNYA_CACHE_SOL * olcek;
                float hedefY = kokY + DUNYA_CACHE_UST * olcek;
                bool zoomDegisti = Math.Abs(sonCizilenZoom - Zoom) >= 0.0005f;
                sonCizilenZoom = Zoom;

                if (!zoomDegisti && olcek <= MAX_ZOOMLU_CACHE_OLCEK)
                {
                    // Zoom sabit ve makul boyuttayken önceden örneklenmiş kopyadan unscaled (~3 ms) çiz
                    ZoomluOnbellegiGuncelle();
                    if (zoomluSahneCache != null)
                    {
                        g.DrawImageUnscaled(zoomluSahneCache, (int)Math.Round(hedefX), (int)Math.Round(hedefY));
                    }
                }
                else
                {
                    // Zoom değişimi sırasında veya yüksek zoomda (>1.25x) yalnızca ekranda görünen bölgeyi çiz
                    float kaynakX0 = Math.Max(0f, -hedefX / olcek);
                    float kaynakY0 = Math.Max(0f, -hedefY / olcek);
                    float kaynakX1 = Math.Min(DUNYA_CACHE_GEN, (w - hedefX) / olcek);
                    float kaynakY1 = Math.Min(DUNYA_CACHE_YUK, (h - hedefY) / olcek);

                    if (kaynakX1 > kaynakX0 && kaynakY1 > kaynakY0)
                    {
                        RectangleF srcRect = new RectangleF(kaynakX0, kaynakY0, kaynakX1 - kaynakX0, kaynakY1 - kaynakY0);
                        RectangleF dstRect = new RectangleF(
                            hedefX + kaynakX0 * olcek,
                            hedefY + kaynakY0 * olcek,
                            (kaynakX1 - kaynakX0) * olcek,
                            (kaynakY1 - kaynakY0) * olcek);

                        InterpolationMode eskiMod = g.InterpolationMode;
                        g.InterpolationMode = InterpolationMode.Bilinear;
                        g.DrawImage(statikSahneCache, dstRect, srcRect, GraphicsUnit.Pixel);
                        g.InterpolationMode = eskiMod;
                    }
                }
            }

            // 4) Dinamik seçim, yetki/etki alanı ve fare hover vurguları
            SecimVeHoverVurgulariniCiz(g, motor, n, kokX, kokY, seciliSatir, seciliSutun, fareSatir, fareSutun, insaModuAktif);

            // 5) Yelkenli tekne salınımı
            YelkenliTekneleriCiz(g, n, kokX, kokY);

            // 3) Sivil Şehir Trafiği (her karede hareket eden araçlar)
            SehirTrafigiCiz(g, motor, n, kokX, kokY);

            // 4) Hareketli/Animasyonlu Şantiyeler ve Yangın Alev Efektleri
            for (int toplam = 0; toplam <= (n - 1) * 2; toplam++)
            {
                for (int gr = 0; gr < n; gr++)
                {
                    int gc = toplam - gr;
                    if (gc < 0 || gc >= n) continue;

                    PointF merkez = IzometrikNokta(gr + 0.5f, gc + 0.5f, 0f, kokX, kokY);
                    if (!EkranIcindeMi(merkez, w, h)) continue;

                    int dr, dc;
                    DonmusGriddenDunyaya(gr, gc, out dr, out dc);
                    Yapi bina = motor.HaritaHucresiGetir(dr, dc);

                    if (bina != null)
                    {
                        if (bina.InsaatHalindeMi)
                        {
                            InsaatSantiyeCiz(g, bina, gr, gc, kokX, kokY, dr == seciliSatir && dc == seciliSutun);
                        }
                        else if (bina.YanginVarMi)
                        {
                            BinaYanginEfektiCiz(g, bina, gr, gc, kokX, kokY);
                        }
                    }
                }
            }

            // 5) Canlı Görevdeki Polis Devriye Araçları ve İtfaiye Kamyonları (+ Yangın Söndürme Su Jeti!)
            GorevAraclariniCiz(g, motor, kokX, kokY);

            // 6) Gece/Akşam yol lambaları ışığı, atmosfer ve hava katmanı
            if (motor.MevcutGunZamani != GunZamani.Gunduz)
            {
                SokakLambalariIsigiCiz(g, motor, n, kokX, kokY);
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
            string aracTipi, bool gcYonundeMi)
        {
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

        private void SivilAracIlerlet(SivilArac arac, SehirMotoru motor, float deltaTime)
        {
            if (!motor.YolVarMi(arac.Satir, arac.Sutun))
            {
                arac.Ilerleme = 99f;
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
            Point duzAday = new Point(-1, -1);

            for (int d = 0; d < 4; d++)
            {
                int nr = curR + drs[d];
                int nc = curC + dcs[d];
                if (!motor.YolVarMi(nr, nc)) continue;
                if (nr == eskiR && nc == eskiC) continue; // Geri dönmekten kaçın (önce dönemeç veya düz!)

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
            else if (motor.YolVarMi(eskiR, eskiC))
            {
                // Gerçek çıkmaz sokaksa o zaman geri döner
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

            // Yol kalmayan araçları temizle
            for (int i = sivilAraclar.Count - 1; i >= 0; i--)
            {
                if (!motor.YolVarMi(sivilAraclar[i].Satir, sivilAraclar[i].Sutun))
                {
                    sivilAraclar.RemoveAt(i);
                }
            }

            if (yolKareleri.Count < 2)
            {
                sivilAraclar.Clear();
                return;
            }

            int hedefAracSayisi = Math.Min(18, Math.Max(4, yolKareleri.Count / 5));
            string[] tipler = new string[] { "OTO_YESIL", "OTO_BORDO", "OTO_MAVI", "OTOBUS", "KAMYONET", "AMBULANS" };
            int[] drs = new int[] { -1, 0, 1, 0 };
            int[] dcs = new int[] { 0, 1, 0, -1 };

            int deneme = 0;
            while (sivilAraclar.Count < hedefAracSayisi && deneme < 40)
            {
                deneme++;
                Point p = yolKareleri[trafikRnd.Next(yolKareleri.Count)];
                List<Point> komsular = new List<Point>();
                for (int d = 0; d < 4; d++)
                {
                    int nr = p.X + drs[d];
                    int nc = p.Y + dcs[d];
                    if (motor.YolVarMi(nr, nc)) komsular.Add(new Point(nr, nc));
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
                yeni.Tip = tipler[trafikRnd.Next(tipler.Length)];
                sivilAraclar.Add(yeni);
            }
        }

        public void SivilTrafigiGuncelle(SehirMotoru motor, float deltaTime = 0.090f)
        {
            if (motor == null || deltaTime <= 0f) return;
            SivilTrafigiSenkronizeEt(motor, Sabitler.HARITA_SATIR);

            foreach (SivilArac arac in sivilAraclar)
            {
                SivilAracIlerlet(arac, motor, deltaTime);
            }
        }

        private void SehirTrafigiCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY)
        {
            foreach (SivilArac arac in sivilAraclar)
            {
                int dirR = arac.HedefSatir - arac.Satir;
                int dirC = arac.HedefSutun - arac.Sutun;

                // Kare merkezi üzerinden doğrusal ilerleme
                float anlikR = arac.Satir + dirR * arac.Ilerleme + 0.5f;
                float anlikC = arac.Sutun + dirC * arac.Ilerleme + 0.5f;

                // Çift şeritli yolda sağ şerit ofseti uygula; tek şeritlide tam orta çizgiden gitsin
                AraziTipi zemin = motor.AraziTipiGetir(arac.Satir, arac.Sutun);
                if (zemin == AraziTipi.CiftSeritliYol && (dirR != 0 || dirC != 0))
                {
                    float sagR = dirC;
                    float sagC = -dirR;
                    anlikR += sagR * 0.21f;
                    anlikC += sagC * 0.21f;
                }

                float gr, gc;
                DunyadanDonmusGride(anlikR, anlikC, out gr, out gc);

                bool dunyaSutunYonu = Math.Abs(dirC) >= Math.Abs(dirR);
                bool gcYonu = (Rotasyon % 2 == 0) ? dunyaSutunYonu : !dunyaSutunYonu;

                PrototipAracCiz(g, kokX, kokY, gr, gc, arac.Tip, gcYonu);
            }
        }

        /// <summary>
        /// Sahadaki aktif Polis Devriye Araçlarını ve Yangına Müdahale Eden İtfaiye Kamyonlarını çizer.
        /// </summary>
        private void GorevAraclariniCiz(Graphics g, SehirMotoru motor, float kokX, float kokY)
        {
            foreach (GorevAraci arac in motor.GorevAraclari)
            {
                if (!arac.SahadaAktifMi) continue;

                float gr, gc;
                DunyadanDonmusGride(arac.AnlikSatir + 0.5f, arac.AnlikSutun + 0.5f, out gr, out gc);

                bool dunyaSutunYonu = Math.Abs(arac.BaktigiSutunYonu) >= Math.Abs(arac.BaktigiSatirYonu);
                bool gcYonu = (Rotasyon % 2 == 0) ? dunyaSutunYonu : !dunyaSutunYonu;

                string kod = (arac.Tip == GorevAraciTipi.PolisDevriye) ? "POLIS" : "ITFAIYE";
                PrototipAracCiz(g, kokX, kokY, gr, gc, kod, gcYonu);

                // İtfaiye aracı yangın söndürüyorsa yanan eve doğru canlı basınçlı su jeti çiz!
                if (arac.Durum == GorevAraciDurumu.YanginSonduruyor && arac.HedefYananBina != null)
                {
                    float hgr, hgc;
                    DunyadanDonmusGride(arac.HedefYananBina.Satir + 0.5f, arac.HedefYananBina.Sutun + 0.5f, out hgr, out hgc);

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

                // Görev aracı durum etiketi
                if (Zoom >= 0.52f)
                {
                    PointF tepe = IzometrikNokta(gr, gc, 13f, kokX, kokY);
                    string etiket = (arac.Tip == GorevAraciTipi.PolisDevriye)
                        ? "POLİS DEVRİYESİ"
                        : (arac.Durum == GorevAraciDurumu.YanginSonduruyor
                            ? string.Format("YANGIN SÖNDÜRÜLÜYOR (%{0:F0})", arac.HedefYananBina != null ? 100 - arac.HedefYananBina.YanginSiddeti : 100)
                            : (arac.Durum == GorevAraciDurumu.MerkezeDonuyor ? "112 MERKEZE DÖNÜYOR" : "112 YANGINA GİDİYOR!"));

                    Color etiketRenk = (arac.Tip == GorevAraciTipi.PolisDevriye) ? Color.LightSkyBlue : Color.FromArgb(254, 202, 202);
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
        }

        private void BinaYanginEfektiCiz(Graphics g, Yapi bina, int gr, int gc, float kokX, float kokY)
        {
            float catiZ = BinaYuksekligiGetir(bina) * 0.78f;
            float titresim = ((AnimasyonAdimi % 5) - 2) * 1.4f;
            PointF m = IzometrikNokta(gr + 0.5f, gc + 0.5f, catiZ, kokX, kokY);
            float s = Zoom;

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

        private void VoxelBinaCiz(Graphics g, SehirMotoru motor, Yapi y, int gr, int gc, float kokX, float kokY, bool seciliMi)
        {
            PointF[] golge = new PointF[]
            {
                IzometrikNokta(gr + 0.16f, gc + 0.22f, 0.2f, kokX, kokY),
                IzometrikNokta(gr + 0.16f, gc + 1.10f, 0.2f, kokX, kokY),
                IzometrikNokta(gr + 0.96f, gc + 1.10f, 0.2f, kokX, kokY),
                IzometrikNokta(gr + 0.96f, gc + 0.22f, 0.2f, kokX, kokY)
            };
            using (Brush golgeFirca = new SolidBrush(Color.FromArgb(42, 15, 23, 42)))
            {
                g.FillPolygon(golgeFirca, golge);
            }

            if (y is MustakilEv)
            {
                Gorsel1TekKatliEvCiz(g, gr, gc, kokX, kokY, y.Satir, y.Sutun);
            }
            else if (y is Gokdelen)
            {
                GorselGokdelenCiz(g, y, gr, gc, kokX, kokY);
            }
            else if (y is EkoApartman)
            {
                Gorsel3CokKatliApartmanCiz(g, y, gr, gc, kokX, kokY);
            }
            else if (y is ItfaiyeMerkezi)
            {
                Gorsel2ItfaiyeMerkeziCiz(g, motor, y, gr, gc, kokX, kokY);
            }
            else if (y is PolisMerkezi)
            {
                Gorsel4PolisMerkeziCiz(g, motor, y, gr, gc, kokX, kokY);
            }
            else if (y is SaglikVeEgitimMerkezi)
            {
                GorselHastaneCiz(g, y, gr, gc, kokX, kokY);
            }
            else if (y is SehirParki)
            {
                IzometrikKutuCiz(g, kokX, kokY, gr + 0.10f, gc + 0.10f, gr + 0.90f, gc + 0.90f, 0f, 1.8f,
                    Color.FromArgb(236, 228, 206), Color.FromArgb(212, 202, 178), Color.FromArgb(192, 182, 158));

                PointF havuz = IzometrikNokta(gr + 0.50f, gc + 0.50f, 2.2f, kokX, kokY);
                float hr = 11f * Zoom;
                using (Brush suFirca = new SolidBrush(Color.FromArgb(82, 202, 228)))
                using (Pen havuzKenar = new Pen(Color.White, 1.8f))
                {
                    g.FillEllipse(suFirca, havuz.X - hr, havuz.Y - hr * 0.52f, hr * 2f, hr * 1.04f);
                    g.DrawEllipse(havuzKenar, havuz.X - hr, havuz.Y - hr * 0.52f, hr * 2f, hr * 1.04f);
                }

                LowPolyAgacCiz(g, kokX, kokY, gr + 0.20f, gc + 0.20f, 0.68f, false);
                LowPolyAgacCiz(g, kokX, kokY, gr + 0.80f, gc + 0.22f, 0.64f, true);
                LowPolyAgacCiz(g, kokX, kokY, gr + 0.22f, gc + 0.80f, 0.65f, false);
                if (y.Seviye >= 2)
                {
                    LowPolyAgacCiz(g, kokX, kokY, gr + 0.80f, gc + 0.80f, 0.72f, false);
                }
            }
            else if (y is GeriDonusumMerkezi)
            {
                GorselAtikDeposuCiz(g, y, gr, gc, kokX, kokY);
            }
            else if (y is SanayiTesisi)
            {
                GorselFabrikaCiz(g, y, gr, gc, kokX, kokY);
            }
            else if (y is AskeriKomutanlik)
            {
                GorselAskeriUsCiz(g, y, gr, gc, kokX, kokY);
            }

            // Yol bağlantısı yoksa uyarı rozeti göster
            if (!y.InsaatHalindeMi && !motor.YapiYolaBagliMi(y) && Zoom >= 0.48f)
            {
                float uyariZ = BinaYuksekligiGetir(y) + 18f;
                PointF uNokta = IzometrikNokta(gr + 0.5f, gc + 0.5f, uyariZ, kokX, kokY);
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

            if (y.Dayaniklilik < 100 || seciliMi)
            {
                float tepeZ = BinaYuksekligiGetir(y) + 14f;
                PointF rozet = IzometrikNokta(gr + 0.5f, gc + 0.5f, tepeZ, kokX, kokY);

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
            // 1) Arka-sol yüksek gri-mor 112 Kulesi
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.08f, gc + 0.08f, gr + 0.34f, gc + 0.34f, 0f, 31f,
                Color.FromArgb(104, 100, 124), Color.FromArgb(92, 88, 112), Color.FromArgb(70, 66, 88));
            // Kule kırmızı çatı tablası
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.05f, gc + 0.05f, gr + 0.37f, gc + 0.37f, 31f, 33.5f,
                Color.FromArgb(228, 76, 58), Color.FromArgb(204, 62, 46), Color.FromArgb(172, 48, 34));
            // Kule üstü siren hoparlörü
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.16f, gc + 0.16f, gr + 0.26f, gc + 0.26f, 33.5f, 36.5f,
                Color.FromArgb(226, 232, 240), Color.FromArgb(194, 204, 214), Color.FromArgb(148, 163, 184));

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
                Color.FromArgb(62, 66, 78), Color.FromArgb(182, 138, 102), Color.FromArgb(152, 112, 80));
            // Garaj düz çatı beyaz parapet bordürü
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.13f, gc + 0.45f, gr + 0.77f, gc + 0.93f, 15.5f, 17.0f,
                Color.FromArgb(64, 68, 82), Color.FromArgb(226, 232, 240), Color.FromArgb(194, 204, 214));
            // Kırmızı garaj kapısı
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.72f, gc + 0.52f, gr + 0.77f, gc + 0.86f, 0f, 13.0f,
                Color.FromArgb(196, 56, 42), Color.FromArgb(196, 56, 42), Color.FromArgb(164, 42, 30));

            // 3) Sol-ön 2 katlı kırmızı ana itfaiye binası
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.28f, gc + 0.12f, gr + 0.86f, gc + 0.54f, 0f, 22.5f,
                Color.FromArgb(62, 66, 78), Color.FromArgb(194, 58, 42), Color.FromArgb(162, 44, 30));
            // Beyaz parapet + koyu çatı
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.27f, gc + 0.11f, gr + 0.87f, gc + 0.55f, 22.5f, 24.0f,
                Color.FromArgb(62, 66, 78), Color.FromArgb(232, 238, 244), Color.FromArgb(198, 208, 218));
            // Yatay mavi bant pencereler
            CephePencereleriCiz(g, kokX, kokY, gr + 0.28f, gc + 0.12f, gr + 0.86f, gc + 0.54f, 3f, 22f,
                2, 3, Color.FromArgb(146, 206, 234));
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

            // 4) Polis devriye aracı şu an devriyede değilse merkezin önünde park halinde bekler!
            if (motor.MerkezAraciGarajdaMi(y))
            {
                PrototipAracCiz(g, kokX, kokY, gr + 0.86f, gc + 0.74f, "POLIS", false);
            }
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
            using (Brush sahaFirca = new SolidBrush(Color.FromArgb(118, 132, 134)))
            {
                g.FillPolygon(sahaFirca, saha);
            }

            // 2) Uzun Sarı/Kehribar Ana Atık Deposu Binası
            IzometrikKutuCiz(g, kokX, kokY, gr + 0.14f, gc + 0.18f, gr + 0.56f, gc + 0.90f, 0f, h,
                Color.FromArgb(255, 210, 42), Color.FromArgb(252, 186, 18), Color.FromArgb(228, 158, 8));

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

        private void LowPolyKureCiz(Graphics g, float cx, float cy, float r, Color[] palet, int golgeKaymasi)
        {
            if (r < 2.2f) return;

            PointF[] dis = new PointF[8];
            float[] acilar = new float[] { -90f, -42f, 4f, 48f, 92f, 138f, 182f, 226f };
            float[] oranlar = new float[] { 1.00f, 0.96f, 1.02f, 0.95f, 0.98f, 0.94f, 1.01f, 0.97f };

            for (int i = 0; i < 8; i++)
            {
                double rad = acilar[i] * Math.PI / 180.0;
                dis[i] = new PointF(
                    cx + (float)Math.Cos(rad) * r * oranlar[i],
                    cy + (float)Math.Sin(rad) * r * oranlar[i] * 0.94f);
            }

            if (Zoom < 0.48f)
            {
                PointF odak = new PointF(cx - r * 0.18f, cy - r * 0.18f);
                for (int i = 0; i < 8; i++)
                {
                    int j = (i + 1) % 8;
                    LowPolyUcgenDoldur(g, odak, dis[i], dis[j], cx, cy, r, palet, golgeKaymasi);
                }
                return;
            }

            PointF tepe = new PointF(cx - r * 0.14f, cy - r * 0.18f);
            PointF[] ic = new PointF[5];
            float[] icAcilar = new float[] { -100f, -24f, 46f, 124f, 198f };
            for (int i = 0; i < 5; i++)
            {
                double rad = icAcilar[i] * Math.PI / 180.0;
                ic[i] = new PointF(
                    cx + (float)Math.Cos(rad) * r * 0.50f,
                    cy + (float)Math.Sin(rad) * r * 0.48f);
            }

            for (int i = 0; i < 5; i++)
            {
                LowPolyUcgenDoldur(g, tepe, ic[i], ic[(i + 1) % 5], cx, cy, r, palet, golgeKaymasi);
            }

            LowPolyUcgenDoldur(g, dis[0], dis[1], ic[0], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, ic[0], dis[1], ic[1], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, dis[1], dis[2], ic[1], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, dis[2], dis[3], ic[1], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, ic[1], dis[3], ic[2], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, dis[3], dis[4], ic[2], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, ic[2], dis[4], ic[3], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, dis[4], dis[5], ic[3], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, dis[5], dis[6], ic[3], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, ic[3], dis[6], ic[4], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, dis[6], dis[7], ic[4], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, ic[4], dis[7], ic[0], cx, cy, r, palet, golgeKaymasi);
            LowPolyUcgenDoldur(g, dis[7], dis[0], ic[0], cx, cy, r, palet, golgeKaymasi);
        }

        private void LowPolyUcgenDoldur(Graphics g, PointF p1, PointF p2, PointF p3,
            float cx, float cy, float r, Color[] palet, int golgeKaymasi)
        {
            float mx = (p1.X + p2.X + p3.X) / 3.0f;
            float my = (p1.Y + p2.Y + p3.Y) / 3.0f;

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
            if (idx >= palet.Length) idx = palet.Length - 1;

            PointF[] ucgen = new PointF[] { p1, p2, p3 };
            Brush[] fircalar = (palet == LowPolyPembePalet) ? LowPolyPembeFircalar : LowPolyYesilFircalar;
            Pen[] kalemler = (palet == LowPolyPembePalet) ? LowPolyPembeKalemler : LowPolyYesilKalemler;
            g.FillPolygon(fircalar[idx], ucgen);
            g.DrawPolygon(kalemler[idx], ucgen);
        }

        private void LowPolyAgacCiz(Graphics g, float kokX, float kokY, float mr, float mc, float olcek, bool pembeCicekli)
        {
            PointF taban = IzometrikNokta(mr, mc, 0f, kokX, kokY);
            float s = Zoom * olcek;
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
            Color ustDeniz = Color.FromArgb(104, 201, 219);
            Color altDeniz = Color.FromArgb(77, 179, 202);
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

        private void AdaTabaniniCiz(Graphics g, int n, float kokX, float kokY)
        {
            float sahilPayi = 0.55f;
            float derinlik = 18.0f;

            PointF kUst = IzometrikNokta(-sahilPayi, -sahilPayi, 0f, kokX, kokY);
            PointF kSag = IzometrikNokta(-sahilPayi, n + sahilPayi, 0f, kokX, kokY);
            PointF kAlt = IzometrikNokta(n + sahilPayi, n + sahilPayi, 0f, kokX, kokY);
            PointF kSol = IzometrikNokta(n + sahilPayi, -sahilPayi, 0f, kokX, kokY);

            PointF dSag = IzometrikNokta(-sahilPayi, n + sahilPayi, -derinlik, kokX, kokY);
            PointF dAlt = IzometrikNokta(n + sahilPayi, n + sahilPayi, -derinlik, kokX, kokY);
            PointF dSol = IzometrikNokta(n + sahilPayi, -sahilPayi, -derinlik, kokX, kokY);

            using (Pen kopuk = new Pen(Color.FromArgb(140, 235, 252, 255), Math.Max(2f, 5f * Zoom)))
            {
                g.DrawLines(kopuk, new PointF[] { dSol, dAlt, dSag });
            }

            using (Brush solKaya = new SolidBrush(Color.FromArgb(194, 178, 138)))
            {
                g.FillPolygon(solKaya, new PointF[] { kSol, kAlt, dAlt, dSol });
            }

            using (Brush sagKaya = new SolidBrush(Color.FromArgb(164, 148, 110)))
            {
                g.FillPolygon(sagKaya, new PointF[] { kAlt, kSag, dSag, dAlt });
            }

            using (Brush kumFirca = new SolidBrush(Color.FromArgb(238, 226, 194)))
            {
                g.FillPolygon(kumFirca, new PointF[] { kUst, kSag, kAlt, kSol });
            }

            PointF cUst = IzometrikNokta(0f, 0f, 0f, kokX, kokY);
            PointF cSag = IzometrikNokta(0f, n, 0f, kokX, kokY);
            PointF cAlt = IzometrikNokta(n, n, 0f, kokX, kokY);
            PointF cSol = IzometrikNokta(n, 0f, 0f, kokX, kokY);
            using (Brush anaCayir = new SolidBrush(Color.FromArgb(164, 206, 114)))
            {
                g.FillPolygon(anaCayir, new PointF[] { cUst, cSag, cAlt, cSol });
            }

            IzometrikKutuCiz(g, kokX, kokY, n + 0.1f, 9.7f, n + 1.35f, 10.35f, -2f, 2f,
                Color.FromArgb(196, 148, 96), Color.FromArgb(160, 116, 70), Color.FromArgb(136, 96, 56));
        }

        private void YelkenliTekneleriCiz(Graphics g, int n, float kokX, float kokY)
        {
            float salinim = (float)Math.Sin(AnimasyonAdimi * 0.08) * 0.15f;
            YelkenliTekneCiz(g, kokX, kokY, n + 2.0f + salinim, 11.4f);
            YelkenliTekneCiz(g, kokX, kokY, n + 2.5f, 8.6f - salinim);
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
            bool kuzey = false, guney = false, bati = false, dogu = false;
            int r1, c1;
            if (gr > 0) { DonmusGriddenDunyaya(gr - 1, gc, out r1, out c1); kuzey = motor.YolVarMi(r1, c1); }
            if (gr < Sabitler.HARITA_SATIR - 1) { DonmusGriddenDunyaya(gr + 1, gc, out r1, out c1); guney = motor.YolVarMi(r1, c1); }
            if (gc > 0) { DonmusGriddenDunyaya(gr, gc - 1, out r1, out c1); bati = motor.YolVarMi(r1, c1); }
            if (gc < Sabitler.HARITA_SUTUN - 1) { DonmusGriddenDunyaya(gr, gc + 1, out r1, out c1); dogu = motor.YolVarMi(r1, c1); }

            // Kaldırım tabanı
            using (Brush kaldirim = new SolidBrush(Color.FromArgb(208, 216, 226)))
            {
                g.FillPolygon(kaldirim, karo);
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
            using (Brush asfalt = new SolidBrush(Color.FromArgb(96, 106, 120)))
            {
                g.FillPolygon(asfalt, new PointF[] { aUst, aSag, aAlt, aSol });
            }

            // Dönüş/bağlantı kollarını kesintisiz tamamlamak için çapraz asfalt şeritleri
            using (Brush asfalt = new SolidBrush(Color.FromArgb(96, 106, 120)))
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
            using (Pen serit = new Pen(Color.FromArgb(225, 248, 250, 252), Math.Max(1f, 1.4f * Zoom)))
            {
                serit.DashStyle = DashStyle.Dash;
                if (kuzey) g.DrawLine(serit, merkez, IzometrikNokta(gr, gc + 0.5f, 0.6f, kokX, kokY));
                if (guney) g.DrawLine(serit, merkez, IzometrikNokta(gr + 1f, gc + 0.5f, 0.6f, kokX, kokY));
                if (bati) g.DrawLine(serit, merkez, IzometrikNokta(gr + 0.5f, gc, 0.6f, kokX, kokY));
                if (dogu) g.DrawLine(serit, merkez, IzometrikNokta(gr + 0.5f, gc + 1f, 0.6f, kokX, kokY));
            }
        }

        private void CiftSeritliBulvarKarosuCiz(Graphics g, SehirMotoru motor, int gr, int gc, float kokX, float kokY, PointF[] karo)
        {
            bool kuzey = false, guney = false, bati = false, dogu = false;
            int r1, c1, komsuSayisi = 0;

            if (gr > 0) { DonmusGriddenDunyaya(gr - 1, gc, out r1, out c1); kuzey = motor.YolVarMi(r1, c1); if (kuzey) komsuSayisi++; }
            if (gr < Sabitler.HARITA_SATIR - 1) { DonmusGriddenDunyaya(gr + 1, gc, out r1, out c1); guney = motor.YolVarMi(r1, c1); if (guney) komsuSayisi++; }
            if (gc > 0) { DonmusGriddenDunyaya(gr, gc - 1, out r1, out c1); bati = motor.YolVarMi(r1, c1); if (bati) komsuSayisi++; }
            if (gc < Sabitler.HARITA_SUTUN - 1) { DonmusGriddenDunyaya(gr, gc + 1, out r1, out c1); dogu = motor.YolVarMi(r1, c1); if (dogu) komsuSayisi++; }

            using (Brush kaldirim = new SolidBrush(Color.FromArgb(226, 232, 240)))
            {
                g.FillPolygon(kaldirim, karo);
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
            using (Brush koyuAsfalt = new SolidBrush(Color.FromArgb(64, 74, 86)))
            {
                g.FillPolygon(koyuAsfalt, new PointF[] { aUst, aSag, aAlt, aSol });
            }

            if (komsuSayisi == 0) { kuzey = true; guney = true; }

            using (Pen sariRefuj = new Pen(Color.FromArgb(250, 204, 21), Math.Max(1.2f, 1.8f * Zoom)))
            using (Pen beyazSerit = new Pen(Color.FromArgb(225, 248, 250, 252), Math.Max(1f, 1.3f * Zoom)))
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
        }

        private void DogalAciliYesilZeminCiz(Graphics g, int gr, int gc, int dr, int dc, float kokX, float kokY, bool bosMu)
        {
            int h1 = ParselHash(dr, dc, 1);
            int varyasyon = (h1 % 3);

            float o1 = ((h1 % 30) - 15) * 0.012f;
            float o2 = (((h1 >> 5) % 30) - 15) * 0.012f;
            float o3 = (((h1 >> 10) % 30) - 15) * 0.012f;

            Color yamaRengi;
            if (varyasyon == 0) yamaRengi = Color.FromArgb(145, 198, 102);
            else if (varyasyon == 1) yamaRengi = Color.FromArgb(176, 216, 126);
            else yamaRengi = Color.FromArgb(156, 204, 110);

            PointF[] dogalYama = new PointF[]
            {
                IzometrikNokta(gr - 0.08f + o1, gc + 0.22f + o2, 0f, kokX, kokY),
                IzometrikNokta(gr + 0.18f + o2, gc + 1.08f + o3, 0f, kokX, kokY),
                IzometrikNokta(gr + 0.88f + o3, gc + 1.05f - o1, 0f, kokX, kokY),
                IzometrikNokta(gr + 1.10f - o2, gc + 0.62f + o1, 0f, kokX, kokY),
                IzometrikNokta(gr + 0.82f + o1, gc - 0.08f + o3, 0f, kokX, kokY)
            };

            using (Brush yamaFirca = new SolidBrush(Color.FromArgb(165, yamaRengi)))
            {
                g.FillPolygon(yamaFirca, dogalYama);
            }

            if (bosMu && Zoom >= 0.52f && (h1 % 4 != 0))
            {
                float cr = gr + 0.25f + ((h1 % 50) * 0.01f);
                float cc = gc + 0.25f + (((h1 >> 6) % 50) * 0.01f);
                PointF ot = IzometrikNokta(cr, cc, 0.2f, kokX, kokY);
                float s = Math.Max(1f, Zoom);
                using (Pen otKalem = new Pen(Color.FromArgb(104, 162, 68), 1.3f))
                {
                    g.DrawLine(otKalem, ot.X, ot.Y, ot.X - 3.5f * s, ot.Y - 4.5f * s);
                    g.DrawLine(otKalem, ot.X, ot.Y, ot.X + 0.5f * s, ot.Y - 5.5f * s);
                    g.DrawLine(otKalem, ot.X, ot.Y, ot.X + 3.8f * s, ot.Y - 4.0f * s);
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

            float hedefYuk = BinaYuksekligiGetir(y);
            float oran = (float)(y.InsaatYuzdesi / 100.0);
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

            float vincTepeZ = hedefYuk + 12f;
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

            PointF etiketNokta = IzometrikNokta(gr + 0.5f, gc + 0.5f, vincTepeZ + 6f, kokX, kokY);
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
            PointF tUst = IzometrikNokta(gr0, gc0, zUst, kokX, kokY);
            PointF tSag = IzometrikNokta(gr0, gc1, zUst, kokX, kokY);
            PointF tAlt = IzometrikNokta(gr1, gc1, zUst, kokX, kokY);
            PointF tSol = IzometrikNokta(gr1, gc0, zUst, kokX, kokY);

            PointF bSag = IzometrikNokta(gr0, gc1, zAlt, kokX, kokY);
            PointF bAlt = IzometrikNokta(gr1, gc1, zAlt, kokX, kokY);
            PointF bSol = IzometrikNokta(gr1, gc0, zAlt, kokX, kokY);

            using (Brush solFirca = new SolidBrush(solRenk))
            using (Brush sagFirca = new SolidBrush(sagRenk))
            using (Brush ustFirca = new SolidBrush(ustRenk))
            using (Pen kenar = new Pen(Color.FromArgb(55, 15, 23, 42), 1f))
            {
                PointF[] solYuz = new PointF[] { tSol, tAlt, bAlt, bSol };
                PointF[] sagYuz = new PointF[] { tAlt, tSag, bSag, bAlt };
                PointF[] ustYuz = new PointF[] { tUst, tSag, tAlt, tSol };

                g.FillPolygon(solFirca, solYuz);
                g.FillPolygon(sagFirca, sagYuz);
                g.FillPolygon(ustFirca, ustYuz);

                g.DrawPolygon(kenar, solYuz);
                g.DrawPolygon(kenar, sagYuz);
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
                        PointF[] solPencere = new PointF[]
                        {
                            IzometrikNokta(gr1, cA, pz1, kokX, kokY),
                            IzometrikNokta(gr1, cB, pz1, kokX, kokY),
                            IzometrikNokta(gr1, cB, pz0, kokX, kokY),
                            IzometrikNokta(gr1, cA, pz0, kokX, kokY)
                        };
                        g.FillPolygon(pf, solPencere);

                        float rA = gr0 + (gr1 - gr0) * t0;
                        float rB = gr0 + (gr1 - gr0) * t1;
                        PointF[] sagPencere = new PointF[]
                        {
                            IzometrikNokta(rA, gc1, pz1, kokX, kokY),
                            IzometrikNokta(rB, gc1, pz1, kokX, kokY),
                            IzometrikNokta(rB, gc1, pz0, kokX, kokY),
                            IzometrikNokta(rA, gc1, pz0, kokX, kokY)
                        };
                        g.FillPolygon(pf, sagPencere);
                    }
                }
            }
        }

        private void SokakLambalariIsigiCiz(Graphics g, SehirMotoru motor, int n, float kokX, float kokY)
        {
            int alfa = (motor.MevcutGunZamani == GunZamani.Gece) ? 115 : 62;
            float rHalo = Math.Max(4f, 11f * Zoom);
            using (Brush halo = new SolidBrush(Color.FromArgb(alfa, 253, 224, 71)))
            using (Brush cekirdek = new SolidBrush(Color.FromArgb(220, 255, 250, 210)))
            {
                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++)
                    {
                        if (!motor.YolVarMi(r, c)) continue;
                        if ((r + c) % 2 != 0) continue;

                        float gr, gc;
                        DunyadanDonmusGride(r + 0.12f, c + 0.12f, out gr, out gc);
                        PointF p = IzometrikNokta(gr, gc, 6.5f, kokX, kokY);
                        g.FillEllipse(halo, p.X - rHalo, p.Y - rHalo * 0.65f, rHalo * 2f, rHalo * 1.3f);
                        g.FillEllipse(cekirdek, p.X - 2f * Zoom, p.Y - 2f * Zoom, 4f * Zoom, 4f * Zoom);
                    }
                }
            }
        }

        private void GeceAksamAtmosferiCiz(Graphics g, int w, int h, GunZamani gunZamani)
        {
            Color ortu = (gunZamani == GunZamani.Gece)
                ? Color.FromArgb(88, 10, 18, 42)
                : Color.FromArgb(46, 120, 58, 72);
            using (Brush b = new SolidBrush(ortu))
            {
                g.FillRectangle(b, 0, 0, w, h);
            }
        }

        private void HavaAtmosferiCiz(Graphics g, int w, int h, HavaDurumu hava)
        {
            if (hava == HavaDurumu.Yagmurlu || hava == HavaDurumu.Firtinali)
            {
                int kayma = (AnimasyonAdimi * 9) % 44;
                Color yagmurRenk = (hava == HavaDurumu.Firtinali)
                    ? Color.FromArgb(125, 224, 242, 254)
                    : Color.FromArgb(85, 224, 242, 254);

                using (Pen yp = new Pen(yagmurRenk, 1.4f))
                {
                    for (int x = 10; x < w + 40; x += 42)
                    {
                        for (int y = -40 + kayma; y < h; y += 44)
                        {
                            g.DrawLine(yp, x, y, x - 8, y + 16);
                        }
                    }
                }
            }
            else if (hava == HavaDurumu.Sisli)
            {
                using (Brush sis = new SolidBrush(Color.FromArgb(50, 241, 245, 249)))
                {
                    g.FillRectangle(sis, 0, 0, w, h);
                }
            }
        }

        private void HaritaHudKatmaniCiz(Graphics g, int w, int h, SehirMotoru motor, int seciliSatir, int seciliSutun)
        {
            RectSolDondur = new Rectangle(w - 116, 14, 44, 44);
            RectSagDondur = new Rectangle(w - 60, 14, 44, 44);

            using (Brush daireFirca = new SolidBrush(Color.FromArgb(170, 15, 39, 46)))
            using (Pen daireKenar = new Pen(Color.FromArgb(160, 255, 255, 255), 1.5f))
            using (Font okFont = new Font("Segoe UI", 16F, FontStyle.Bold))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;

                g.FillEllipse(daireFirca, RectSolDondur);
                g.DrawEllipse(daireKenar, RectSolDondur);
                g.DrawString("<", okFont, Brushes.White, RectSolDondur, sf);

                g.FillEllipse(daireFirca, RectSagDondur);
                g.DrawEllipse(daireKenar, RectSagDondur);
                g.DrawString(">", okFont, Brushes.White, RectSagDondur, sf);
            }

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

            int miniBoy = 140;
            RectMiniHarita = new Rectangle(14, h - miniBoy - 40, miniBoy + 20, miniBoy + 32);
            using (Brush miniArka = new SolidBrush(Color.FromArgb(210, 13, 33, 43)))
            using (Pen miniKenar = new Pen(Color.FromArgb(65, 148, 163, 184), 1.2f))
            using (Font baslikFont = new Font("Segoe UI", 7.5F, FontStyle.Bold))
            {
                g.FillRectangle(miniArka, RectMiniHarita);
                g.DrawRectangle(miniKenar, RectMiniHarita);
                g.DrawString("20x20 BÖLGE HARİTASI  " + (Rotasyon * 90) + "°",
                    baslikFont, Brushes.LightCyan, RectMiniHarita.X + 8, RectMiniHarita.Y + 5);

                int n = Sabitler.HARITA_SATIR;
                int kareBoy = miniBoy / n;
                int basX = RectMiniHarita.X + 10;
                int basY = RectMiniHarita.Y + 24;

                for (int gr = 0; gr < n; gr++)
                {
                    for (int gc = 0; gc < n; gc++)
                    {
                        int dr, dc;
                        DonmusGriddenDunyaya(gr, gc, out dr, out dc);
                        Yapi b = motor.HaritaHucresiGetir(dr, dc);
                        AraziTipi ar = motor.AraziTipiGetir(dr, dc);

                        Color kr = Color.FromArgb(132, 188, 96);
                        if (b != null)
                        {
                            kr = b.YanginVarMi ? Color.Red : (b.InsaatHalindeMi ? Color.Gold : b.TemaRengi);
                        }
                        else if (ar == AraziTipi.CiftSeritliYol)
                        {
                            kr = Color.FromArgb(52, 64, 78);
                        }
                        else if (ar == AraziTipi.TekSeritliYol)
                        {
                            kr = Color.FromArgb(115, 128, 144);
                        }
                        else if (ar == AraziTipi.YikilmisBinaTopragi)
                        {
                            kr = Color.FromArgb(146, 114, 82);
                        }

                        Rectangle hucre = new Rectangle(basX + gc * kareBoy, basY + gr * kareBoy, kareBoy - 1, kareBoy - 1);
                        using (Brush hb = new SolidBrush(kr))
                        {
                            g.FillRectangle(hb, hucre);
                        }

                        if (dr == seciliSatir && dc == seciliSutun)
                        {
                            g.DrawRectangle(Pens.Gold, hucre);
                        }
                    }
                }
            }

            using (Brush ipucuArka = new SolidBrush(Color.FromArgb(175, 15, 23, 42)))
            using (Font fIpucu = new Font("Segoe UI", 8F, FontStyle.Bold))
            {
                Rectangle ipucuKutu = new Rectangle(14, 12, 560, 26);
                g.FillRectangle(ipucuArka, ipucuKutu);
                g.DrawString(string.Format("Sol Tık Sürükle: Gezin | Yol Seçiliyken Sağ Tık Sürükle: Düz Yol Döşe | Sonraki Polis: {0} sn",
                    motor.SonrakiPolisDevriyeKalanSaniye),
                    fIpucu, Brushes.White, 22, 17);
            }
        }
    }
}
