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
    /// Cities: Skylines II esintili 2 katmanlı modern alt HUD kontrolü.
    /// - Üst satır: 5'li kaynak/durum barları, Eko-Not rozeti, kategori/araç ikonları, belirgin Yık butonu ve modül kısayolları.
    /// - Alt satır: Zaman kontrolü, mevsim/hava, şehir adı, nüfus, bütçe ve 5'li mutluluk yüz göstergesi.
    /// Tamamen GDI+ ile DoubleBuffered çizilir; dar pencerelerde bile hiçbir eleman üst üste binmez.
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
            public bool Dairesel;
            public bool KategoriMi;
        }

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
        private Rectangle rectHizKapsulu;
        private Rectangle rectHiz0;
        private Rectangle rectHiz1;
        private Rectangle rectHiz2;
        private Rectangle rectHiz3;
        private Rectangle rectSeviyeRozet;
        private Rectangle rectKaynakBarlari;
        private Rectangle rectTarihKapsul;
        private Rectangle rectHavaKapsul;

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
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            this.Height = 98;
            this.Dock = DockStyle.Bottom;
            this.BackColor = Color.FromArgb(18, 30, 39);
            this.Cursor = Cursors.Default;

            toolTip.InitialDelay = 200;
            toolTip.ReshowDelay = 80;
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

        private void ButonlariHazirla()
        {
            butonlar.Clear();

            // Sol-orta: İnşa ve araç kategorileri
            butonlar.Add(new HudButon { Id = "INCELE", Etiket = "Gezin / Seç", Aciklama = "İnceleme Modu: Haritada gezinin ve binaları seçin", VurguRenk = Color.FromArgb(226, 232, 240), KategoriMi = false });
            butonlar.Add(new HudButon { Id = "KAT_YOL", Etiket = "Yollar", Aciklama = "Yol Araçları: Tek Şeritli Yol ve Çift Şeritli Bulvar", VurguRenk = Color.FromArgb(148, 163, 184), KategoriMi = true });
            butonlar.Add(new HudButon { Id = "KAT_KONUT", Etiket = "Konutlar", Aciklama = "Konut Yapıları: Müstakil Ev, Eko Apartman, Gökdelen", VurguRenk = Color.FromArgb(56, 189, 248), KategoriMi = true });
            butonlar.Add(new HudButon { Id = "KAT_ALTYAPI", Etiket = "Enerji & Ekoloji", Aciklama = "Altyapı: Şebeke Güçlendir ve Geri Dönüşüm Merkezi", VurguRenk = Color.FromArgb(250, 204, 21), KategoriMi = true });
            butonlar.Add(new HudButon { Id = "OKUL", Etiket = "Okul & Sağlık (3×2)", Aciklama = "Sağlık ve Eğitim Merkezi İnşa Et (3×2 · 850 EcoTL)", VurguRenk = Color.FromArgb(96, 165, 250), KategoriMi = false });
            butonlar.Add(new HudButon { Id = "PARK", Etiket = "Park & Doğa (2×2)", Aciklama = "Sosyal Yaşam Parkı İnşa Et (2×2 · 450 EcoTL)", VurguRenk = Color.FromArgb(74, 222, 128), KategoriMi = false });
            butonlar.Add(new HudButon { Id = "KAT_PEYZAJ", Etiket = "Peyzaj", Aciklama = "Peyzaj & Süsleme: Ağaç, Çalı, Palmiye, Bank, Lamba, Hidrant", VurguRenk = Color.FromArgb(52, 211, 153), KategoriMi = true });
            butonlar.Add(new HudButon { Id = "FABRIKA", Etiket = "Sanayi (3×3)", Aciklama = "Üretim Fabrikası İnşa Et (3×3 · 1100 EcoTL)", VurguRenk = Color.FromArgb(251, 146, 60), KategoriMi = false });
            butonlar.Add(new HudButon { Id = "KAT_GUVENLIK", Etiket = "Güvenlik", Aciklama = "Güvenlik & Acil: Polis, İtfaiye, Askeri ve Olay Testi", VurguRenk = Color.FromArgb(248, 113, 113), KategoriMi = true });
            butonlar.Add(new HudButon { Id = "SIL", Etiket = "Yık / Buldozer", Aciklama = "Yık / Kaldır Modu: Bina veya yolu sil (%100 iade)", VurguRenk = Color.FromArgb(239, 68, 68), KategoriMi = false });

            // Sağ: Dairesel modül ve yardımcı araç butonları
            butonlar.Add(new HudButon { Id = "EKONOMI", Etiket = "Ekonomi & Filo", Aciklama = "Ekonomi, Bütçe ve Taşıt Filosu Ekranı", VurguRenk = Color.FromArgb(34, 197, 94), Dairesel = true });
            butonlar.Add(new HudButon { Id = "ODEME", Etiket = "Sanal 3D Ödeme", Aciklama = "Fatura & Sanal 3D Ödeme Merkezi", VurguRenk = Color.FromArgb(56, 189, 248), Dairesel = true });
            butonlar.Add(new HudButon { Id = "ANALIZ", Etiket = "Sorgu & Analiz", Aciklama = "Şehir Grafikleri ve Sorgu Merkezi", VurguRenk = Color.FromArgb(250, 204, 21), Dairesel = true });
            butonlar.Add(new HudButon { Id = "YOLHARITASI", Etiket = "Ekip Yol Haritası", Aciklama = "Ekip Yol Haritası ve Proje Özeti", VurguRenk = Color.FromArgb(167, 139, 250), Dairesel = true });
            butonlar.Add(new HudButon { Id = "GUNZAMANI", Etiket = "Gündüz / Gece", Aciklama = "Günün Zamanını Değiştir (Gündüz / Akşam / Gece)", VurguRenk = Color.FromArgb(253, 224, 71), Dairesel = true });
            butonlar.Add(new HudButon { Id = "KAYDET", Etiket = "Kaydet", Aciklama = "Şehri Dosyaya Kaydet (.egsave)", VurguRenk = Color.FromArgb(45, 212, 191), Dairesel = true });
            butonlar.Add(new HudButon { Id = "YUKLE", Etiket = "Yükle", Aciklama = "Kayıtlı Şehir Yükle (.egsave)", VurguRenk = Color.FromArgb(148, 163, 184), Dairesel = true });
            butonlar.Add(new HudButon { Id = "SAGPANEL", Etiket = "Bina Denetçisi", Aciklama = "Seçili Bina Kontrol Kartını Aç / Kapat", VurguRenk = Color.FromArgb(94, 234, 212), Dairesel = true });
        }

        private void YerlesimiHesapla()
        {
            int w = Math.Max(820, this.Width);
            int ustSatirMerkezY = 28;

            // Sol kaynak barları ve seviye rozeti
            int barGen = (w < 1050) ? 124 : ((w < 1200) ? 140 : 152);
            int rozetGen = (w < 1050) ? 152 : ((w < 1200) ? 172 : 186);
            rectKaynakBarlari = new Rectangle(12, 6, barGen, 44);
            rectSeviyeRozet = new Rectangle(rectKaynakBarlari.Right + 10, 9, rozetGen, 38);

            // Buton sayılarını bul
            int daireselSayi = 0;
            int anaSayi = 0;
            for (int i = 0; i < butonlar.Count; i++)
            {
                if (butonlar[i].Dairesel) daireselSayi++;
                else anaSayi++;
            }

            // Kullanılabilir toplam alan (orta + sağ)
            int ortaSolSinir = rectSeviyeRozet.Right + 14;
            int sagKenar = w - 12;
            int netAlan = Math.Max(420, sagKenar - ortaSolSinir);

            int btnBoy = 40;
            int daireselBoy = 36;
            int anaAralik = 7;
            int daireAralik = 6;
            int grupBosluk = 22;

            // Sığmıyorsa kademeli ve orantılı küçült — ÇAKIŞMA İMKANSIZ
            int gerekliW = anaSayi * btnBoy + (anaSayi - 1) * anaAralik
                         + grupBosluk
                         + daireselSayi * daireselBoy + (daireselSayi - 1) * daireAralik;

            if (gerekliW > netAlan)
            {
                btnBoy = 36;
                daireselBoy = 32;
                anaAralik = 4;
                daireAralik = 4;
                grupBosluk = 14;
                gerekliW = anaSayi * btnBoy + (anaSayi - 1) * anaAralik
                         + grupBosluk
                         + daireselSayi * daireselBoy + (daireselSayi - 1) * daireAralik;
            }
            if (gerekliW > netAlan)
            {
                grupBosluk = 10;
                int hedefButonAlani = Math.Max(360, netAlan - grupBosluk);
                int mevcutButonAlani = Math.Max(1, gerekliW - 14);
                float olcek = (float)hedefButonAlani / mevcutButonAlani;
                btnBoy = Math.Max(26, (int)Math.Floor(btnBoy * olcek));
                daireselBoy = Math.Max(24, (int)Math.Floor(daireselBoy * olcek));
                anaAralik = Math.Max(2, (int)Math.Floor(anaAralik * olcek));
                daireAralik = Math.Max(2, (int)Math.Floor(daireAralik * olcek));
            }

            int daireToplamW = daireselSayi * daireselBoy + (daireselSayi - 1) * daireAralik;
            int sagBaslangicX = sagKenar - daireToplamW;
            int ortaSagSinir = sagBaslangicX - grupBosluk;

            // Sağ grup: dairesel modül ve yardımcı araç butonları
            int dx = sagBaslangicX;
            for (int i = 0; i < butonlar.Count; i++)
            {
                if (butonlar[i].Dairesel)
                {
                    butonlar[i].Alan = new Rectangle(dx, ustSatirMerkezY - daireselBoy / 2, daireselBoy, daireselBoy);
                    dx += daireselBoy + daireAralik;
                }
            }

            // Orta grup: kesinlikle [ortaSolSinir, ortaSagSinir] içine sığdır
            int ortaKullanilabilir = Math.Max(anaSayi * 22, ortaSagSinir - ortaSolSinir);
            int anaToplamW = anaSayi * btnBoy + (anaSayi - 1) * anaAralik;
            if (anaToplamW > ortaKullanilabilir)
            {
                anaAralik = 2;
                btnBoy = Math.Max(22, (ortaKullanilabilir - (anaSayi - 1) * anaAralik) / anaSayi);
                anaToplamW = anaSayi * btnBoy + (anaSayi - 1) * anaAralik;
            }
            int ax = ortaSolSinir + Math.Max(0, (ortaKullanilabilir - anaToplamW) / 2);

            for (int i = 0; i < butonlar.Count; i++)
            {
                if (!butonlar[i].Dairesel)
                {
                    butonlar[i].Alan = new Rectangle(ax, ustSatirMerkezY - btnBoy / 2, btnBoy, btnBoy);
                    ax += btnBoy + anaAralik;
                }
            }

            // Alt satır: gerçek zamanlı hız butonları (⏸, 1x, 2x, 3x)
            int altY = 60;
            int altH = 30;
            int hb = (w < 1050) ? 28 : 32;
            int ha = (w < 1050) ? 2 : 3;
            int pad = 3;
            int kapsulW = 4 * hb + 3 * ha + pad * 2;
            rectHizKapsulu = new Rectangle(12, altY, kapsulW, altH);

            int hx = rectHizKapsulu.X + pad;
            int hy = altY + pad;
            int hh = altH - pad * 2;
            rectHiz0 = new Rectangle(hx, hy, hb, hh); hx += hb + ha;
            rectHiz1 = new Rectangle(hx, hy, hb, hh); hx += hb + ha;
            rectHiz2 = new Rectangle(hx, hy, hb, hh); hx += hb + ha;
            rectHiz3 = new Rectangle(hx, hy, hb, hh);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            YerlesimiHesapla();

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // 1) 2 Katmanlı Arka Plan
            Rectangle ustBant = new Rectangle(0, 0, Width, 56);
            Rectangle altBant = new Rectangle(0, 56, Width, Height - 56);

            using (LinearGradientBrush ustFirca = new LinearGradientBrush(ustBant, Color.FromArgb(26, 43, 55), Color.FromArgb(19, 32, 42), LinearGradientMode.Vertical))
            using (SolidBrush altFirca = new SolidBrush(Color.FromArgb(13, 22, 30)))
            using (Pen ustParlama = new Pen(Color.FromArgb(62, 92, 112), 1.5f))
            using (Pen ortaCizgi = new Pen(Color.FromArgb(35, 55, 70), 1f))
            {
                g.FillRectangle(ustFirca, ustBant);
                g.FillRectangle(altFirca, altBant);
                g.DrawLine(ustParlama, 0, 0, Width, 0);
                g.DrawLine(ortaCizgi, 0, 56, Width, 56);
            }

            // 2) Sol Kaynak Barları
            KaynakBarlariniCiz(g);

            // 3) Şehir Seviye & Eko-Not Rozeti
            SeviyeRozetiniCiz(g);

            // 4) İki grup arasına tam ortalanmış ince dikey ayraç
            int solGrupSonSag = -1;
            int sagGrupIlkSol = -1;
            for (int i = 0; i < butonlar.Count; i++)
            {
                if (!butonlar[i].Dairesel)
                {
                    if (butonlar[i].Alan.Right > solGrupSonSag) solGrupSonSag = butonlar[i].Alan.Right;
                }
                else if (sagGrupIlkSol == -1 || butonlar[i].Alan.Left < sagGrupIlkSol)
                {
                    sagGrupIlkSol = butonlar[i].Alan.Left;
                }
            }
            if (solGrupSonSag > 0 && sagGrupIlkSol > solGrupSonSag + 6)
            {
                int ayiracX = (solGrupSonSag + sagGrupIlkSol) / 2;
                using (Pen ap = new Pen(Color.FromArgb(52, 74, 92), 1f))
                {
                    g.DrawLine(ap, ayiracX, 12, ayiracX, 44);
                }
            }

            // 5) Üst Araç / Kategori ve Modül Butonları
            for (int i = 0; i < butonlar.Count; i++)
            {
                ButonCiz(g, butonlar[i]);
            }

            // 6) Alt Satır Durum Kapsülleri
            AltDurumCubugunuCiz(g);
        }

        private void KaynakBarlariniCiz(Graphics g)
        {
            int ix = rectKaynakBarlari.X + 2;
            int iy = rectKaynakBarlari.Y + 4;

            using (SolidBrush b1 = new SolidBrush(Color.FromArgb(203, 213, 225)))
            using (SolidBrush b2 = new SolidBrush(Color.FromArgb(100, 116, 139)))
            using (SolidBrush b3 = new SolidBrush(Color.FromArgb(56, 189, 248)))
            using (SolidBrush b4 = new SolidBrush(Color.FromArgb(250, 204, 21)))
            using (SolidBrush b5 = new SolidBrush(Color.FromArgb(234, 88, 12)))
            {
                g.FillRectangle(b1, ix + 14, iy + 2, 12, 34);
                g.FillRectangle(b3, ix + 16, iy + 6, 3, 24);
                g.FillRectangle(b3, ix + 21, iy + 6, 3, 24);
                g.FillRectangle(b2, ix + 4, iy + 14, 12, 22);
                g.FillRectangle(b4, ix + 7, iy + 18, 2, 14);
                g.FillRectangle(b4, ix + 23, iy + 22, 10, 14);
                g.FillRectangle(b5, ix + 22, iy + 19, 12, 4);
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

            int bx = rectKaynakBarlari.X + 40;
            int bw = rectKaynakBarlari.Width - 44;
            int bh = 6;

            for (int i = 0; i < 5; i++)
            {
                int by = rectKaynakBarlari.Y + 3 + i * 8;
                YuvarlakDolgu(g, new Rectangle(bx, by, bw, bh), 3, Color.FromArgb(11, 19, 27));
                int oran = Math.Max(0, Math.Min(100, degerler[i]));
                int doluW = (int)(bw * (oran / 100.0));
                if (doluW >= 4)
                {
                    YuvarlakDolgu(g, new Rectangle(bx, by, doluW, bh), 3, renkler[i]);
                }
            }
        }

        private void SeviyeRozetiniCiz(Graphics g)
        {
            bool hover = (hoverId == "SEVIYE_ROZET");
            Color arka = hover ? Color.FromArgb(22, 38, 50) : Color.FromArgb(12, 21, 29);
            Color kenar = hover ? Color.FromArgb(94, 234, 212) : Color.FromArgb(42, 62, 78);

            YuvarlakDolguVeCerceve(g, rectSeviyeRozet, 19, arka, kenar, 1.2f);

            SehirNotu notu = motor != null ? motor.MevcutNot : SehirNotu.B;
            int sebekeSv = motor != null ? motor.SebekeSeviyesi : 1;

            Color rozetRenk = Color.FromArgb(56, 189, 248);
            string unvan = "Yeşil Şehir";
            switch (notu)
            {
                case SehirNotu.A:
                    rozetRenk = Color.FromArgb(34, 197, 94);
                    unvan = "Eko-Metropol";
                    break;
                case SehirNotu.B:
                    rozetRenk = Color.FromArgb(56, 189, 248);
                    unvan = "Yeşil Şehir";
                    break;
                case SehirNotu.C:
                    rozetRenk = Color.FromArgb(245, 158, 11);
                    unvan = "Büyüyen Kent";
                    break;
                default:
                    rozetRenk = Color.FromArgb(239, 68, 68);
                    unvan = "Kritik Bölge";
                    break;
            }

            Rectangle daire = new Rectangle(rectSeviyeRozet.X + 4, rectSeviyeRozet.Y + 3, 32, 32);
            using (SolidBrush db = new SolidBrush(Color.FromArgb(24, 36, 46)))
            using (SolidBrush rb = new SolidBrush(rozetRenk))
            using (Pen dp = new Pen(rozetRenk, 2.2f))
            using (Font nf = new Font("Segoe UI", 12.5F, FontStyle.Bold))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.FillEllipse(db, daire);
                g.DrawEllipse(dp, daire);
                g.DrawString(notu.ToString(), nf, rb, daire, sf);
            }

            Rectangle miniRozet = new Rectangle(daire.Right - 10, rectSeviyeRozet.Y - 2, 20, 15);
            YuvarlakDolgu(g, miniRozet, 7, Color.FromArgb(250, 204, 21));
            using (Font mf = new Font("Segoe UI", 7F, FontStyle.Bold))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString("S" + sebekeSv, mf, Brushes.Black, miniRozet, sf);
            }

            int metinX = rectSeviyeRozet.X + 43;
            int metinW = Math.Max(30, rectSeviyeRozet.Right - metinX - 10);
            using (Font uf = new Font("Segoe UI", 8.5F, FontStyle.Bold))
            using (Font af = new Font("Segoe UI", 7F, FontStyle.Regular))
            using (SolidBrush ab = new SolidBrush(Color.FromArgb(148, 163, 184)))
            using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(unvan, uf, Brushes.White, new RectangleF(metinX, rectSeviyeRozet.Y + 4, metinW, 16), sfL);
                string altYazi = sebekeSv < 6 ? "Şebeke Sv." + sebekeSv + " (+)" : "Şebeke Maks.";
                g.DrawString(altYazi, af, ab, new RectangleF(metinX, rectSeviyeRozet.Y + 20, metinW, 14), sfL);
            }
        }

        private bool ButonAktifMi(HudButon b)
        {
            if (b.Id == "INCELE") return string.IsNullOrEmpty(aktifAracKodu) && string.IsNullOrEmpty(aktifKategoriId);
            if (b.Id == aktifKategoriId) return true;
            if (b.Id == aktifAracKodu) return true;
            if (b.Id == "KAT_YOL" && (aktifAracKodu == "YOL_TEK" || aktifAracKodu == "YOL_CIFT")) return true;
            if (b.Id == "KAT_KONUT" && (aktifAracKodu == "EV" || aktifAracKodu == "APARTMAN" || aktifAracKodu == "GOKDELEN" || aktifAracKodu == "AVM" || (aktifAracKodu != null && (aktifAracKodu.StartsWith("EV_") || aktifAracKodu.StartsWith("APT_") || aktifAracKodu.StartsWith("KULE_"))))) return true;
            if (b.Id == "KAT_ALTYAPI" && (aktifAracKodu == "DONUSUM" || aktifAracKodu == "TRAFO" || aktifAracKodu == "SU_POMPASI" || aktifAracKodu == "TURBIN" || aktifAracKodu == "BORU")) return true;
            if (b.Id == "KAT_PEYZAJ" && aktifAracKodu != null && aktifAracKodu.StartsWith("PEYZAJ_")) return true;
            if (b.Id == "KAT_GUVENLIK" && (aktifAracKodu == "POLIS" || aktifAracKodu == "ITFAIYE" || aktifAracKodu == "ASKERI")) return true;
            if ((b.Id == "SAGPANEL" || b.Id == "BINAKARTI") && binaKartiAcik) return true;
            return false;
        }

        private void ButonCiz(Graphics g, HudButon b)
        {
            bool hover = (hoverId == b.Id);
            bool aktif = ButonAktifMi(b);
            Rectangle r = b.Alan;

            if (b.Dairesel)
            {
                Color dolgu = aktif ? Color.FromArgb(24, 78, 92) : (hover ? Color.FromArgb(40, 62, 78) : Color.FromArgb(22, 36, 48));
                Color kenar = aktif ? Color.FromArgb(94, 234, 212) : (hover ? Color.FromArgb(125, 211, 252) : Color.FromArgb(48, 70, 88));
                using (SolidBrush sb = new SolidBrush(dolgu))
                using (Pen p = new Pen(kenar, aktif ? 2f : 1.2f))
                {
                    g.FillEllipse(sb, r);
                    g.DrawEllipse(p, r);
                }
            }
            else if (b.Id == "SIL")
            {
                // Yık / Buldozer butonu her zaman belirgin kırmızı/kehribar çerçeveli ve dikkat çekici
                Color dolgu = aktif ? Color.FromArgb(185, 28, 28) : (hover ? Color.FromArgb(127, 29, 29) : Color.FromArgb(78, 22, 26));
                Color kenar = aktif ? Color.FromArgb(254, 226, 226) : (hover ? Color.FromArgb(251, 191, 36) : Color.FromArgb(248, 113, 113));
                YuvarlakDolguVeCerceve(g, r, 9, dolgu, kenar, aktif ? 2.2f : 1.6f);
                // Üst kısımda minik kehribar yıkım uyarı noktası
                using (SolidBrush nokta = new SolidBrush(Color.FromArgb(251, 191, 36)))
                {
                    g.FillEllipse(nokta, r.Right - 7, r.Y + 3, 4, 4);
                }
            }
            else
            {
                if (aktif)
                {
                    YuvarlakDolguVeCerceve(g, r, 9, Color.FromArgb(25, 76, 92), Color.FromArgb(94, 234, 212), 1.8f);
                }
                else if (hover)
                {
                    YuvarlakDolguVeCerceve(g, r, 9, Color.FromArgb(38, 60, 76), Color.FromArgb(100, 140, 165), 1.2f);
                }
                else
                {
                    YuvarlakDolgu(g, r, 9, Color.FromArgb(24, 39, 50));
                }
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
                    new Point(cx - 3, cy + 2),
                    new Point(cx + 3, cy + 2)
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

            bool dairesel = (id == "EKONOMI" || id == "ODEME" || id == "ANALIZ" || id == "YOLHARITASI"
                || id == "GUNZAMANI" || id == "KAYDET" || id == "YUKLE" || id == "SAGPANEL" || id == "BINAKARTI");
            float baseBoy = dairesel ? 36f : 40f;
            float olcek = Math.Min(1.0f, Math.Min(r.Width, r.Height) / baseBoy);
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
            using (SolidBrush vb = new SolidBrush(vurgu))
            using (Pen vp = new Pen(vurgu, 2f))
            {
                if (id == "INCELE")
                {
                    Point[] ok = new Point[]
                    {
                        new Point(cx - 5, cy - 9),
                        new Point(cx - 5, cy + 6),
                        new Point(cx - 1, cy + 2),
                        new Point(cx + 3, cy + 8),
                        new Point(cx + 6, cy + 6),
                        new Point(cx + 2, cy + 1),
                        new Point(cx + 7, cy + 1)
                    };
                    g.FillPolygon(Brushes.White, ok);
                }
                else if (id == "KAT_YOL")
                {
                    Point[] yol = new Point[]
                    {
                        new Point(cx - 4, cy - 8),
                        new Point(cx + 4, cy - 8),
                        new Point(cx + 10, cy + 8),
                        new Point(cx - 10, cy + 8)
                    };
                    using (SolidBrush yb = new SolidBrush(Color.FromArgb(100, 116, 139)))
                    using (Pen serit = new Pen(Color.FromArgb(250, 204, 21), 1.8f))
                    {
                        g.FillPolygon(yb, yol);
                        serit.DashStyle = DashStyle.Dash;
                        g.DrawLine(serit, cx, cy - 6, cx, cy + 6);
                    }
                }
                else if (id == "KAT_KONUT")
                {
                    Point[] cati = new Point[]
                    {
                        new Point(cx, cy - 9),
                        new Point(cx + 10, cy - 1),
                        new Point(cx - 10, cy - 1)
                    };
                    using (SolidBrush cb = new SolidBrush(Color.FromArgb(56, 189, 248)))
                    using (SolidBrush gb = new SolidBrush(Color.FromArgb(226, 232, 240)))
                    using (SolidBrush kb = new SolidBrush(Color.FromArgb(30, 64, 175)))
                    {
                        g.FillPolygon(cb, cati);
                        g.FillRectangle(gb, cx - 7, cy - 1, 14, 9);
                        g.FillRectangle(kb, cx - 2, cy + 3, 4, 5);
                    }
                }
                else if (id == "KAT_ALTYAPI")
                {
                    Point[] simsek = new Point[]
                    {
                        new Point(cx + 2, cy - 9),
                        new Point(cx - 6, cy + 1),
                        new Point(cx - 1, cy + 1),
                        new Point(cx - 3, cy + 9),
                        new Point(cx + 6, cy - 1),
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
                        new Point(cx, cy - 8),
                        new Point(cx + 10, cy - 2),
                        new Point(cx, cy + 3),
                        new Point(cx - 10, cy - 2)
                    };
                    using (SolidBrush b1 = new SolidBrush(Color.FromArgb(147, 197, 253)))
                    using (SolidBrush b2 = new SolidBrush(Color.FromArgb(59, 130, 246)))
                    {
                        g.FillPolygon(b1, kep);
                        g.FillRectangle(b2, cx - 5, cy + 2, 10, 6);
                    }
                }
                else if (id == "PARK")
                {
                    using (SolidBrush govde = new SolidBrush(Color.FromArgb(146, 64, 14)))
                    using (SolidBrush yaprak1 = new SolidBrush(Color.FromArgb(34, 197, 94)))
                    using (SolidBrush yaprak2 = new SolidBrush(Color.FromArgb(74, 222, 128)))
                    {
                        g.FillRectangle(govde, cx - 2, cy + 2, 4, 7);
                        g.FillEllipse(yaprak1, cx - 8, cy - 8, 16, 13);
                        g.FillEllipse(yaprak2, cx - 5, cy - 10, 10, 9);
                    }
                }
                else if (id == "FABRIKA")
                {
                    using (SolidBrush f1 = new SolidBrush(Color.FromArgb(251, 146, 60)))
                    using (SolidBrush f2 = new SolidBrush(Color.FromArgb(234, 88, 12)))
                    using (SolidBrush f3 = new SolidBrush(Color.FromArgb(254, 215, 170)))
                    {
                        g.FillRectangle(f1, cx - 8, cy - 1, 16, 9);
                        g.FillRectangle(f2, cx - 6, cy - 8, 4, 8);
                        g.FillRectangle(f2, cx + 1, cy - 6, 4, 6);
                        g.FillRectangle(f3, cx - 5, cy + 2, 3, 3);
                        g.FillRectangle(f3, cx + 2, cy + 2, 3, 3);
                    }
                }
                else if (id == "KAT_GUVENLIK")
                {
                    Point[] kalkan = new Point[]
                    {
                        new Point(cx, cy - 9),
                        new Point(cx + 8, cy - 5),
                        new Point(cx + 6, cy + 4),
                        new Point(cx, cy + 9),
                        new Point(cx - 6, cy + 4),
                        new Point(cx - 8, cy - 5)
                    };
                    using (SolidBrush k1 = new SolidBrush(Color.FromArgb(239, 68, 68)))
                    using (SolidBrush k2 = new SolidBrush(Color.FromArgb(254, 240, 138)))
                    {
                        g.FillPolygon(k1, kalkan);
                        g.FillEllipse(k2, cx - 3, cy - 3, 6, 6);
                    }
                }
                else if (id == "SIL")
                {
                    // Net Yık / Buldozer (kırmızı-kehribar yıkım kovası + keskin kapak çizgisi)
                    using (Pen bp = new Pen(Color.FromArgb(254, 226, 226), 1.8f))
                    using (SolidBrush kb = new SolidBrush(Color.FromArgb(239, 68, 68)))
                    using (SolidBrush amber = new SolidBrush(Color.FromArgb(251, 191, 36)))
                    {
                        g.FillRectangle(kb, cx - 6, cy - 3, 12, 10);
                        g.DrawRectangle(bp, cx - 6, cy - 3, 12, 10);
                        // Kapak ve tutma kulpu
                        g.FillRectangle(amber, cx - 8, cy - 7, 16, 3);
                        g.DrawLine(bp, cx - 3, cy - 9, cx + 3, cy - 9);
                        // İç çizgiler
                        g.DrawLine(bp, cx - 2, cy, cx - 2, cy + 4);
                        g.DrawLine(bp, cx + 2, cy, cx + 2, cy + 4);
                    }
                }
                else if (id == "EKONOMI")
                {
                    using (Font f = new Font("Segoe UI", 11F, FontStyle.Bold))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString("₺", f, vb, r, sf);
                    }
                }
                else if (id == "ODEME")
                {
                    using (SolidBrush mb = new SolidBrush(Color.FromArgb(15, 23, 42)))
                    {
                        g.FillRectangle(vb, cx - 8, cy - 5, 16, 10);
                        g.FillRectangle(mb, cx - 8, cy - 2, 16, 3);
                    }
                }
                else if (id == "ANALIZ")
                {
                    using (SolidBrush b1 = new SolidBrush(Color.FromArgb(56, 189, 248)))
                    using (SolidBrush b2 = new SolidBrush(Color.FromArgb(250, 204, 21)))
                    using (SolidBrush b3 = new SolidBrush(Color.FromArgb(248, 113, 113)))
                    {
                        g.FillRectangle(b1, cx - 6, cy + 1, 3, 6);
                        g.FillRectangle(b2, cx - 1, cy - 3, 3, 10);
                        g.FillRectangle(b3, cx + 4, cy - 7, 3, 14);
                    }
                }
                else if (id == "YOLHARITASI")
                {
                    g.DrawEllipse(vp, cx - 7, cy - 7, 14, 14);
                    Point[] igne = new Point[] { new Point(cx, cy - 5), new Point(cx + 3, cy), new Point(cx, cy + 5), new Point(cx - 3, cy) };
                    g.FillPolygon(vb, igne);
                }
                else if (id == "GUNZAMANI")
                {
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(253, 224, 71)))
                    using (SolidBrush gb = new SolidBrush(Color.FromArgb(22, 36, 48)))
                    using (Pen sp = new Pen(Color.FromArgb(250, 204, 21), 1.5f))
                    {
                        if (motor != null && motor.MevcutGunZamani == GunZamani.Gece)
                        {
                            g.FillEllipse(sb, cx - 6, cy - 6, 12, 12);
                            g.FillEllipse(gb, cx - 2, cy - 8, 10, 10);
                        }
                        else
                        {
                            g.FillEllipse(sb, cx - 5, cy - 5, 10, 10);
                            g.DrawEllipse(sp, cx - 8, cy - 8, 16, 16);
                        }
                    }
                }
                else if (id == "KAYDET")
                {
                    using (SolidBrush mb = new SolidBrush(Color.FromArgb(15, 23, 42)))
                    {
                        g.FillRectangle(vb, cx - 7, cy - 7, 14, 14);
                        g.FillRectangle(mb, cx - 4, cy - 7, 8, 5);
                        g.FillRectangle(Brushes.White, cx - 4, cy + 1, 8, 5);
                    }
                }
                else if (id == "YUKLE")
                {
                    g.FillRectangle(vb, cx - 8, cy - 3, 16, 10);
                    g.FillRectangle(vb, cx - 8, cy - 6, 7, 4);
                }
                else if (id == "SAGPANEL" || id == "BINAKARTI")
                {
                    using (Pen lp = new Pen(binaKartiAcik ? Color.FromArgb(94, 234, 212) : Color.White, 2f))
                    {
                        g.DrawLine(lp, cx - 6, cy - 5, cx + 6, cy - 5);
                        g.DrawLine(lp, cx - 6, cy, cx + 6, cy);
                        g.DrawLine(lp, cx - 6, cy + 5, cx + 6, cy + 5);
                    }
                }
            }
            }
            finally
            {
                if (durum != null)
                {
                    g.Restore(durum);
                }
            }
        }

        private void AltDurumCubugunuCiz(Graphics g)
        {
            int y = 60;
            int h = 30;
            bool dar = (Width < 1050);

            // 1) Sol: Gerçek zamanlı hız kontrol kapsülü (⏸, 1x, 2x, 3x)
            YuvarlakDolguVeCerceve(g, rectHizKapsulu, 15, Color.FromArgb(10, 18, 25), Color.FromArgb(40, 58, 72), 1.1f);
            HizButonuCiz(g, rectHiz0, 0, null);
            HizButonuCiz(g, rectHiz1, 1, "1x");
            HizButonuCiz(g, rectHiz2, 2, "2x");
            HizButonuCiz(g, rectHiz3, 3, "3x");

            // 2) Kalan alanı 6 kapsüle TAM sığacak şekilde matematiksel olarak böl
            int gap = dar ? 5 : 8;
            int basX = rectHizKapsulu.Right + (dar ? 6 : 10);
            int sagSinir = Width - 12;
            int boslukToplam = 5 * gap;
            int kapsulToplamW = Math.Max(420, sagSinir - basX - boslukToplam);

            int wMutluluk = Math.Min(138, Math.Max(112, (int)(kapsulToplamW * 0.140)));
            int kalanW = kapsulToplamW - wMutluluk;

            int wDurum = (int)(kalanW * 0.180);
            int wHava = (int)(kalanW * 0.250);
            int wSehir = (int)(kalanW * 0.175);
            int wNufus = (int)(kalanW * 0.160);
            int wButce = kalanW - wDurum - wHava - wSehir - wNufus;

            int cx = basX;

            // Kapsül 1: Durum / Zaman (vektörel durum noktasıyla)
            Rectangle pDurum = new Rectangle(cx, y, wDurum, h);
            rectTarihKapsul = pDurum;
            YuvarlakDolgu(g, pDurum, 15, Color.FromArgb(10, 18, 25));
            Color durumRenk = (oyunHizi == 0) ? Color.FromArgb(251, 191, 36) : Color.FromArgb(94, 234, 212);
            using (SolidBrush db = new SolidBrush(durumRenk))
            {
                g.FillEllipse(db, pDurum.X + 10, pDurum.Y + h / 2 - 3, 6, 6);
            }
            int turNo = motor != null ? motor.Tur : 1;
            string durumYazi;
            if (!string.IsNullOrEmpty(zamanMetni))
            {
                durumYazi = zamanMetni;
            }
            else
            {
                durumYazi = (oyunHizi == 0)
                    ? ("TUR " + turNo + " · DURAK")
                    : ("TUR " + turNo + " · " + oyunHizi + "x");
            }
            KapsulMetinCiz(g, new Rectangle(pDurum.X + 20, pDurum.Y, Math.Max(20, pDurum.Width - 26), pDurum.Height), durumYazi, durumRenk, true);
            cx += wDurum + gap;

            // Kapsül 2: Mevsim & Hava & Sıcaklık (vektörel hava ikonuyla — kutucuk veya minik glif yok!)
            Rectangle pHava = new Rectangle(cx, y, wHava, h);
            rectHavaKapsul = pHava;
            YuvarlakDolgu(g, pHava, 15, Color.FromArgb(10, 18, 25));
            HavaDurumu hava = motor != null ? motor.MevcutHava : HavaDurumu.Gunesli;
            HavaIkonuCiz(g, pHava.X + 17, pHava.Y + h / 2, hava);
            string havaYazi = motor != null
                ? string.Format("{0} · {1} · {2}°C", MevsimTurkce(motor.MevcutMevsim), HavaTurkce(motor.MevcutHava), motor.SicaklikC)
                : "İlkbahar · Güneşli · 12°C";
            KapsulMetinCiz(g, new Rectangle(pHava.X + 29, pHava.Y, Math.Max(20, pHava.Width - 35), pHava.Height), havaYazi, Color.FromArgb(226, 232, 240), false);
            cx += wHava + gap;

            // Kapsül 3: Şehir Adı
            Rectangle pSehir = new Rectangle(cx, y, wSehir, h);
            YuvarlakDolgu(g, pSehir, 15, Color.FromArgb(10, 18, 25));
            string sehirAdi = (motor != null && !string.IsNullOrEmpty(motor.Baskan.SehirAdi))
                ? motor.Baskan.SehirAdi
                : "Metropoly";
            KapsulMetinCiz(g, new Rectangle(pSehir.X + 8, pSehir.Y, Math.Max(20, pSehir.Width - 16), pSehir.Height), sehirAdi, Color.White, true);
            cx += wSehir + gap;

            // Kapsül 4: Nüfus (vektörel insan silüeti ikonuyla)
            Rectangle pNufus = new Rectangle(cx, y, wNufus, h);
            YuvarlakDolgu(g, pNufus, 15, Color.FromArgb(10, 18, 25));
            using (SolidBrush ib = new SolidBrush(Color.FromArgb(148, 163, 184)))
            {
                int ix = pNufus.X + 16;
                int iy = pNufus.Y + h / 2;
                g.FillEllipse(ib, ix - 3, iy - 6, 6, 6);
                g.FillPie(ib, ix - 6, iy, 12, 11, 180, 180);
            }
            int nufus = motor != null ? motor.Nufus : 0;
            string nufusAna = string.Format("{0:N0}", nufus);
            Rectangle nufusAlan = new Rectangle(pNufus.X + 26, pNufus.Y, Math.Max(20, pNufus.Width - 32), pNufus.Height);
            if (sonNufusFarki != 0)
            {
                string nufusTam = nufusAna + string.Format(" ({0:+0;-0})", sonNufusFarki);
                using (Font nf = new Font("Segoe UI", dar ? 8F : 8.5F, FontStyle.Bold))
                {
                    float tamW = g.MeasureString(nufusTam, nf).Width;
                    KapsulMetinCiz(g, nufusAlan, (tamW <= nufusAlan.Width) ? nufusTam : nufusAna, Color.FromArgb(226, 232, 240), true);
                }
            }
            else
            {
                KapsulMetinCiz(g, nufusAlan, nufusAna, Color.FromArgb(226, 232, 240), true);
            }
            cx += wNufus + gap;

            // Kapsül 5: Bütçe (vektörel altın sikke + çakışmayan değişim oku)
            Rectangle pButce = new Rectangle(cx, y, wButce, h);
            YuvarlakDolgu(g, pButce, 15, Color.FromArgb(10, 18, 25));
            using (SolidBrush coinB = new SolidBrush(Color.FromArgb(250, 204, 21)))
            using (Font cf = new Font("Segoe UI", 7.5F, FontStyle.Bold))
            using (StringFormat sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                Rectangle coinRect = new Rectangle(pButce.X + 9, pButce.Y + (h - 16) / 2, 16, 16);
                g.FillEllipse(coinB, coinRect);
                g.DrawString("₺", cf, Brushes.Black, coinRect, sfC);
            }
            double butce = motor != null ? motor.Butce : 8500;
            string butceAna = string.Format("{0:N0}", butce);
            using (Font bf = new Font("Segoe UI", dar ? 8.25F : 9F, FontStyle.Bold))
            using (Font df = new Font("Segoe UI", 7.75F, FontStyle.Bold))
            using (SolidBrush bFirca = new SolidBrush(Color.FromArgb(250, 204, 21)))
            using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (StringFormat sfR = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                Rectangle icAlan = new Rectangle(pButce.X + 29, pButce.Y, Math.Max(24, pButce.Width - 38), pButce.Height);
                bool farkGoster = false;
                string farkMetin = null;
                bool pozitif = sonButceFarki > 0;
                if (Math.Abs(sonButceFarki) >= 1)
                {
                    farkMetin = (pozitif ? "+" : "") + string.Format("{0:N0}", sonButceFarki);
                    float anaW = g.MeasureString(butceAna, bf).Width;
                    float farkW = g.MeasureString(farkMetin, df).Width;
                    if (icAlan.Width >= anaW + farkW + 18)
                    {
                        farkGoster = true;
                    }
                }

                g.DrawString(butceAna, bf, bFirca, icAlan, sfL);
                if (farkGoster)
                {
                    Color farkRenk = pozitif ? Color.FromArgb(74, 222, 128) : Color.FromArgb(248, 113, 113);
                    float farkW = g.MeasureString(farkMetin, df).Width;
                    int okX = icAlan.Right - (int)Math.Ceiling(farkW) - 8;
                    int okY = icAlan.Y + icAlan.Height / 2;
                    Point[] ok = pozitif
                        ? new Point[] { new Point(okX, okY - 4), new Point(okX - 4, okY + 3), new Point(okX + 4, okY + 3) }
                        : new Point[] { new Point(okX, okY + 4), new Point(okX - 4, okY - 3), new Point(okX + 4, okY - 3) };
                    using (SolidBrush fFirca = new SolidBrush(farkRenk))
                    {
                        g.FillPolygon(fFirca, ok);
                        g.DrawString(farkMetin, df, fFirca, icAlan, sfR);
                    }
                }
            }
            cx += wButce + gap;

            // Kapsül 6: 5'li Mutluluk Yüz İfadesi Göstergesi (ASLA kesilmez)
            Rectangle pMutluluk = new Rectangle(cx, y, wMutluluk, h);
            YuvarlakDolgu(g, pMutluluk, 15, Color.FromArgb(10, 18, 25));
            MutlulukYuzleriniCiz(g, pMutluluk);
        }

        private void HizButonuCiz(Graphics g, Rectangle r, int hiz, string yazi)
        {
            string id = "HIZ_" + hiz;
            bool aktif = (oyunHizi == hiz);
            bool hover = (hoverId == id);

            Color dolgu;
            Color kenar;
            Color yaziRenk = Color.White;

            if (aktif)
            {
                if (hiz == 0)
                {
                    dolgu = Color.FromArgb(180, 83, 9);
                    kenar = Color.FromArgb(251, 191, 36);
                }
                else
                {
                    dolgu = Color.FromArgb(15, 118, 110);
                    kenar = Color.FromArgb(94, 234, 212);
                }
            }
            else if (hover)
            {
                dolgu = Color.FromArgb(30, 48, 62);
                kenar = Color.FromArgb(100, 140, 165);
            }
            else
            {
                dolgu = Color.Transparent;
                kenar = Color.Transparent;
                yaziRenk = Color.FromArgb(148, 163, 184);
            }

            if (aktif || hover)
            {
                YuvarlakDolguVeCerceve(g, r, 11, dolgu, kenar, aktif ? 1.2f : 1f);
            }

            if (hiz == 0)
            {
                // Vektörel duraklat (||) ikonu — font glifi yok
                int cx = r.X + r.Width / 2;
                int cy = r.Y + r.Height / 2;
                using (SolidBrush pb = new SolidBrush(yaziRenk))
                {
                    g.FillRectangle(pb, cx - 4, cy - 5, 3, 10);
                    g.FillRectangle(pb, cx + 1, cy - 5, 3, 10);
                }
            }
            else
            {
                using (Font f = new Font("Segoe UI", 8F, aktif ? FontStyle.Bold : FontStyle.Regular))
                using (SolidBrush sb = new SolidBrush(yaziRenk))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(yazi, f, sb, r, sf);
                }
            }
        }

        private void HavaIkonuCiz(Graphics g, int sx, int sy, HavaDurumu hava)
        {
            if (hava == HavaDurumu.Gunesli)
            {
                using (SolidBrush sunB = new SolidBrush(Color.FromArgb(250, 204, 21)))
                using (Pen sunP = new Pen(Color.FromArgb(250, 204, 21), 1.3f))
                {
                    g.FillEllipse(sunB, sx - 4, sy - 4, 8, 8);
                    g.DrawLine(sunP, sx, sy - 7, sx, sy - 5);
                    g.DrawLine(sunP, sx, sy + 5, sx, sy + 7);
                    g.DrawLine(sunP, sx - 7, sy, sx - 5, sy);
                    g.DrawLine(sunP, sx + 5, sy, sx + 7, sy);
                    g.DrawLine(sunP, sx - 5, sy - 5, sx - 4, sy - 4);
                    g.DrawLine(sunP, sx + 4, sy + 4, sx + 5, sy + 5);
                    g.DrawLine(sunP, sx - 5, sy + 5, sx - 4, sy + 4);
                    g.DrawLine(sunP, sx + 4, sy - 4, sx + 5, sy - 5);
                }
            }
            else if (hava == HavaDurumu.Yagmurlu || hava == HavaDurumu.Firtinali)
            {
                Color bulutRenk = (hava == HavaDurumu.Firtinali) ? Color.FromArgb(148, 163, 184) : Color.FromArgb(203, 213, 225);
                using (SolidBrush cb = new SolidBrush(bulutRenk))
                using (Pen rainP = new Pen(Color.FromArgb(56, 189, 248), 1.3f))
                {
                    g.FillEllipse(cb, sx - 6, sy - 4, 7, 6);
                    g.FillEllipse(cb, sx - 2, sy - 6, 8, 7);
                    g.FillRectangle(cb, sx - 5, sy - 1, 11, 3);
                    g.DrawLine(rainP, sx - 3, sy + 3, sx - 4, sy + 6);
                    g.DrawLine(rainP, sx + 1, sy + 3, sx, sy + 6);
                    if (hava == HavaDurumu.Firtinali)
                    {
                        using (Pen bolt = new Pen(Color.FromArgb(250, 204, 21), 1.5f))
                        {
                            g.DrawLine(bolt, sx + 4, sy + 2, sx + 2, sy + 5);
                            g.DrawLine(bolt, sx + 2, sy + 5, sx + 4, sy + 7);
                        }
                    }
                    else
                    {
                        g.DrawLine(rainP, sx + 4, sy + 3, sx + 3, sy + 6);
                    }
                }
            }
            else if (hava == HavaDurumu.Karli)
            {
                // Vektörel kar tanesi (3 kesişen eksen + uç çentikleri)
                using (Pen kp = new Pen(Color.FromArgb(224, 242, 254), 1.4f))
                using (SolidBrush kb = new SolidBrush(Color.White))
                {
                    g.DrawLine(kp, sx, sy - 7, sx, sy + 7);
                    g.DrawLine(kp, sx - 6, sy - 3, sx + 6, sy + 3);
                    g.DrawLine(kp, sx - 6, sy + 3, sx + 6, sy - 3);
                    g.FillEllipse(kb, sx - 2, sy - 2, 4, 4);
                }
            }
            else if (hava == HavaDurumu.Ruzgarli)
            {
                using (Pen wp = new Pen(Color.FromArgb(125, 211, 252), 1.5f))
                {
                    g.DrawLine(wp, sx - 6, sy - 3, sx + 4, sy - 3);
                    g.DrawLine(wp, sx - 7, sy, sx + 6, sy);
                    g.DrawLine(wp, sx - 5, sy + 3, sx + 3, sy + 3);
                }
            }
            else
            {
                // Sisli
                using (SolidBrush fb = new SolidBrush(Color.FromArgb(203, 213, 225)))
                {
                    g.FillEllipse(fb, sx - 6, sy - 4, 7, 6);
                    g.FillEllipse(fb, sx - 2, sy - 5, 8, 6);
                    g.FillRectangle(fb, sx - 5, sy - 1, 11, 3);
                }
                using (Pen fp = new Pen(Color.FromArgb(148, 163, 184), 1.2f))
                {
                    g.DrawLine(fp, sx - 5, sy + 4, sx + 5, sy + 4);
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

        private void MutlulukYuzleriniCiz(Graphics g, Rectangle alan)
        {
            double mutluluk = motor != null ? motor.Mutluluk : 74.0;
            int aktifIndeks = 4;
            if (mutluluk < 25) aktifIndeks = 0;
            else if (mutluluk < 45) aktifIndeks = 1;
            else if (mutluluk < 62) aktifIndeks = 2;
            else if (mutluluk < 80) aktifIndeks = 3;
            else aktifIndeks = 4;

            Color[] aktifRenkler = new Color[]
            {
                Color.FromArgb(239, 68, 68),
                Color.FromArgb(249, 115, 22),
                Color.FromArgb(234, 179, 8),
                Color.FromArgb(132, 204, 22),
                Color.FromArgb(34, 197, 94)
            };

            int cap = alan.Width < 126 ? 15 : 16;
            int bosluk = alan.Width < 126 ? 4 : 5;
            int toplamW = 5 * cap + 4 * bosluk;
            int sx = alan.X + (alan.Width - toplamW) / 2;
            int sy = alan.Y + (alan.Height - cap) / 2;

            for (int i = 0; i < 5; i++)
            {
                bool aktif = (i == aktifIndeks);
                int fx = sx + i * (cap + bosluk);
                Color yuzRenk = aktif ? aktifRenkler[i] : Color.FromArgb(46, 58, 68);
                Color ozellikRenk = aktif ? Color.FromArgb(10, 18, 25) : Color.FromArgb(24, 34, 42);

                using (SolidBrush yb = new SolidBrush(yuzRenk))
                using (SolidBrush ob = new SolidBrush(ozellikRenk))
                using (Pen op = new Pen(ozellikRenk, 1.5f))
                {
                    g.FillEllipse(yb, fx, sy, cap, cap);
                    g.FillEllipse(ob, fx + 4, sy + 5, 2, 2);
                    g.FillEllipse(ob, fx + 10, sy + 5, 2, 2);
                    if (i <= 1)
                    {
                        g.DrawArc(op, fx + 4, sy + 10, 8, 5, 195, 150);
                    }
                    else if (i == 2)
                    {
                        g.DrawLine(op, fx + 5, sy + 11, fx + 11, sy + 11);
                    }
                    else
                    {
                        g.DrawArc(op, fx + 4, sy + 7, 8, 6, 15, 150);
                    }
                }
            }
        }

        private void KapsulMetinCiz(Graphics g, Rectangle r, string metin, Color renk, bool kalin)
        {
            using (Font f = new Font("Segoe UI", 8.5F, kalin ? FontStyle.Bold : FontStyle.Regular))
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
            else if (rectSeviyeRozet.Contains(e.Location))
            {
                yeniHover = "SEVIYE_ROZET";
                if (motor != null && motor.SebekeSeviyesi < 6)
                {
                    yeniTip = string.Format("Şehir Eko-Notu: {0} | Şebeke Sv.{1} -> Sv.{2} yükseltmek için tıklayın ({3:F0} EcoTL)",
                        motor.MevcutNot, motor.SebekeSeviyesi, motor.SebekeSeviyesi + 1, motor.SebekeYukseltmeMaliyetiHesapla());
                }
                else
                {
                    yeniTip = "Şehir Şebekesi Maksimum Seviyede (Sv.6)";
                }
            }
            else if (rectKaynakBarlari.Contains(e.Location) && motor != null)
            {
                yeniHover = "KAYNAKLAR";
                yeniTip = string.Format("Güneş: %{0} | Rüzgar: %{1} (Türbin: +{2:0}kW, {3} adet) | Elektrik: %{4} ({5:+0;-0;0}kW) | Su: %{6} ({7:+0;-0;0}m³) | Güvenlik: %{8:F0} | Karbon: {9:F0}/100",
                    motor.GunesVerimiYuzde, motor.RuzgarVerimiYuzde, motor.ToplamTurbinUretimiKw, motor.TurbinSayisi,
                    motor.ElektrikDolulukYuzde, motor.EnerjiDengesi,
                    motor.SuDolulukYuzde, motor.SuDengesi, motor.GuvenlikPuani, motor.KarbonAyakIzi);
            }
            else if (rectTarihKapsul.Contains(e.Location) && motor != null)
            {
                yeniHover = "TARIH";
                string hizStr = (oyunHizi == 0) ? "Duraklatıldı" : (oyunHizi + "x");
                yeniTip = string.Format("Tarih: {0} | Saat: {1:00}:{2:00} | Gün: {3} | Hız: {4}",
                    motor.TarihMetni, motor.Saat, motor.Dakika, motor.Gun, hizStr);
            }
            else if (rectHavaKapsul.Contains(e.Location) && motor != null)
            {
                yeniHover = "HAVA";
                yeniTip = string.Format("{0} · {1} · {2}°C | Güneş Verimi: %{3} | Rüzgar Verimi: %{4}",
                    MevsimTurkce(motor.MevcutMevsim), HavaTurkce(motor.MevcutHava), motor.SicaklikC,
                    motor.GunesVerimiYuzde, motor.RuzgarVerimiYuzde);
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

            this.Cursor = (yeniHover != null && yeniHover != "KAYNAKLAR" && yeniHover != "TARIH" && yeniHover != "HAVA") ? Cursors.Hand : Cursors.Default;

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

            if (rectHiz0.Contains(e.Location))
            {
                if (EylemTiklandi != null) EylemTiklandi("HIZ_0");
                return;
            }
            if (rectHiz1.Contains(e.Location))
            {
                if (EylemTiklandi != null) EylemTiklandi("HIZ_1");
                return;
            }
            if (rectHiz2.Contains(e.Location))
            {
                if (EylemTiklandi != null) EylemTiklandi("HIZ_2");
                return;
            }
            if (rectHiz3.Contains(e.Location))
            {
                if (EylemTiklandi != null) EylemTiklandi("HIZ_3");
                return;
            }
            if (rectSeviyeRozet.Contains(e.Location))
            {
                if (EylemTiklandi != null) EylemTiklandi("SEBEKE_YUKSELT");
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
                        if (KategoriSecildi != null) KategoriSecildi(aktifKategoriId);
                    }
                    else if (b.Dairesel)
                    {
                        if (EylemTiklandi != null) EylemTiklandi(b.Id);
                    }
                    else
                    {
                        aktifKategoriId = null;
                        Invalidate();
                        if (AracSecildi != null) AracSecildi(b.Id);
                    }
                    return;
                }
            }
        }
    }
}
