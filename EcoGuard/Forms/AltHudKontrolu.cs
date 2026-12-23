using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EcoGuard.Engine;
using EcoGuard.Models;

namespace EcoGuard.Forms
{
    /// <summary>
    /// Minimalist tek satırlı modern alt HUD kontrolü.
    /// - Sol: 5'li kompakt kaynak barı ve (yalnızca nüfus eşiğine ulaşıldığında görünen) seviye atlama butonu.
    /// - Orta: Dairesel nokta şeklinde zaman hızı kontrolleri (||, 1x, 2x, 3x) ve inşa araçları (yol, konut, enerji, okul, park, sanayi, güvenlik, yık).
    /// - Sağ: Hava sıcaklığı, nüfus ve bütçe göstergeleri.
    /// Tamamen GDI+ ile DoubleBuffered çizilir.
    /// </summary>
    public class AltHudKontrolu : UserControl
    {
        private class HudButon
        {
            public string Id;
            public string Etiket;
            public string Aciklama;
            public Rectangle Alan;
            public Color VurguRenk;
            public bool KategoriMi;
        }

        private static readonly int[] SeviyeNufusEsikleri = new int[] { 0, 300, 750, 1500, 2800, 5000 };

        private SehirMotoru motor;
        private int oyunHizi = 1;
        private string zamanMetni;
        private bool otoSimAktif;
        private string aktifAracKodu;
        private string aktifKategoriId;
        private bool binaKartiAcik;
        private double sonButceFarki;
        private int sonNufusFarki;

        private readonly List<HudButon> butonlar = new List<HudButon>();
        private Rectangle rectHiz0;
        private Rectangle rectHiz1;
        private Rectangle rectHiz2;
        private Rectangle rectHiz3;
        private Rectangle rectSeviyeRozet;
        private Rectangle rectKaynakBarlari;
        private Rectangle rectHavaKapsul;
        private int ayiracNoktaX;
        private int sagBilgiSolX;

        private string hoverId;
        private readonly ToolTip toolTip = new ToolTip();
        private string sonTooltipMetin;

        public event Action<string> KategoriSecildi;
        public event Action<string> AracSecildi;
        public event Action<string> EylemTiklandi;

        public string AktifKategoriId
        {
            get { return aktifKategoriId; }
            set
            {
                if (aktifKategoriId != value)
                {
                    aktifKategoriId = value;
                    Invalidate();
                }
            }
        }

        public AltHudKontrolu()
        {
            this.DoubleBuffered = true;
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor,
                true);
            this.Height = 62;
            this.Dock = DockStyle.Bottom;
            this.BackColor = Color.Transparent;
            this.Cursor = Cursors.Default;

            toolTip.InitialDelay = 160;
            toolTip.ReshowDelay = 60;
            toolTip.AutoPopDelay = 5000;
            toolTip.ShowAlways = true;

            ButonlariHazirla();
        }

        public void DurumuGuncelle(SehirMotoru guncelMotor, bool otoSim, string aracKodu, bool kartAcik, double butceFarki, int nufusFarki)
        {
            DurumuGuncelle(guncelMotor, otoSim ? 1 : 0, null, aracKodu, kartAcik, butceFarki, nufusFarki);
        }

        public void DurumuGuncelle(SehirMotoru guncelMotor, int oyunHizi, string zamanMetni, string aracKodu, bool kartAcik, double butceFarki, int nufusFarki)
        {
            this.motor = guncelMotor;
            this.oyunHizi = Math.Max(0, Math.Min(3, oyunHizi));
            this.otoSimAktif = (this.oyunHizi > 0);
            this.zamanMetni = zamanMetni;
            this.aktifAracKodu = aracKodu;
            this.binaKartiAcik = kartAcik;
            this.sonButceFarki = butceFarki;
            this.sonNufusFarki = nufusFarki;
            Invalidate();
        }

        public Point KategoriMerkezEkranda(string kategoriId)
        {
            YerlesimiHesapla();
            for (int i = 0; i < butonlar.Count; i++)
            {
                if (butonlar[i].Id == kategoriId)
                {
                    Rectangle r = butonlar[i].Alan;
                    return new Point(r.X + r.Width / 2, 0);
                }
            }
            return new Point(Width / 2, 0);
        }

        private int SonrakiSeviyeNufusu()
        {
            if (motor == null || motor.SebekeSeviyesi >= 6) return int.MaxValue;
            int idx = Math.Max(1, Math.Min(SeviyeNufusEsikleri.Length - 1, motor.SebekeSeviyesi));
            return SeviyeNufusEsikleri[idx];
        }

        private bool SeviyeAtlamaHazirMi()
        {
            if (motor == null || motor.SebekeSeviyesi >= 6) return false;
            return motor.Nufus >= SonrakiSeviyeNufusu();
        }

        private void ButonlariHazirla()
        {
            butonlar.Clear();
            butonlar.Add(new HudButon { Id = "INCELE", Etiket = "Gezin / Seç", Aciklama = "İnceleme Modu: Haritada gezinin ve binaları seçin", VurguRenk = Color.FromArgb(226, 232, 240), KategoriMi = false });
            butonlar.Add(new HudButon { Id = "KAT_YOL", Etiket = "Yollar", Aciklama = "Yol Araçları: Tek Şeritli Yol ve Çift Şeritli Bulvar", VurguRenk = Color.FromArgb(148, 163, 184), KategoriMi = true });
            butonlar.Add(new HudButon { Id = "KAT_KONUT", Etiket = "Konutlar", Aciklama = "Konut Yapıları: Müstakil Ev, Eko Apartman, Gökdelen", VurguRenk = Color.FromArgb(56, 189, 248), KategoriMi = true });
            butonlar.Add(new HudButon { Id = "KAT_TICARET", Etiket = "Ticaret", Aciklama = "Ticaret Yapıları: Ticarethane ve İş Merkezi", VurguRenk = Color.FromArgb(45, 212, 191), KategoriMi = true });
            butonlar.Add(new HudButon { Id = "FABRIKA", Etiket = "Sanayi", Aciklama = "Sanayi Yapıları: Sanayi Atölyesi ve Büyük Fabrika", VurguRenk = Color.FromArgb(251, 146, 60), KategoriMi = true });
            butonlar.Add(new HudButon { Id = "KAT_ALTYAPI", Etiket = "Enerji & Ekoloji", Aciklama = "Altyapı: Şebeke, Boru, Su Pompası, Türbin ve Geri Dönüşüm", VurguRenk = Color.FromArgb(250, 204, 21), KategoriMi = true });
            butonlar.Add(new HudButon { Id = "OKUL", Etiket = "Okul & Sağlık (3×2)", Aciklama = "Sağlık ve Eğitim Merkezi İnşa Et (3×2 · 850 EcoTL)", VurguRenk = Color.FromArgb(96, 165, 250), KategoriMi = false });
            butonlar.Add(new HudButon { Id = "PARK", Etiket = "Park & Doğa (2×2)", Aciklama = "Sosyal Yaşam Parkı İnşa Et (2×2 · 450 EcoTL)", VurguRenk = Color.FromArgb(74, 222, 128), KategoriMi = false });
            butonlar.Add(new HudButon { Id = "KAT_PEYZAJ", Etiket = "Peyzaj", Aciklama = "Peyzaj & Süsleme: Ağaç, Çalı, Palmiye, Bank, Lamba, Hidrant", VurguRenk = Color.FromArgb(52, 211, 153), KategoriMi = true });
            butonlar.Add(new HudButon { Id = "KAT_GUVENLIK", Etiket = "Güvenlik", Aciklama = "Güvenlik & Acil: Polis, İtfaiye, Askeri ve Olay Testi", VurguRenk = Color.FromArgb(248, 113, 113), KategoriMi = true });
            butonlar.Add(new HudButon { Id = "SIL", Etiket = "Yık / Buldozer", Aciklama = "Yık / Kaldır Modu: Bina veya yolu sil (%100 iade)", VurguRenk = Color.FromArgb(239, 68, 68), KategoriMi = false });
        }

        private void YerlesimiHesapla()
        {
            int w = Math.Max(560, this.Width);
            int merkezY = Height / 2;

            // Sol: 5'li kompakt kaynak barı
            int barGen = (w < 840) ? 76 : ((w < 1040) ? 98 : 122);
            rectKaynakBarlari = new Rectangle(10, merkezY - 21, barGen, 42);

            // Seviye atlama butonu YALNIZCA belirli nüfus eşiğine ulaşıldığında görünür
            if (SeviyeAtlamaHazirMi())
            {
                int svGen = (w < 920) ? 70 : 86;
                rectSeviyeRozet = new Rectangle(rectKaynakBarlari.Right + 8, merkezY - 16, svGen, 32);
            }
            else
            {
                rectSeviyeRozet = Rectangle.Empty;
            }

            // Sağ: kompakt hava/nüfus/bütçe bölgesi genişliği
            int sagGen = (w < 780) ? 148 : ((w < 1040) ? 204 : 256);
            sagBilgiSolX = w - 10 - sagGen;

            int solSinir = (rectSeviyeRozet.IsEmpty ? rectKaynakBarlari.Right : rectSeviyeRozet.Right) + 10;
            int kullanilabilirW = Math.Max(260, sagBilgiSolX - solSinir - 10);

            // Orta: Nokta şeklinde zaman hızı (4 daire) + araçlar (9 daire)
            int hizSayi = 4;
            int aracSayi = butonlar.Count;

            int hizCap = 32;
            int aracCap = 38;
            int hizAra = 6;
            int aracAra = 8;
            int grupBosluk = 22;

            int toplamW = hizSayi * hizCap + (hizSayi - 1) * hizAra
                        + grupBosluk
                        + aracSayi * aracCap + (aracSayi - 1) * aracAra;

            if (toplamW > kullanilabilirW)
            {
                hizCap = 28;
                aracCap = 32;
                hizAra = 4;
                aracAra = 5;
                grupBosluk = 16;
                toplamW = hizSayi * hizCap + (hizSayi - 1) * hizAra
                        + grupBosluk
                        + aracSayi * aracCap + (aracSayi - 1) * aracAra;
            }
            if (toplamW > kullanilabilirW)
            {
                grupBosluk = 12;
                hizAra = 3;
                aracAra = 3;
                int kalan = Math.Max(260, kullanilabilirW - grupBosluk - (hizSayi - 1) * hizAra - (aracSayi - 1) * aracAra);
                int ortCap = Math.Max(22, kalan / (hizSayi + aracSayi));
                hizCap = Math.Min(28, ortCap);
                aracCap = Math.Min(32, ortCap);
                toplamW = hizSayi * hizCap + (hizSayi - 1) * hizAra
                        + grupBosluk
                        + aracSayi * aracCap + (aracSayi - 1) * aracAra;
            }

            // Ekranın gerçek ortasına hizala; sol/sağ sınırla çakışırsa içeri çek
            int basX = (w - toplamW) / 2;
            if (basX < solSinir) basX = solSinir;
            if (basX + toplamW > sagBilgiSolX - 10) basX = Math.Max(solSinir, sagBilgiSolX - 10 - toplamW);

            int x = basX;
            rectHiz0 = new Rectangle(x, merkezY - hizCap / 2, hizCap, hizCap); x += hizCap + hizAra;
            rectHiz1 = new Rectangle(x, merkezY - hizCap / 2, hizCap, hizCap); x += hizCap + hizAra;
            rectHiz2 = new Rectangle(x, merkezY - hizCap / 2, hizCap, hizCap); x += hizCap + hizAra;
            rectHiz3 = new Rectangle(x, merkezY - hizCap / 2, hizCap, hizCap); x += hizCap;

            ayiracNoktaX = x + grupBosluk / 2;
            x += grupBosluk;

            for (int i = 0; i < butonlar.Count; i++)
            {
                butonlar[i].Alan = new Rectangle(x, merkezY - aracCap / 2, aracCap, aracCap);
                x += aracCap + aracAra;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            YerlesimiHesapla();

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Arka plan şeridi yok — tüm butonlar doğrudan canlı haritanın üzerinde transparan yüzer

            // 1) Sol: 5'li kaynak barları
            KaynakBarlariniCiz(g);

            // 2) Seviye atlama butonu (sadece nüfus eşiğine ulaşınca görünür)
            if (!rectSeviyeRozet.IsEmpty)
            {
                SeviyeAtlamaRozetiniCiz(g);
            }

            // 3) Orta: Nokta şeklinde zaman kontrol butonları (||, >, >>, >>>)
            HizNoktasiCiz(g, rectHiz0, 0);
            HizNoktasiCiz(g, rectHiz1, 1);
            HizNoktasiCiz(g, rectHiz2, 2);
            HizNoktasiCiz(g, rectHiz3, 3);

            // İki nokta grubu arasında minik ayraç noktası
            using (SolidBrush sep = new SolidBrush(Color.FromArgb(72, 104, 128)))
            {
                g.FillEllipse(sep, ayiracNoktaX - 2, Height / 2 - 2, 4, 4);
            }

            // 4) Orta: Nokta şeklinde inşa araç butonları
            for (int i = 0; i < butonlar.Count; i++)
            {
                ButonNoktaCiz(g, butonlar[i]);
            }

            // 5) Sağ: Kompakt hava / nüfus / bütçe göstergeleri
            SagBilgiCiz(g);
        }

        private void KaynakBarlariniCiz(Graphics g)
        {
            // Hafif yarı saydam koyu cam zemin (açık arazi üstünde barların net okunması için)
            Rectangle kaynakZemin = new Rectangle(rectKaynakBarlari.X - 4, rectKaynakBarlari.Y - 2, rectKaynakBarlari.Width + 8, rectKaynakBarlari.Height + 4);
            YuvarlakDolguVeCerceve(g, kaynakZemin, 12, Color.FromArgb(115, 12, 22, 30), Color.FromArgb(75, 148, 163, 184), 1.0f);

            int ix = rectKaynakBarlari.X + 2;
            int iy = rectKaynakBarlari.Y + 3;

            using (SolidBrush b1 = new SolidBrush(Color.FromArgb(203, 213, 225)))
            using (SolidBrush b2 = new SolidBrush(Color.FromArgb(100, 116, 139)))
            using (SolidBrush b3 = new SolidBrush(Color.FromArgb(56, 189, 248)))
            using (SolidBrush b4 = new SolidBrush(Color.FromArgb(250, 204, 21)))
            {
                g.FillRectangle(b1, ix + 10, iy + 2, 10, 32);
                g.FillRectangle(b3, ix + 12, iy + 6, 2, 22);
                g.FillRectangle(b3, ix + 16, iy + 6, 2, 22);
                g.FillRectangle(b2, ix + 2, iy + 13, 10, 21);
                g.FillRectangle(b4, ix + 4, iy + 17, 2, 12);
            }

            int gunes = motor != null ? motor.GunesVerimiYuzde : 75;
            int elektrik = motor != null ? motor.ElektrikDolulukYuzde : 80;
            int su = motor != null ? motor.SuDolulukYuzde : 80;
            int guvenlik = motor != null ? (int)motor.GuvenlikPuani : 45;
            int temizlik = motor != null ? Math.Max(0, Math.Min(100, 100 - (int)motor.KarbonAyakIzi)) : 86;

            int[] degerler = new int[] { gunes, elektrik, su, guvenlik, temizlik };
            Color[] renkler = new Color[]
            {
                Color.FromArgb(163, 230, 53),
                (motor != null && motor.EnerjiDengesi < 0) ? Color.FromArgb(239, 68, 68) : Color.FromArgb(34, 197, 94),
                (motor != null && motor.SuDengesi < 0) ? Color.FromArgb(239, 68, 68) : Color.FromArgb(16, 185, 129),
                Color.FromArgb(56, 189, 248),
                Color.FromArgb(234, 179, 8)
            };

            int bx = rectKaynakBarlari.X + 30;
            int bw = Math.Max(40, rectKaynakBarlari.Width - 32);
            int bh = 5;

            for (int i = 0; i < 5; i++)
            {
                int by = rectKaynakBarlari.Y + 3 + i * 8;
                YuvarlakDolgu(g, new Rectangle(bx, by, bw, bh), 2, Color.FromArgb(130, 9, 16, 23));
                int oran = Math.Max(0, Math.Min(100, degerler[i]));
                int doluW = (int)(bw * (oran / 100.0));
                if (doluW >= 4)
                {
                    YuvarlakDolgu(g, new Rectangle(bx, by, doluW, bh), 2, renkler[i]);
                }
            }
        }

        private void SeviyeAtlamaRozetiniCiz(Graphics g)
        {
            bool hover = (hoverId == "SEVIYE_ROZET");
            Color dolgu = hover ? Color.FromArgb(20, 88, 64) : Color.FromArgb(14, 62, 46);
            Color kenar = hover ? Color.FromArgb(110, 231, 183) : Color.FromArgb(52, 211, 153);
            YuvarlakDolguVeCerceve(g, rectSeviyeRozet, 16, dolgu, kenar, hover ? 1.8f : 1.3f);

            int hedefSv = motor.SebekeSeviyesi + 1;
            string metin = "▲ Sv." + hedefSv;
            using (Font f = new Font("Segoe UI", 8.5F, FontStyle.Bold))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(209, 250, 229)))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(metin, f, sb, rectSeviyeRozet, sf);
            }
        }

        private void HizNoktasiCiz(Graphics g, Rectangle r, int hiz)
        {
            string id = "HIZ_" + hiz;
            bool aktif = (oyunHizi == hiz);
            bool hover = (hoverId == id);

            Color dolgu;
            Color kenar;
            Color icRenk = Color.FromArgb(245, 255, 255, 255);

            if (aktif)
            {
                if (hiz == 0)
                {
                    dolgu = Color.FromArgb(185, 180, 83, 9);
                    kenar = Color.FromArgb(235, 251, 191, 36);
                }
                else
                {
                    dolgu = Color.FromArgb(185, 15, 118, 110);
                    kenar = Color.FromArgb(235, 94, 234, 212);
                }
            }
            else if (hover)
            {
                dolgu = Color.FromArgb(155, 26, 44, 58);
                kenar = Color.FromArgb(200, 125, 211, 252);
            }
            else
            {
                dolgu = Color.FromArgb(115, 14, 24, 34);
                kenar = Color.FromArgb(120, 148, 163, 184);
                icRenk = Color.FromArgb(220, 226, 232, 240);
            }

            if (aktif || hover)
            {
                using (Pen halo = new Pen(Color.FromArgb(aktif ? 65 : 35, kenar), 2.8f))
                {
                    g.DrawEllipse(halo, r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2);
                }
            }

            using (SolidBrush sb = new SolidBrush(dolgu))
            using (Pen p = new Pen(kenar, aktif ? 1.9f : 1.2f))
            {
                g.FillEllipse(sb, r);
                g.DrawEllipse(p, r);
            }

            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            using (SolidBrush pb = new SolidBrush(icRenk))
            {
                if (hiz == 0)
                {
                    // || (Duraklat)
                    g.FillRectangle(pb, cx - 4f, cy - 4.8f, 2.7f, 9.6f);
                    g.FillRectangle(pb, cx + 1.3f, cy - 4.8f, 2.7f, 9.6f);
                }
                else
                {
                    // ▸ (1x), ▸▸ (2x), ▸▸▸ (3x)
                    float ucgenW = (hiz == 3) ? 4.3f : ((hiz == 2) ? 5.2f : 7.0f);
                    float ucgenH = (hiz == 3) ? 7.6f : ((hiz == 2) ? 8.6f : 10.0f);
                    float adim = (hiz == 3) ? 3.8f : 4.8f;
                    float toplamGen = (hiz - 1) * adim + ucgenW;
                    float basX = cx - toplamGen / 2f + (hiz == 1 ? 0.8f : 0f);

                    for (int i = 0; i < hiz; i++)
                    {
                        float tx = basX + i * adim;
                        PointF[] ucgen = new PointF[]
                        {
                            new PointF(tx, cy - ucgenH / 2f),
                            new PointF(tx, cy + ucgenH / 2f),
                            new PointF(tx + ucgenW, cy)
                        };
                        g.FillPolygon(pb, ucgen);
                    }
                }
            }
        }

        private bool ButonAktifMi(HudButon b)
        {
            if (b.Id == "INCELE") return string.IsNullOrEmpty(aktifAracKodu) && string.IsNullOrEmpty(aktifKategoriId);
            if (b.Id == aktifKategoriId) return true;
            if (b.Id == aktifAracKodu) return true;
            if (b.Id == "KAT_YOL" && (aktifAracKodu == "YOL_TEK" || aktifAracKodu == "YOL_CIFT")) return true;
            if (b.Id == "KAT_KONUT" && (aktifAracKodu == "EV" || aktifAracKodu == "APARTMAN" || aktifAracKodu == "GOKDELEN" || aktifAracKodu == "AVM" || (aktifAracKodu != null && (aktifAracKodu.StartsWith("EV_") || aktifAracKodu.StartsWith("APT_") || aktifAracKodu.StartsWith("KULE_"))))) return true;
            if (b.Id == "KAT_TICARET" && (aktifAracKodu == "TICARET" || aktifAracKodu == "IS_MERKEZI")) return true;
            if (b.Id == "FABRIKA" && (aktifAracKodu == "ATOLYE" || aktifAracKodu == "FABRIKA")) return true;
            if (b.Id == "KAT_ALTYAPI" && (aktifAracKodu == "DONUSUM" || aktifAracKodu == "TRAFO" || aktifAracKodu == "SU_POMPASI" || aktifAracKodu == "TURBIN" || aktifAracKodu == "BORU")) return true;
            if (b.Id == "KAT_PEYZAJ" && aktifAracKodu != null && aktifAracKodu.StartsWith("PEYZAJ_")) return true;
            if (b.Id == "KAT_GUVENLIK" && (aktifAracKodu == "POLIS" || aktifAracKodu == "ITFAIYE" || aktifAracKodu == "ASKERI")) return true;
            return false;
        }

        private void ButonNoktaCiz(Graphics g, HudButon b)
        {
            bool hover = (hoverId == b.Id);
            bool aktif = ButonAktifMi(b);
            Rectangle r = b.Alan;

            Color dolgu;
            Color kenar;
            float kalinlik = aktif ? 2.1f : 1.35f;

            if (b.Id == "SIL")
            {
                dolgu = aktif ? Color.FromArgb(190, 185, 28, 28) : (hover ? Color.FromArgb(165, 127, 29, 29) : Color.FromArgb(120, 62, 22, 28));
                kenar = aktif ? Color.FromArgb(245, 254, 226, 226) : (hover ? Color.FromArgb(235, 251, 191, 36) : Color.FromArgb(195, 248, 113, 113));
            }
            else if (aktif)
            {
                dolgu = Color.FromArgb(185, 22, 78, 94);
                kenar = Color.FromArgb(235, 94, 234, 212);
            }
            else if (hover)
            {
                dolgu = Color.FromArgb(155, 32, 54, 70);
                kenar = Color.FromArgb(205, 125, 211, 252);
            }
            else
            {
                dolgu = Color.FromArgb(115, 14, 24, 34);
                kenar = Color.FromArgb(125, 148, 163, 184);
            }

            // İnce dış halo (aktif butonlarda belirginlik için)
            if (aktif || hover)
            {
                using (Pen halo = new Pen(Color.FromArgb(aktif ? 70 : 40, kenar), 3.0f))
                {
                    g.DrawEllipse(halo, r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2);
                }
            }

            using (SolidBrush sb = new SolidBrush(dolgu))
            using (Pen p = new Pen(kenar, kalinlik))
            {
                g.FillEllipse(sb, r);
                g.DrawEllipse(p, r);
            }

            IkonCiz(g, b.Id, r, b.VurguRenk);

            if (b.KategoriMi)
            {
                int cx = r.X + r.Width / 2;
                int cy = r.Y + 4;
                Color okRenk = aktif ? Color.FromArgb(94, 234, 212) : Color.FromArgb(148, 163, 184);
                Point[] ucgen = new Point[]
                {
                    new Point(cx, cy - 2),
                    new Point(cx - 2, cy + 1),
                    new Point(cx + 2, cy + 1)
                };
                using (SolidBrush ob = new SolidBrush(okRenk))
                {
                    g.FillPolygon(ob, ucgen);
                }
            }
        }

        private void IkonCiz(Graphics g, string id, Rectangle r, Color vurgu)
        {
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2 + 1;

            float olcek = Math.Min(1.0f, Math.Min(r.Width, r.Height) / 38f);
            GraphicsState durum = null;
            if (olcek < 0.99f)
            {
                durum = g.Save();
                g.TranslateTransform(cx, cy);
                g.ScaleTransform(olcek, olcek);
                g.TranslateTransform(-cx, -cy);
            }

            try
            {
                if (id == "INCELE")
                {
                    Point[] ok = new Point[]
                    {
                        new Point(cx - 4, cy - 8),
                        new Point(cx - 4, cy + 6),
                        new Point(cx - 1, cy + 2),
                        new Point(cx + 3, cy + 7),
                        new Point(cx + 5, cy + 5),
                        new Point(cx + 2, cy + 1),
                        new Point(cx + 6, cy + 1)
                    };
                    g.FillPolygon(Brushes.White, ok);
                }
                else if (id == "KAT_YOL")
                {
                    Point[] yol = new Point[]
                    {
                        new Point(cx - 4, cy - 7),
                        new Point(cx + 4, cy - 7),
                        new Point(cx + 9, cy + 7),
                        new Point(cx - 9, cy + 7)
                    };
                    using (SolidBrush yb = new SolidBrush(Color.FromArgb(148, 163, 184)))
                    using (Pen serit = new Pen(Color.FromArgb(250, 204, 21), 1.6f) { DashStyle = DashStyle.Dash })
                    {
                        g.FillPolygon(yb, yol);
                        g.DrawLine(serit, cx, cy - 5, cx, cy + 6);
                    }
                }
                else if (id == "KAT_KONUT")
                {
                    Point[] cati = new Point[]
                    {
                        new Point(cx, cy - 8),
                        new Point(cx + 9, cy - 1),
                        new Point(cx - 9, cy - 1)
                    };
                    using (SolidBrush cb = new SolidBrush(Color.FromArgb(56, 189, 248)))
                    using (SolidBrush gb = new SolidBrush(Color.FromArgb(226, 232, 240)))
                    using (SolidBrush kb = new SolidBrush(Color.FromArgb(30, 64, 175)))
                    {
                        g.FillPolygon(cb, cati);
                        g.FillRectangle(gb, cx - 6, cy - 1, 12, 8);
                        g.FillRectangle(kb, cx - 2, cy + 3, 4, 4);
                    }
                }
                else if (id == "KAT_TICARET")
                {
                    // Mağaza / dükkan ikonu (çizgili tente + cam vitrin)
                    using (SolidBrush govde = new SolidBrush(Color.FromArgb(226, 232, 240)))
                    using (SolidBrush cam = new SolidBrush(Color.FromArgb(56, 189, 248)))
                    using (SolidBrush tente1 = new SolidBrush(Color.FromArgb(20, 184, 166)))
                    using (SolidBrush tente2 = new SolidBrush(Color.FromArgb(248, 250, 252)))
                    using (SolidBrush kapi = new SolidBrush(Color.FromArgb(15, 118, 110)))
                    {
                        g.FillRectangle(govde, cx - 6, cy - 2, 12, 9);
                        g.FillRectangle(cam, cx - 4, cy + 1, 5, 4);
                        g.FillRectangle(kapi, cx + 2, cy + 1, 3, 6);
                        g.FillRectangle(tente1, cx - 8, cy - 6, 4, 4);
                        g.FillRectangle(tente2, cx - 4, cy - 6, 4, 4);
                        g.FillRectangle(tente1, cx, cy - 6, 4, 4);
                        g.FillRectangle(tente2, cx + 4, cy - 6, 4, 4);
                    }
                }
                else if (id == "KAT_ALTYAPI")
                {
                    Point[] simsek = new Point[]
                    {
                        new Point(cx + 2, cy - 8),
                        new Point(cx - 5, cy + 1),
                        new Point(cx - 1, cy + 1),
                        new Point(cx - 3, cy + 8),
                        new Point(cx + 5, cy - 1),
                        new Point(cx + 1, cy - 1)
                    };
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(250, 204, 21)))
                    {
                        g.FillPolygon(sb, simsek);
                    }
                }
                else if (id == "KAT_PEYZAJ")
                {
                    using (SolidBrush gv = new SolidBrush(Color.FromArgb(120, 82, 52)))
                    using (SolidBrush yp = new SolidBrush(Color.FromArgb(52, 211, 153)))
                    {
                        g.FillRectangle(gv, cx - 2, cy + 1, 4, 8);
                        g.FillEllipse(yp, cx - 8, cy - 9, 16, 12);
                    }
                }
                else if (id == "OKUL")
                {
                    Point[] kep = new Point[]
                    {
                        new Point(cx, cy - 7),
                        new Point(cx + 9, cy - 2),
                        new Point(cx, cy + 3),
                        new Point(cx - 9, cy - 2)
                    };
                    using (SolidBrush b1 = new SolidBrush(Color.FromArgb(147, 197, 253)))
                    using (SolidBrush b2 = new SolidBrush(Color.FromArgb(59, 130, 246)))
                    {
                        g.FillPolygon(b1, kep);
                        g.FillRectangle(b2, cx - 4, cy + 2, 8, 5);
                    }
                }
                else if (id == "PARK")
                {
                    using (SolidBrush govde = new SolidBrush(Color.FromArgb(146, 64, 14)))
                    using (SolidBrush yaprak1 = new SolidBrush(Color.FromArgb(34, 197, 94)))
                    using (SolidBrush yaprak2 = new SolidBrush(Color.FromArgb(74, 222, 128)))
                    {
                        g.FillRectangle(govde, cx - 2, cy + 2, 4, 6);
                        g.FillEllipse(yaprak1, cx - 7, cy - 7, 14, 12);
                        g.FillEllipse(yaprak2, cx - 4, cy - 9, 8, 8);
                    }
                }
                else if (id == "FABRIKA")
                {
                    using (SolidBrush f1 = new SolidBrush(Color.FromArgb(251, 146, 60)))
                    using (SolidBrush f2 = new SolidBrush(Color.FromArgb(234, 88, 12)))
                    using (SolidBrush f3 = new SolidBrush(Color.FromArgb(254, 215, 170)))
                    {
                        g.FillRectangle(f1, cx - 7, cy - 1, 14, 8);
                        g.FillRectangle(f2, cx - 5, cy - 7, 3, 7);
                        g.FillRectangle(f2, cx + 1, cy - 5, 3, 5);
                        g.FillRectangle(f3, cx - 4, cy + 2, 2, 2);
                        g.FillRectangle(f3, cx + 2, cy + 2, 2, 2);
                    }
                }
                else if (id == "KAT_GUVENLIK")
                {
                    Point[] kalkan = new Point[]
                    {
                        new Point(cx, cy - 8),
                        new Point(cx + 7, cy - 4),
                        new Point(cx + 5, cy + 4),
                        new Point(cx, cy + 8),
                        new Point(cx - 5, cy + 4),
                        new Point(cx - 7, cy - 4)
                    };
                    using (SolidBrush k1 = new SolidBrush(Color.FromArgb(239, 68, 68)))
                    using (SolidBrush k2 = new SolidBrush(Color.FromArgb(254, 240, 138)))
                    {
                        g.FillPolygon(k1, kalkan);
                        g.FillEllipse(k2, cx - 2, cy - 2, 5, 5);
                    }
                }
                else if (id == "SIL")
                {
                    using (Pen bp = new Pen(Color.FromArgb(254, 226, 226), 1.6f))
                    using (SolidBrush kb = new SolidBrush(Color.FromArgb(239, 68, 68)))
                    using (SolidBrush amber = new SolidBrush(Color.FromArgb(251, 191, 36)))
                    {
                        g.FillRectangle(kb, cx - 5, cy - 2, 10, 8);
                        g.DrawRectangle(bp, cx - 5, cy - 2, 10, 8);
                        g.FillRectangle(amber, cx - 7, cy - 6, 14, 3);
                        g.DrawLine(bp, cx - 2, cy - 8, cx + 2, cy - 8);
                    }
                }
            }
            finally
            {
                if (durum != null) g.Restore(durum);
            }
        }

        private void SagBilgiCiz(Graphics g)
        {
            int y = (Height - 28) / 2;
            int h = 28;
            int gap = 5;
            int toplamW = Math.Max(120, Width - 10 - sagBilgiSolX);

            bool havaGoster = (Width >= 780);
            int wHava = havaGoster ? (int)(toplamW * 0.28) : 0;
            int wNufus = havaGoster ? (int)(toplamW * 0.30) : (int)(toplamW * 0.44);
            int wButce = toplamW - wHava - wNufus - (havaGoster ? gap * 2 : gap);
            int x = sagBilgiSolX;

            // Hava sıcaklığı
            if (havaGoster)
            {
                rectHavaKapsul = new Rectangle(x, y, wHava, h);
                YuvarlakDolguVeCerceve(g, rectHavaKapsul, 14, Color.FromArgb(120, 12, 22, 30), Color.FromArgb(90, 148, 163, 184), 1.0f);
                HavaDurumu hava = motor != null ? motor.MevcutHava : HavaDurumu.Gunesli;
                HavaIkonuCiz(g, rectHavaKapsul.X + 14, rectHavaKapsul.Y + h / 2, hava);
                string sicaklik = motor != null ? string.Format("{0}°C", motor.SicaklikC) : "15°C";
                KapsulMetinCiz(g, new Rectangle(rectHavaKapsul.X + 24, y, Math.Max(18, wHava - 28), h), sicaklik, Color.FromArgb(226, 232, 240), false);
                x += wHava + gap;
            }
            else
            {
                rectHavaKapsul = Rectangle.Empty;
            }

            // Nüfus
            Rectangle pNufus = new Rectangle(x, y, wNufus, h);
            YuvarlakDolguVeCerceve(g, pNufus, 14, Color.FromArgb(120, 12, 22, 30), Color.FromArgb(90, 148, 163, 184), 1.0f);
            using (SolidBrush ib = new SolidBrush(Color.FromArgb(203, 213, 225)))
            {
                int ix = pNufus.X + 14;
                int iy = pNufus.Y + h / 2;
                g.FillEllipse(ib, ix - 3, iy - 5, 5.5f, 5.5f);
                g.FillPie(ib, ix - 5.5f, iy + 0.5f, 11, 10, 180, 180);
            }
            int nufus = motor != null ? motor.Nufus : 0;
            KapsulMetinCiz(g, new Rectangle(pNufus.X + 22, y, Math.Max(18, wNufus - 28), h), string.Format("{0:N0}", nufus), Color.White, true);
            x += wNufus + gap;

            // Bütçe
            Rectangle pButce = new Rectangle(x, y, wButce, h);
            YuvarlakDolguVeCerceve(g, pButce, 14, Color.FromArgb(120, 12, 22, 30), Color.FromArgb(90, 148, 163, 184), 1.0f);
            using (SolidBrush coinB = new SolidBrush(Color.FromArgb(250, 204, 21)))
            using (Font cf = new Font("Segoe UI", 7F, FontStyle.Bold))
            using (StringFormat sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                Rectangle coinRect = new Rectangle(pButce.X + 7, pButce.Y + (h - 15) / 2, 15, 15);
                g.FillEllipse(coinB, coinRect);
                g.DrawString("₺", cf, Brushes.Black, coinRect, sfC);
            }
            double butce = motor != null ? motor.Butce : 8500;
            KapsulMetinCiz(g, new Rectangle(pButce.X + 24, y, Math.Max(18, wButce - 30), h), string.Format("{0:N0}", butce), Color.FromArgb(250, 204, 21), true);
        }

        private void HavaIkonuCiz(Graphics g, int sx, int sy, HavaDurumu hava)
        {
            if (hava == HavaDurumu.Gunesli)
            {
                using (SolidBrush sunB = new SolidBrush(Color.FromArgb(250, 204, 21)))
                using (Pen sunP = new Pen(Color.FromArgb(250, 204, 21), 1.2f))
                {
                    g.FillEllipse(sunB, sx - 3.5f, sy - 3.5f, 7, 7);
                    g.DrawLine(sunP, sx, sy - 6.5f, sx, sy - 4.5f);
                    g.DrawLine(sunP, sx, sy + 4.5f, sx, sy + 6.5f);
                    g.DrawLine(sunP, sx - 6.5f, sy, sx - 4.5f, sy);
                    g.DrawLine(sunP, sx + 4.5f, sy, sx + 6.5f, sy);
                }
            }
            else if (hava == HavaDurumu.Yagmurlu || hava == HavaDurumu.Firtinali)
            {
                using (SolidBrush cb = new SolidBrush(Color.FromArgb(203, 213, 225)))
                using (Pen rainP = new Pen(Color.FromArgb(56, 189, 248), 1.2f))
                {
                    g.FillEllipse(cb, sx - 5, sy - 4, 6, 5);
                    g.FillEllipse(cb, sx - 2, sy - 5, 7, 6);
                    g.DrawLine(rainP, sx - 2, sy + 3, sx - 3, sy + 6);
                    g.DrawLine(rainP, sx + 2, sy + 3, sx + 1, sy + 6);
                }
            }
            else if (hava == HavaDurumu.Karli)
            {
                using (Pen kp = new Pen(Color.FromArgb(224, 242, 254), 1.3f))
                {
                    g.DrawLine(kp, sx, sy - 6, sx, sy + 6);
                    g.DrawLine(kp, sx - 5, sy - 2, sx + 5, sy + 2);
                    g.DrawLine(kp, sx - 5, sy + 2, sx + 5, sy - 2);
                }
            }
            else if (hava == HavaDurumu.Ruzgarli)
            {
                using (Pen wp = new Pen(Color.FromArgb(125, 211, 252), 1.4f))
                {
                    g.DrawLine(wp, sx - 5, sy - 2, sx + 4, sy - 2);
                    g.DrawLine(wp, sx - 6, sy + 1, sx + 5, sy + 1);
                }
            }
            else
            {
                using (SolidBrush fb = new SolidBrush(Color.FromArgb(203, 213, 225)))
                {
                    g.FillEllipse(fb, sx - 5, sy - 3, 6, 5);
                    g.FillEllipse(fb, sx - 1, sy - 4, 6, 5);
                }
            }
        }

        private string MevsimTurkce(Mevsim mevsim)
        {
            switch (mevsim)
            {
                case Mevsim.Ilkbahar: return "İlkbahar";
                case Mevsim.Yaz: return "Yaz";
                case Mevsim.Sonbahar: return "Sonbahar";
                case Mevsim.Kis: return "Kış";
                default: return mevsim.ToString();
            }
        }

        private string HavaTurkce(HavaDurumu hava)
        {
            switch (hava)
            {
                case HavaDurumu.Gunesli: return "Güneşli";
                case HavaDurumu.Ruzgarli: return "Rüzgarlı";
                case HavaDurumu.Yagmurlu: return "Yağmurlu";
                case HavaDurumu.Sisli: return "Sisli";
                case HavaDurumu.Firtinali: return "Fırtınalı";
                case HavaDurumu.Karli: return "Karlı";
                default: return hava.ToString();
            }
        }

        private void KapsulMetinCiz(Graphics g, Rectangle r, string metin, Color renk, bool kalin)
        {
            using (Font f = new Font("Segoe UI", 8.2F, kalin ? FontStyle.Bold : FontStyle.Regular))
            using (SolidBrush sb = new SolidBrush(renk))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(metin, f, sb, r, sf);
            }
        }

        private void YuvarlakDolgu(Graphics g, Rectangle r, int yaricap, Color renk)
        {
            using (GraphicsPath path = YuvarlakYol(r, yaricap))
            using (SolidBrush sb = new SolidBrush(renk))
            {
                g.FillPath(sb, path);
            }
        }

        private void YuvarlakDolguVeCerceve(Graphics g, Rectangle r, int yaricap, Color dolgu, Color kenar, float kalinlik)
        {
            using (GraphicsPath path = YuvarlakYol(r, yaricap))
            using (SolidBrush sb = new SolidBrush(dolgu))
            using (Pen p = new Pen(kenar, kalinlik))
            {
                g.FillPath(sb, path);
                g.DrawPath(p, path);
            }
        }

        private GraphicsPath YuvarlakYol(Rectangle r, int yaricap)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
            if (d <= 0)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            YerlesimiHesapla();
            string yeniHover = null;
            string yeniTip = null;

            if (rectHiz0.Contains(e.Location))
            {
                yeniHover = "HIZ_0";
                yeniTip = "Duraklat (0x)";
            }
            else if (rectHiz1.Contains(e.Location))
            {
                yeniHover = "HIZ_1";
                yeniTip = "Normal Hız (1x)";
            }
            else if (rectHiz2.Contains(e.Location))
            {
                yeniHover = "HIZ_2";
                yeniTip = "Hızlı Akış (2x)";
            }
            else if (rectHiz3.Contains(e.Location))
            {
                yeniHover = "HIZ_3";
                yeniTip = "Çok Hızlı Akış (3x)";
            }
            else if (!rectSeviyeRozet.IsEmpty && rectSeviyeRozet.Contains(e.Location))
            {
                yeniHover = "SEVIYE_ROZET";
                yeniTip = string.Format("Seviye Atla: Şebeke Sv.{0} -> Sv.{1} ({2:F0} EcoTL)",
                    motor.SebekeSeviyesi, motor.SebekeSeviyesi + 1, motor.SebekeYukseltmeMaliyetiHesapla());
            }
            else if (rectKaynakBarlari.Contains(e.Location) && motor != null)
            {
                yeniHover = "KAYNAKLAR";
                yeniTip = string.Format("Güneş: %{0} | Elektrik: %{1} ({2:+0;-0;0}kW) | Su: %{3} ({4:+0;-0;0}m³) | Güvenlik: %{5:F0} | Karbon: {6:F0}/100",
                    motor.GunesVerimiYuzde, motor.ElektrikDolulukYuzde, motor.EnerjiDengesi,
                    motor.SuDolulukYuzde, motor.SuDengesi, motor.GuvenlikPuani, motor.KarbonAyakIzi);
            }
            else if (rectHavaKapsul.Contains(e.Location) && motor != null)
            {
                yeniHover = "HAVA";
                yeniTip = string.Format("{0} · {1} · {2}°C",
                    MevsimTurkce(motor.MevcutMevsim), HavaTurkce(motor.MevcutHava), motor.SicaklikC);
            }
            else
            {
                for (int i = 0; i < butonlar.Count; i++)
                {
                    if (butonlar[i].Alan.Contains(e.Location))
                    {
                        yeniHover = butonlar[i].Id;
                        yeniTip = butonlar[i].Etiket + " — " + butonlar[i].Aciklama;
                        break;
                    }
                }
            }

            this.Cursor = (yeniHover != null && yeniHover != "KAYNAKLAR" && yeniHover != "HAVA") ? Cursors.Hand : Cursors.Default;

            if (yeniHover != hoverId)
            {
                hoverId = yeniHover;
                Invalidate();
            }

            if (yeniTip != sonTooltipMetin)
            {
                sonTooltipMetin = yeniTip;
                toolTip.SetToolTip(this, yeniTip ?? "");
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverId != null)
            {
                hoverId = null;
                this.Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            YerlesimiHesapla();

            if (rectHiz0.Contains(e.Location)) { EylemTiklandi?.Invoke("HIZ_0"); return; }
            if (rectHiz1.Contains(e.Location)) { EylemTiklandi?.Invoke("HIZ_1"); return; }
            if (rectHiz2.Contains(e.Location)) { EylemTiklandi?.Invoke("HIZ_2"); return; }
            if (rectHiz3.Contains(e.Location)) { EylemTiklandi?.Invoke("HIZ_3"); return; }
            if (!rectSeviyeRozet.IsEmpty && rectSeviyeRozet.Contains(e.Location))
            {
                EylemTiklandi?.Invoke("SEBEKE_YUKSELT");
                return;
            }

            for (int i = 0; i < butonlar.Count; i++)
            {
                HudButon b = butonlar[i];
                if (b.Alan.Contains(e.Location))
                {
                    if (b.KategoriMi)
                    {
                        aktifKategoriId = (aktifKategoriId == b.Id) ? null : b.Id;
                        Invalidate();
                        KategoriSecildi?.Invoke(aktifKategoriId);
                    }
                    else
                    {
                        aktifKategoriId = null;
                        Invalidate();
                        AracSecildi?.Invoke(b.Id);
                    }
                    return;
                }
            }
        }
    }
}
