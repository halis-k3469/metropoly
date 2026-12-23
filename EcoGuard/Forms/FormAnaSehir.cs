using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;
using EcoGuard.Engine;
using EcoGuard.Models;
using EcoGuard.Models.Interfaces;
using EcoGuard.Models.Olaylar;
using EcoGuard.Models.Yapilar;
using EcoGuard.Rendering;

namespace EcoGuard.Forms
{
    /// <summary>
    /// EcoGuard 3D İzometrik Şehir Simülasyonu Ana Ekranı.
    /// - Sol tık basılı tutup sürükleme ile 3D adada pürüzsüz gezinme (Pan)
    /// - Fare tekerleği (Scroll) ile imleç odaklı yakınlaştırma/uzaklaştırma (Zoom)
    /// - 90° ada döndürme (< >), canlı trafik/deniz animasyonu ve üst kaynak bildirim çubuğu.
    /// Üye 1 (Senin Modülün) sorumluluk alanı.
    /// </summary>
    public partial class FormAnaSehir : Form
    {
        private SehirMotoru motor;
        private IzometrikSehirRenderer renderer;
        private string aktifInsaTuru;
        private int seciliSatir;
        private int seciliSutun;
        private int fareSatir;
        private int peyzajYonNo = 0;
        private int fareSutun;
        private int testOlaySayaci = -1;

        // 3D Kamera sol tık basılı sürükleme (Pan) durumu
        private bool solTusBasili;
        private bool suruklendiMi;
        private Point ilkBasmaKonumu;
        private Point sonFareKonumu;

        // Cities: Skylines tarzı sağ tık eksen kilitli (tek hat) yol döşeme durumu
        private bool sagTusBasili;
        private bool sagTusSuruklendi;
        private bool bolgeSurukleAktif;
        private int bolgeBasR = -1, bolgeBasC = -1, bolgeSonR = -1, bolgeSonC = -1;
        private Point sagIlkKonum;
        private int yolBaslangicSatir;
        private int yolBaslangicSutun;

        // Gerçek geçen süreye (deltaTime) göre akıcı araç hareketi ve 90ms sabit mantık biriktiricisi
        private readonly Stopwatch animStopwatch = Stopwatch.StartNew();
        private double sonAnimSn;
        private double sabitTickBirikim;
        private int yolKilitEkseni; // 0 = kilitli değil, 1 = yatay (satır sabit), 2 = dikey (sütun sabit)
        private int sonYolSatir;
        private int sonYolSutun;
        private int suruklemeYolAdedi;
        private double suruklemeToplamMaliyet;
        private bool suruklemeBaslangicDosendi;

        // Dinamik üst araç butonları (Gece/Gündüz, Kaydet, Yükle)
        private Button btnGunZamani;
        private Button btnKaydet;
        private Button btnYukle;
        private Button btnVeriKatmani;
        private Button btnBolgeAraci;
        private Button btnPluginBina;
        private Panel pnlHizliAraclar;
        private MutlulukRozetiKontrolu mutlulukRozeti;
        private Label lblUstZaman;
        private int aktifPluginIndex = -1;
        private Button btnSolPanelGizle;
        private Button btnSolPanelAc;
        private Button btnSagPanelGizle;
        private Button btnSagPanelAc;
        private int solMenuScrollOffset;
        private int solMenuIcerikAltY;

        // UI yeniden çizim optimizasyonu için önceki durum takibi
        private string sonSeciliInsaatKodu;
        private int sonInsaatYuzdeTam = -1;
        private string sonGunlukIlkSatir;
        private int sonGunlukSayisi;

        // Cities: Skylines II tarzı modern alt HUD, açılır kategori şeridi ve yüzer bina kartı
        private AltHudKontrolu altHud;
        private Panel pnlKategoriAltMenu;
        private AltKategoriMenuKontrolu kategoriMenu;
        private string acikAltMenuKategoriId;
        private bool altMenuIcindenSecildi;
        private Label lblUstModBanner;
        private Panel pnlSeciliBinaKarti;
        private Label lblKartBaslik;
        private Label lblKartBilgi;
        private Button btnKartYukselt;
        private Button btnKartOnar;
        private Button btnKartOzel;
        private Button btnKartYik;
        private int mevcutOyunHizi = 1;
        private double oncekiTurButce;
        private int oncekiTurNufus;
        private double sonTurButceFarki;
        private int sonTurNufusFarki;
        private int sonHudDakikaBlok = -1;
        private int sonHudSaat = -1;
        private int sonHudGun = -1;

        public FormAnaSehir(SehirMotoru motor)
        {
            InitializeComponent();
            this.motor = motor;
            this.renderer = new IzometrikSehirRenderer();
            this.aktifInsaTuru = null;
            this.seciliSatir = -1;
            this.seciliSutun = -1;
            this.fareSatir = -1;
            this.fareSutun = -1;
            this.solTusBasili = false;
            this.suruklendiMi = false;

            // Harita ve üst bildirim çubuğunda sıfır titreme için DoubleBuffered aç
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, pnlHarita, new object[] { true });

            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, pnlKaynakCubugu, new object[] { true });

            // Fare tekerleği (Scroll) yakınlaştırma/uzaklaştırma olayını hem forma hem haritaya bağla
            this.MouseWheel += new MouseEventHandler(FormAnaSehir_MouseWheel);
        }

        private void FormAnaSehir_Load(object sender, EventArgs e)
        {
            btnInsaMustakilEv.Tag = "EV";
            btnInsaApartman.Tag = "APARTMAN";
            btnInsaOkulSaglik.Tag = "OKUL";
            btnInsaPark.Tag = "PARK";
            btnInsaDonusum.Tag = "DONUSUM";
            btnInsaSanayi.Tag = "FABRIKA";
            btnInsaPolis.Tag = "POLIS";
            btnInsaAskeri.Tag = "ASKERI";
            btnInsaTekYol.Tag = "YOL_TEK";
            btnInsaCiftYol.Tag = "YOL_CIFT";

            // İtfaiye Merkezi inşa butonu (Askeri Komutanlık'ın altına) ve alttaki kontrollerin kaydırılması
            Button btnInsaItfaiye = new Button();
            btnInsaItfaiye.BackColor = Color.FromArgb(185, 56, 41);
            btnInsaItfaiye.FlatStyle = FlatStyle.Flat;
            btnInsaItfaiye.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            btnInsaItfaiye.ForeColor = Color.White;
            btnInsaItfaiye.Location = new Point(12, 322);
            btnInsaItfaiye.Name = "btnInsaItfaiye";
            btnInsaItfaiye.Size = new Size(200, 29);
            btnInsaItfaiye.Text = "İtfaiye Merkezi (900)";
            btnInsaItfaiye.UseVisualStyleBackColor = false;
            btnInsaItfaiye.Tag = "ITFAIYE";
            btnInsaItfaiye.Click += new EventHandler(btnInsaSecim_Click);

            foreach (Control ctrl in pnlSolInsa.Controls)
            {
                if (ctrl.Top >= 322)
                {
                    ctrl.Top += 33;
                }
            }
            pnlSolInsa.Controls.Add(btnInsaItfaiye);

            // Yeni yüksek kapasiteli konut yapısı: Gökdelen (Apartman butonunun hemen altına)
            int gokdelenY = btnInsaApartman.Bottom + 4;
            foreach (Control ctrl in pnlSolInsa.Controls)
            {
                if (ctrl.Top >= gokdelenY)
                {
                    ctrl.Top += 33;
                }
            }
            Button btnInsaGokdelen = new Button();
            btnInsaGokdelen.BackColor = Color.FromArgb(41, 128, 185);
            btnInsaGokdelen.FlatStyle = FlatStyle.Flat;
            btnInsaGokdelen.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            btnInsaGokdelen.ForeColor = Color.White;
            btnInsaGokdelen.Location = new Point(12, gokdelenY);
            btnInsaGokdelen.Name = "btnInsaGokdelen";
            btnInsaGokdelen.Size = new Size(200, 29);
            btnInsaGokdelen.Text = "Gökdelen (1600)";
            btnInsaGokdelen.UseVisualStyleBackColor = false;
            btnInsaGokdelen.Tag = "GOKDELEN";
            btnInsaGokdelen.Click += new EventHandler(btnInsaSecim_Click);
            pnlSolInsa.Controls.Add(btnInsaGokdelen);

            // Sol menüde en alta "Yık / Sil (%100 İade)" aracı butonu ekle
            int enAltY = 355;
            foreach (Control ctrl in pnlSolInsa.Controls)
            {
                if (ctrl.Bottom > enAltY)
                {
                    enAltY = ctrl.Bottom;
                }
            }
            Button btnModSil = new Button();
            btnModSil.BackColor = Color.FromArgb(153, 27, 27);
            btnModSil.FlatStyle = FlatStyle.Flat;
            btnModSil.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            btnModSil.ForeColor = Color.White;
            btnModSil.Location = new Point(12, enAltY + 10);
            btnModSil.Name = "btnModSil";
            btnModSil.Size = new Size(200, 32);
            btnModSil.Text = "Yık / Sil (%100 İade)";
            btnModSil.UseVisualStyleBackColor = false;
            btnModSil.Tag = "SIL";
            btnModSil.Click += new EventHandler(btnInsaSecim_Click);
            pnlSolInsa.Controls.Add(btnModSil);

            // Sol inşa menüsünde kaydırma çubuğu (sürgü) yok; yalnızca fare tekerleği (scroll) ile kaydırılır
            pnlSolInsa.AutoScroll = false;
            solMenuScrollOffset = 0;
            solMenuIcerikAltY = btnModSil.Bottom + 14;
            SolVeSagPanelGizlemeKontrolleriniOlustur();

            // Sağ üst/araç çubuğuna Gece/Gündüz, Kaydet ve Yükle butonlarını yerleştir
            UstYardimciButonlariOlustur();

            // Cities: Skylines II tarzı tam ekran harita + 2 katmanlı modern alt HUD
            ModernAltHudKur();

            ArayuzuGuncelle();
        }

        private void ModernAltHudKur()
        {
            oncekiTurButce = motor.Butce;
            oncekiTurNufus = motor.Nufus;
            sonTurButceFarki = 0;
            sonTurNufusFarki = 0;

            this.SuspendLayout();
            // Eski üst, sol ve sağ panelleri gizle (Görevler ve Canlı Günlük tamamen kapalı kalır)
            pnlUstHud.Visible = false;
            pnlKaynakCubugu.Visible = false;
            pnlSolInsa.Visible = false;
            lblHaritaModBilgi.Visible = false;
            pnlSagKontrol.Visible = false;
            grpMisyonlar.Visible = false;
            grpGunluk.Visible = false;
            if (btnSolPanelAc != null) btnSolPanelAc.Visible = false;
            if (btnSagPanelAc != null) btnSagPanelAc.Visible = false;

            // Alt HUD'u doğrudan pnlHarita'ya ekle; explicit Bounds ile küçük/büyük her pencerede görünür kalsın
            altHud = new AltHudKontrolu();
            altHud.KategoriSecildi += new Action<string>(AltHud_KategoriSecildi);
            altHud.AracSecildi += new Action<string>(AltHud_AracSecildi);
            altHud.EylemTiklandi += new Action<string>(AltHud_EylemTiklandi);
            pnlOrtaKapsayici.BringToFront();
            pnlHarita.Controls.Add(altHud);
            altHud.Dock = DockStyle.None;
            altHud.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            this.ResumeLayout(true);
            this.PerformLayout();
            pnlHarita.PerformLayout();
            AltHudKonumlandir();
            this.Shown += (s, ev) => AltHudKonumlandir();
            this.SizeChanged += (s, ev) => AltHudKonumlandir();

            // Kategoriye tıklanınca alt HUD'un hemen üstünde açılan modern, şeffaf cam kapsüllü alt menü
            pnlKategoriAltMenu = new Panel();
            pnlKategoriAltMenu.Visible = false;
            kategoriMenu = new AltKategoriMenuKontrolu();
            kategoriMenu.Visible = false;
            kategoriMenu.OgeTiklandi += new Action<AltMenuOge>(KategoriMenu_OgeTiklandi);
            pnlHarita.Controls.Add(kategoriMenu);
            kategoriMenu.BringToFront();

            // Aktif inşa modu veya uyarı için üstte ince yüzer bilgi şeridi
            lblUstModBanner = new Label();
            lblUstModBanner.AutoSize = false;
            lblUstModBanner.Height = 30;
            lblUstModBanner.Width = 560;
            lblUstModBanner.BackColor = Color.FromArgb(15, 29, 40);
            lblUstModBanner.ForeColor = Color.FromArgb(94, 234, 212);
            lblUstModBanner.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            lblUstModBanner.TextAlign = ContentAlignment.MiddleCenter;
            lblUstModBanner.BorderStyle = BorderStyle.FixedSingle;
            lblUstModBanner.Visible = false;
            pnlHarita.Controls.Add(lblUstModBanner);
            lblUstModBanner.BringToFront();

            // Eski beyaz sağ panel yerine koyu, kompakt, yüzer Seçili Bina Kartı
            // (Dock değiştirmediği için açılıp kapandığında alt HUD ve harita ASLA bozulmaz)
            SeciliBinaKartiniOlustur();

            pnlHarita.Resize += new EventHandler(pnlHarita_ResizeModernHud);

            // ESC tuşu ile inşa modundan, alt menüden ve karttan çık
            this.KeyPreview = true;
            this.KeyDown += new KeyEventHandler(FormAnaSehir_KeyDown);
        }

        private void pnlKategoriAltMenu_Paint(object sender, PaintEventArgs e)
        {
            using (Pen p = new Pen(Color.FromArgb(94, 234, 212), 1.5f))
            {
                e.Graphics.DrawRectangle(p, 0, 0, pnlKategoriAltMenu.Width - 1, pnlKategoriAltMenu.Height - 1);
            }
        }

        private void SeciliBinaKartiniOlustur()
        {
            pnlSeciliBinaKarti = new Panel();
            pnlSeciliBinaKarti.BackColor = Color.FromArgb(17, 29, 39);
            pnlSeciliBinaKarti.Size = new Size(272, 224);
            pnlSeciliBinaKarti.Location = new Point(Math.Max(12, pnlHarita.Width - 284), 74);
            pnlSeciliBinaKarti.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            pnlSeciliBinaKarti.Visible = false;
            pnlSeciliBinaKarti.Paint += new PaintEventHandler(pnlSeciliBinaKarti_Paint);

            Panel pnlKartBaslik = new Panel();
            pnlKartBaslik.BackColor = Color.FromArgb(24, 41, 55);
            pnlKartBaslik.Location = new Point(1, 1);
            pnlKartBaslik.Size = new Size(pnlSeciliBinaKarti.Width - 2, 34);
            pnlSeciliBinaKarti.Controls.Add(pnlKartBaslik);

            lblKartBaslik = new Label();
            lblKartBaslik.Text = "SEÇİLİ PARSEL / BİNA";
            lblKartBaslik.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            lblKartBaslik.ForeColor = Color.FromArgb(94, 234, 212);
            lblKartBaslik.Location = new Point(10, 7);
            lblKartBaslik.Size = new Size(218, 20);
            lblKartBaslik.AutoEllipsis = true;
            pnlKartBaslik.Controls.Add(lblKartBaslik);

            Button btnKartKapat = new Button();
            btnKartKapat.Text = "✕";
            btnKartKapat.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            btnKartKapat.ForeColor = Color.FromArgb(226, 232, 240);
            btnKartKapat.BackColor = Color.FromArgb(35, 53, 68);
            btnKartKapat.FlatStyle = FlatStyle.Flat;
            btnKartKapat.FlatAppearance.BorderColor = Color.FromArgb(62, 85, 104);
            btnKartKapat.FlatAppearance.BorderSize = 1;
            btnKartKapat.Size = new Size(26, 24);
            btnKartKapat.Location = new Point(pnlKartBaslik.Width - 33, 5);
            btnKartKapat.Cursor = Cursors.Hand;
            btnKartKapat.UseVisualStyleBackColor = false;
            btnKartKapat.Click += new EventHandler(btnKartKapat_Click);
            pnlKartBaslik.Controls.Add(btnKartKapat);

            lblKartBilgi = new Label();
            lblKartBilgi.BackColor = Color.FromArgb(12, 21, 29);
            lblKartBilgi.ForeColor = Color.FromArgb(226, 232, 240);
            lblKartBilgi.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular);
            lblKartBilgi.Location = new Point(10, 44);
            lblKartBilgi.Size = new Size(252, 96);
            lblKartBilgi.Padding = new Padding(8, 6, 8, 6);
            lblKartBilgi.Text = "Haritadan bir bina veya yola tıklayarak inceleyin.";
            pnlSeciliBinaKarti.Controls.Add(lblKartBilgi);

            btnKartYukselt = KartButonOlustur("Kat Yükselt", new Point(10, 148), new Size(122, 31), Color.FromArgb(29, 78, 137), new EventHandler(btnYukselt_Click));
            btnKartOnar = KartButonOlustur("Onar (%100)", new Point(140, 148), new Size(122, 31), Color.FromArgb(21, 128, 61), new EventHandler(btnOnar_Click));
            btnKartOzel = KartButonOlustur("Özel Eylem", new Point(10, 184), new Size(122, 31), Color.FromArgb(107, 33, 168), new EventHandler(btnOzelEylem_Click));
            btnKartYik = KartButonOlustur("Yık / Kaldır", new Point(140, 184), new Size(122, 31), Color.FromArgb(153, 27, 27), new EventHandler(btnYik_Click));

            pnlSeciliBinaKarti.Controls.Add(btnKartYukselt);
            pnlSeciliBinaKarti.Controls.Add(btnKartOnar);
            pnlSeciliBinaKarti.Controls.Add(btnKartOzel);
            pnlSeciliBinaKarti.Controls.Add(btnKartYik);

            pnlHarita.Controls.Add(pnlSeciliBinaKarti);
            pnlSeciliBinaKarti.BringToFront();
        }

        private void pnlSeciliBinaKarti_Paint(object sender, PaintEventArgs e)
        {
            using (Pen p = new Pen(Color.FromArgb(72, 112, 134), 1.5f))
            {
                e.Graphics.DrawRectangle(p, 0, 0, pnlSeciliBinaKarti.Width - 1, pnlSeciliBinaKarti.Height - 1);
            }
        }

        private Button KartButonOlustur(string yazi, Point konum, Size boyut, Color arkaRenk, EventHandler tiklama)
        {
            Button b = new Button();
            b.Text = yazi;
            b.Location = konum;
            b.Size = boyut;
            b.BackColor = arkaRenk;
            b.ForeColor = Color.White;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Color.FromArgb(94, 130, 152);
            b.FlatAppearance.BorderSize = 1;
            b.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
            b.Click += tiklama;
            return b;
        }

        private void btnKartKapat_Click(object sender, EventArgs e)
        {
            pnlSeciliBinaKarti.Visible = false;
            ArayuzuGuncelle();
        }

        private void AltHudKonumlandir()
        {
            if (pnlHarita == null) return;
            int pw = pnlHarita.ClientSize.Width;
            int ph = pnlHarita.ClientSize.Height;
            if (pw <= 0 || ph <= 0) return;

            if (altHud != null)
            {
                altHud.Bounds = new Rectangle(0, Math.Max(0, ph - altHud.Height), pw, altHud.Height);
                altHud.Visible = true;
                altHud.BringToFront();
                altHud.Invalidate();
            }
            if (mutlulukRozeti != null)
            {
                mutlulukRozeti.Location = new Point(Math.Max(12, (pw - mutlulukRozeti.Width) / 2), 10);
                mutlulukRozeti.Visible = true;
                mutlulukRozeti.BringToFront();
            }
        }

        private void pnlHarita_ResizeModernHud(object sender, EventArgs e)
        {
            AltHudKonumlandir();
            if (lblUstModBanner != null && lblUstModBanner.Visible)
            {
                lblUstModBanner.Location = new Point(Math.Max(12, (pnlHarita.Width - lblUstModBanner.Width) / 2), 10);
            }
            if (kategoriMenu != null && kategoriMenu.Visible && !string.IsNullOrEmpty(acikAltMenuKategoriId))
            {
                KategoriAltMenuKonumlandir(acikAltMenuKategoriId);
            }
            if (pnlSeciliBinaKarti != null)
            {
                pnlSeciliBinaKarti.Location = new Point(Math.Max(12, pnlHarita.Width - pnlSeciliBinaKarti.Width - 12), 54);
            }
        }

        private void FormAnaSehir_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.R)
            {
                string[] yonAdlari = { "Alt-Sol ↙", "Alt-Sağ ↘", "Üst-Sağ ↗", "Üst-Sol ↖" };
                // Bank veya biçilmiş çalı için 4 yönlü çevirme ve kenara yaslama (R tuşu)
                if (aktifInsaTuru == "PEYZAJ_BANK" || aktifInsaTuru == "PEYZAJ_CIT_CALI")
                {
                    peyzajYonNo = (peyzajYonNo + 1) % 4;
                    ModBannerGuncelle("İnşa Modu: " + AracTurkceAdi(aktifInsaTuru) + " — Yön: " + yonAdlari[peyzajYonNo] + " · Çevirmek için R · Çıkış: ESC");
                    pnlHarita.Invalidate();
                    return;
                }
                Yapi secili = (seciliSatir >= 0 && seciliSutun >= 0) ? motor.HaritaHucresiGetir(seciliSatir, seciliSutun) : null;
                if (secili is PeyzajSusu)
                {
                    secili.YonNo = (secili.YonNo + 1) % 4;
                    secili.YatayAynaliMi = (secili.YonNo == 1 || secili.YonNo == 3);
                    pnlHarita.Invalidate();
                    return;
                }
            }
            if (e.KeyCode == Keys.Escape)
            {
                EscTusunuIsle();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.O)
            {
                VeriKatmaniDegistir();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Z)
            {
                BolgeAraciDegistir();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.P)
            {
                PluginBinaSec();
                e.Handled = true;
            }
        }

        public void EscTusunuIsle()
        {
            bool altMenuAcik = (kategoriMenu != null && kategoriMenu.Visible);
            if (!string.IsNullOrEmpty(aktifInsaTuru) || altMenuAcik)
            {
                aktifInsaTuru = null;
                acikAltMenuKategoriId = null;
                if (kategoriMenu != null) kategoriMenu.Visible = false;
                if (pnlKategoriAltMenu != null) pnlKategoriAltMenu.Visible = false;
                if (altHud != null) altHud.AktifKategoriId = null;
                ModBannerGuncelle(null);
                ArayuzuGuncelle();
                return;
            }

            EscMenusunuAc();
        }

        public void GelistiriciZamanHilesiAc()
        {
            if (!FormZamanHilesi.YetkiliMi()) return;

            int oncekiHiz = motor.OyunHizi;
            motor.OyunHiziAyarla(0);

            using (FormZamanHilesi dlg = new FormZamanHilesi(motor))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    motor.ZamanaAtla(
                        dlg.HedefTarih,
                        dlg.HedefSaat,
                        dlg.HedefDakika,
                        dlg.OzelHavaKullan,
                        dlg.SeciliHava);
                }
            }

            motor.OyunHiziAyarla(oncekiHiz);
            mevcutOyunHizi = motor.OyunHizi;
            ArayuzuGuncelle();
            pnlHarita.Invalidate();
        }

        private void EscMenusunuAc()
        {
            int oncekiHiz = motor.OyunHizi;
            motor.OyunHiziAyarla(0);

            using (FormEscMenu esc = new FormEscMenu(true))
            {
                esc.ShowDialog(this);

                if (esc.Sonuc == EscMenuSonucu.Kaydet)
                {
                    btnKaydet_Click(this, EventArgs.Empty);
                    motor.OyunHiziAyarla(oncekiHiz);
                    mevcutOyunHizi = motor.OyunHizi;
                    ArayuzuGuncelle();
                }
                else if (esc.Sonuc == EscMenuSonucu.Yukle)
                {
                    btnYukle_Click(this, EventArgs.Empty);
                    mevcutOyunHizi = motor.OyunHizi;
                    ArayuzuGuncelle();
                }
                else if (esc.Sonuc == EscMenuSonucu.AnaMenuyeDon)
                {
                    if (OyunMesaj.OnaySor(this,
                        "Ana menüye dönmek istiyor musunuz?\r\nKaydedilmemiş ilerleme kaybolabilir.",
                        "Ana Menüye Dön",
                        "Evet, Dön",
                        "Vazgeç"))
                    {
                        this.Close();
                        return;
                    }
                    motor.OyunHiziAyarla(oncekiHiz);
                    mevcutOyunHizi = motor.OyunHizi;
                    ArayuzuGuncelle();
                }
                else
                {
                    motor.OyunHiziAyarla(oncekiHiz);
                    mevcutOyunHizi = motor.OyunHizi;
                    ArayuzuGuncelle();
                }
            }
        }

        private void ModBannerGuncelle(string metin)
        {
            if (lblUstModBanner != null)
            {
                lblUstModBanner.Visible = false;
            }
        }

        private void AltHud_KategoriSecildi(string kategoriId)
        {
            if (string.IsNullOrEmpty(kategoriId))
            {
                acikAltMenuKategoriId = null;
                if (kategoriMenu != null) kategoriMenu.Visible = false;
                if (pnlKategoriAltMenu != null) pnlKategoriAltMenu.Visible = false;
                return;
            }

            acikAltMenuKategoriId = kategoriId;
            var ogeler = new System.Collections.Generic.List<AltMenuOge>();

            void Ekle(string kod, string baslik, string altYazi, Color vurgu, bool eylemMi)
            {
                ogeler.Add(new AltMenuOge
                {
                    Kod = kod,
                    Baslik = baslik,
                    AltYazi = altYazi,
                    Vurgu = vurgu,
                    EylemMi = eylemMi,
                    SeciliMi = (!eylemMi && aktifInsaTuru == kod)
                });
            }

            if (kategoriId == "KAT_YOL")
            {
                Ekle("YOL_TEK", "Tek Şerit", "80 ₺", Color.FromArgb(148, 163, 184), false);
                Ekle("YOL_CIFT", "Bulvar", "160 ₺", Color.FromArgb(250, 204, 21), false);
                Ekle("YOL_YON_CIFT", "Çift Yön", "İşaret", Color.FromArgb(203, 213, 225), false);
                Ekle("YOL_YON_KUZEY", "Kuzey ↑", "Tek Yön", Color.FromArgb(56, 189, 248), false);
                Ekle("YOL_YON_GUNEY", "Güney ↓", "Tek Yön", Color.FromArgb(56, 189, 248), false);
                Ekle("YOL_YON_DOGU", "Doğu →", "Tek Yön", Color.FromArgb(56, 189, 248), false);
                Ekle("YOL_YON_BATI", "Batı ←", "Tek Yön", Color.FromArgb(56, 189, 248), false);
            }
            else if (kategoriId == "KAT_KONUT")
            {
                Ekle("ALT_KONUT_EV", "Müstakil Evler", "4 Tarz ▸", Color.FromArgb(56, 189, 248), true);
                Ekle("ALT_KONUT_APT", "Apartmanlar", "4 Tarz ▸", Color.FromArgb(52, 211, 153), true);
                Ekle("ALT_KONUT_KULE", "Gökdelenler", "6 Tarz ▸", Color.FromArgb(129, 140, 248), true);
                Ekle("AVM", "AVM", "1350 ₺ · 3×2", Color.FromArgb(236, 72, 153), false);
            }
            else if (kategoriId == "KAT_KONUT_EV")
            {
                Ekle("ALT_KONUT_GERI", "← Geri", "Konutlar", Color.FromArgb(148, 163, 184), true);
                Ekle("EV_1", "Eko Ev", "550 ₺ · 1×1", Color.FromArgb(56, 189, 248), false);
                Ekle("EV_2", "Havuzlu Villa", "550 ₺ · 1×1", Color.FromArgb(14, 165, 233), false);
                Ekle("EV_3", "Kır Evi", "550 ₺ · 1×1", Color.FromArgb(96, 165, 250), false);
                Ekle("EV_4", "Kiremitli Ev", "550 ₺ · 1×1", Color.FromArgb(245, 158, 11), false);
            }
            else if (kategoriId == "KAT_KONUT_APT")
            {
                Ekle("ALT_KONUT_GERI", "← Geri", "Konutlar", Color.FromArgb(148, 163, 184), true);
                Ekle("APT_1", "Yeşil Apt.", "950 ₺ · 2×1", Color.FromArgb(52, 211, 153), false);
                Ekle("APT_2", "İkiz Apartman", "950 ₺ · 2×1", Color.FromArgb(250, 204, 21), false);
                Ekle("APT_3", "Kafeli Apt.", "950 ₺ · 2×1", Color.FromArgb(251, 146, 60), false);
                Ekle("APT_4", "Tuğlalı Apt.", "950 ₺ · 2×1", Color.FromArgb(239, 68, 68), false);
            }
            else if (kategoriId == "KAT_KONUT_KULE")
            {
                Ekle("ALT_KONUT_GERI", "← Geri", "Konutlar", Color.FromArgb(148, 163, 184), true);
                Ekle("KULE_1", "Cam Kule", "1600 ₺ · 2×2", Color.FromArgb(99, 102, 241), false);
                Ekle("KULE_2", "Art-Deco Kule", "1600 ₺ · 2×2", Color.FromArgb(234, 179, 8), false);
                Ekle("KULE_3", "Siber Kule", "1600 ₺ · 2×2", Color.FromArgb(6, 182, 212), false);
                Ekle("KULE_4", "Bronz Rezidans", "1600 ₺ · 2×2", Color.FromArgb(217, 119, 6), false);
                Ekle("KULE_5", "Burgu Kule", "1600 ₺ · 2×2", Color.FromArgb(168, 85, 247), false);
                Ekle("KULE_6", "Helipad Kule", "1600 ₺ · 2×2", Color.FromArgb(59, 130, 246), false);
            }
            else if (kategoriId == "KAT_ALTYAPI")
            {
                string sebMaliyet = motor.SebekeSeviyesi < 6
                    ? string.Format("Sv.{0}→{1} · {2:F0} ₺", motor.SebekeSeviyesi, motor.SebekeSeviyesi + 1, motor.SebekeYukseltmeMaliyetiHesapla())
                    : "Maks. Sv.6";
                Ekle("SEBEKE_YUKSELT", "Şebeke", sebMaliyet, Color.FromArgb(56, 189, 248), true);
                Ekle("BORU", "Boru Hattı", "25 ₺ / kare", Color.FromArgb(56, 189, 248), false);
                Ekle("SU_POMPASI", "Su Pompası", "600 ₺ · 1×1", Color.FromArgb(14, 165, 233), false);
                Ekle("TRAFO", "Trafo Merkezi", "750 ₺ · 2×2", Color.FromArgb(59, 130, 246), false);
                Ekle("TURBIN", "Türbin", "650 ₺ · 1×1", Color.FromArgb(94, 234, 212), false);
                Ekle("DONUSUM", "Dönüşüm", "800 ₺ · 2×2", Color.FromArgb(74, 222, 128), false);
            }
            else if (kategoriId == "KAT_TICARET")
            {
                Ekle("TICARET", "Ticarethane", "520 ₺ · 1×1", Color.FromArgb(56, 189, 248), false);
                Ekle("IS_MERKEZI", "İş Merkezi", "1450 ₺ · 2×2", Color.FromArgb(96, 165, 250), false);
            }
            else if (kategoriId == "FABRIKA")
            {
                Ekle("ATOLYE", "Atölye", "780 ₺ · 2×2", Color.FromArgb(251, 191, 36), false);
                Ekle("FABRIKA", "Fabrika", "1100 ₺ · 3×3", Color.FromArgb(251, 146, 60), false);
            }
            else if (kategoriId == "KAT_PEYZAJ")
            {
                Ekle("PEYZAJ_FIDAN", "Genç Fidan", "50 ₺ · 1×1", Color.FromArgb(74, 222, 128), false);
                Ekle("PEYZAJ_KIRAZ", "Kiraz Ağacı", "95 ₺ · 1×1", Color.FromArgb(244, 114, 182), false);
                Ekle("PEYZAJ_PALMIYE", "Palmiye", "110 ₺ · 1×1", Color.FromArgb(52, 211, 153), false);
                Ekle("PEYZAJ_CIT_CALI", "Çit Çalı", "40 ₺ · 1×1", Color.FromArgb(132, 204, 22), false);
                Ekle("PEYZAJ_CICEKLI_CALI", "Çiçekli Çalı", "55 ₺ · 1×1", Color.FromArgb(232, 121, 249), false);
                Ekle("PEYZAJ_BANK", "Park Bankı", "65 ₺ · 1×1", Color.FromArgb(217, 119, 6), false);
                Ekle("PEYZAJ_LAMBA", "Sokak Lambası", "60 ₺ · 1×1", Color.FromArgb(250, 204, 21), false);
                Ekle("PEYZAJ_HIDRANT", "Yangın Hidrantı", "45 ₺ · 1×1", Color.FromArgb(239, 68, 68), false);
            }
            else if (kategoriId == "KAT_GUVENLIK")
            {
                Ekle("POLIS", "Polis", "950 ₺ · 2×2", Color.FromArgb(96, 165, 250), false);
                Ekle("ITFAIYE", "İtfaiye", "900 ₺ · 2×2", Color.FromArgb(248, 113, 113), false);
                Ekle("ASKERI", "Askeri Üs", "1600 ₺ · 3×3", Color.FromArgb(74, 222, 128), false);
                Ekle("GUVENLIK_TEST", "Olay Test", "Hırsız / Yangın", Color.FromArgb(251, 191, 36), true);
            }

            if (kategoriMenu != null)
            {
                kategoriMenu.OgeleriAyarla(ogeler, Math.Max(320, pnlHarita.ClientSize.Width - 20));
                KategoriAltMenuKonumlandir(kategoriId);
                kategoriMenu.Visible = true;
                kategoriMenu.BringToFront();
            }
        }

        private void KategoriMenu_OgeTiklandi(AltMenuOge oge)
        {
            if (oge == null) return;
            if (oge.EylemMi)
            {
                AltHud_EylemTiklandi(oge.Kod);
                if (acikAltMenuKategoriId != null && kategoriMenu != null && kategoriMenu.Visible)
                {
                    AltHud_KategoriSecildi(acikAltMenuKategoriId);
                }
            }
            else
            {
                altMenuIcindenSecildi = true;
                try
                {
                    AltHud_AracSecildi(oge.Kod);
                }
                finally
                {
                    altMenuIcindenSecildi = false;
                }
                if (kategoriMenu != null)
                {
                    kategoriMenu.SeciliGuncelle(aktifInsaTuru);
                }
            }
        }

        private void KategoriAltMenuKonumlandir(string kategoriId)
        {
            if (kategoriMenu == null || altHud == null) return;
            kategoriMenu.YerlesimiHesapla(Math.Max(320, pnlHarita.ClientSize.Width - 20));

            Point hudMerkez = altHud.KategoriMerkezEkranda(kategoriId);
            Point ekranKonum = altHud.PointToScreen(hudMerkez);
            Point haritaKonum = pnlHarita.PointToClient(ekranKonum);

            int sol = haritaKonum.X - kategoriMenu.Width / 2;
            if (sol < 10) sol = 10;
            if (sol + kategoriMenu.Width > pnlHarita.ClientSize.Width - 10)
            {
                sol = Math.Max(10, pnlHarita.ClientSize.Width - kategoriMenu.Width - 10);
            }
            int altOffset = (altHud.Parent == pnlHarita) ? altHud.Height + 6 : 10;
            kategoriMenu.Location = new Point(sol, Math.Max(10, pnlHarita.ClientSize.Height - kategoriMenu.Height - altOffset));
        }

        private int AltMenuKartiEkle(string kod, string baslik, string altYazi, Color vurgu, int x, bool eylemMi)
        {
            Button btn = new Button();
            bool secili = (!eylemMi && aktifInsaTuru == kod);
            btn.BackColor = secili ? Color.FromArgb(20, 83, 102) : Color.FromArgb(26, 42, 56);
            btn.ForeColor = Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = secili ? Color.FromArgb(94, 234, 212) : vurgu;
            btn.FlatAppearance.BorderSize = secili ? 2 : 1;
            btn.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            btn.Size = new Size(152, 46);
            btn.Location = new Point(x, 8);
            btn.Text = baslik + "\r\n" + altYazi;
            btn.Cursor = Cursors.Hand;
            btn.UseVisualStyleBackColor = false;
            btn.Tag = kod;

            if (eylemMi)
            {
                btn.Click += new EventHandler(AltMenuEylem_Click);
            }
            else
            {
                btn.Click += new EventHandler(AltMenuArac_Click);
            }

            pnlKategoriAltMenu.Controls.Add(btn);
            return x + btn.Width + 8;
        }

        private void AltMenuArac_Click(object sender, EventArgs e)
        {
            Button b = (Button)sender;
            string kod = b.Tag.ToString();
            altMenuIcindenSecildi = true;
            try
            {
                AltHud_AracSecildi(kod);
            }
            finally
            {
                altMenuIcindenSecildi = false;
            }
            if (altHud != null && !string.IsNullOrEmpty(altHud.AktifKategoriId))
            {
                AltHud_KategoriSecildi(altHud.AktifKategoriId);
            }
        }

        private void AltMenuEylem_Click(object sender, EventArgs e)
        {
            Button b = (Button)sender;
            AltHud_EylemTiklandi(b.Tag.ToString());
        }

        private string AracTurkceAdi(string kod)
        {
            switch (kod)
            {
                case "EV": case "EV_1": return "Eko Ev (550 EcoTL)";
                case "EV_2": return "Havuzlu Villa (550 EcoTL)";
                case "EV_3": return "Kır Evi (550 EcoTL)";
                case "EV_4": return "Kiremitli Ev (550 EcoTL)";
                case "APARTMAN": case "APT_1": return "Yeşil Apartman (950 EcoTL)";
                case "APT_2": return "İkiz Apartman (950 EcoTL)";
                case "APT_3": return "Kafeli Apartman (950 EcoTL)";
                case "APT_4": return "Tuğlalı Apartman (950 EcoTL)";
                case "GOKDELEN": case "KULE_1": return "Cam Kule (1600 EcoTL)";
                case "KULE_2": return "Art-Deco Kule (1600 EcoTL)";
                case "KULE_3": return "Siber Kule (1600 EcoTL)";
                case "KULE_4": return "Bronz Rezidans (1600 EcoTL)";
                case "KULE_5": return "Burgu Kule (1600 EcoTL)";
                case "KULE_6": return "Helipad Kule (1600 EcoTL)";
                case "AVM": return "Alışveriş Merkezi (1350 EcoTL)";
                case "OKUL": return "Okul & Sağlık (1100 EcoTL)";
                case "PARK": return "Sosyal Yaşam Parkı (400 EcoTL)";
                case "DONUSUM": return "Geri Dönüşüm (800 EcoTL)";
                case "SU_POMPASI": return "Su Pompa İstasyonu (600 EcoTL)";
                case "TRAFO": return "Trafo Merkezi (750 EcoTL)";
                case "PEYZAJ_FIDAN": return "Genç Fidan (50 EcoTL)";
                case "PEYZAJ_KIRAZ": return "Kiraz Ağacı (95 EcoTL)";
                case "PEYZAJ_PALMIYE": return "Palmiye Ağacı (110 EcoTL)";
                case "PEYZAJ_CIT_CALI": return "Çit Çalı (40 EcoTL)";
                case "PEYZAJ_CICEKLI_CALI": return "Çiçekli Çalı (55 EcoTL)";
                case "PEYZAJ_BANK": return "Park Bankı (65 EcoTL)";
                case "PEYZAJ_LAMBA": return "Sokak Lambası (60 EcoTL)";
                case "PEYZAJ_HIDRANT": return "Yangın Hidrantı (45 EcoTL)";
                case "TURBIN": return "Rüzgar Türbini (650 EcoTL — Yükseklerde güçlü rüzgar!)";
                case "TICARET": return "Ticarethane (520 EcoTL)";
                case "IS_MERKEZI": return "İş Merkezi (1450 EcoTL)";
                case "ATOLYE": return "Sanayi Atölyesi (780 EcoTL)";
                case "FABRIKA": return "Büyük Fabrika (1100 EcoTL)";
                case "POLIS": return "Polis Merkezi (1000 EcoTL)";
                case "ITFAIYE": return "İtfaiye Merkezi (900 EcoTL)";
                case "ASKERI": return "Askeri Komutanlık (1500 EcoTL)";
                default: return kod;
            }
        }

        private void AltHud_AracSecildi(string kod)
        {
            if (kod == "INCELE")
            {
                aktifInsaTuru = null;
                acikAltMenuKategoriId = null;
                if (kategoriMenu != null) kategoriMenu.Visible = false;
                if (pnlKategoriAltMenu != null) pnlKategoriAltMenu.Visible = false;
                ModBannerGuncelle(null);
                ArayuzuGuncelle();
                return;
            }

            if (kod == "FABRIKA" && !altMenuIcindenSecildi)
            {
                if (kategoriMenu != null && kategoriMenu.Visible && acikAltMenuKategoriId == "FABRIKA")
                {
                    kategoriMenu.Visible = false;
                    acikAltMenuKategoriId = null;
                    if (altHud != null) altHud.AktifKategoriId = null;
                }
                else
                {
                    if (altHud != null) altHud.AktifKategoriId = "FABRIKA";
                    AltHud_KategoriSecildi("FABRIKA");
                }
                ArayuzuGuncelle();
                return;
            }

            aktifInsaTuru = kod;
            if (kod == "SIL")
            {
                acikAltMenuKategoriId = null;
                if (kategoriMenu != null) kategoriMenu.Visible = false;
                if (pnlKategoriAltMenu != null) pnlKategoriAltMenu.Visible = false;
                ModBannerGuncelle("Yık / Kaldır Modu: Silmek istediğiniz bina veya yola tıklayın (%100 iade) · Çıkış: ESC");
            }
            else if (kod == "YOL_CIFT")
            {
                ModBannerGuncelle("Çift Şeritli Bulvar: Sağ tık basılı tutup düz hat boyunca sürükleyin · Çıkış: ESC");
            }
            else if (kod == "YOL_TEK")
            {
                ModBannerGuncelle("Tek Şeritli Yol: Sağ tık basılı tutup düz hat boyunca sürükleyin · Çıkış: ESC");
            }
            else if (kod == "BORU")
            {
                ModBannerGuncelle("Boru Hattı Modu (3 kare genişlik): Sol tık veya sağ tıkla düz hat sürükleyin · Gizlemek için ESC");
            }
            else if (kod != null && kod.StartsWith("YOL_YON_"))
            {
                string yonAd = kod == "YOL_YON_KUZEY" ? "Kuzey ↑"
                    : (kod == "YOL_YON_GUNEY" ? "Güney ↓"
                    : (kod == "YOL_YON_DOGU" ? "Doğu →"
                    : (kod == "YOL_YON_BATI" ? "Batı ←" : "Çift Yönlü")));
                ModBannerGuncelle("Yön İşareti (" + yonAd + "): Tek şeritli bir yol hücresine sol tıklayın · Çıkış: ESC");
            }
            else if (kod == "PEYZAJ_BANK" || kod == "PEYZAJ_CIT_CALI")
            {
                string[] yonAdlari = { "Alt-Sol ↙", "Alt-Sağ ↘", "Üst-Sağ ↗", "Üst-Sol ↖" };
                ModBannerGuncelle("İnşa Modu: " + AracTurkceAdi(kod) + " — Yön: " + yonAdlari[peyzajYonNo % 4] + " · Çevirmek için R · Çıkış: ESC");
            }
            else
            {
                if (kod == "OKUL" || kod == "PARK")
                {
                    acikAltMenuKategoriId = null;
                    if (kategoriMenu != null) kategoriMenu.Visible = false;
                    if (pnlKategoriAltMenu != null) pnlKategoriAltMenu.Visible = false;
                }
                ModBannerGuncelle("İnşa Modu: " + AracTurkceAdi(kod) + " — Sağ tık basılı sürükle: NxM parsel çiz · Tek sol tık: varsayılan boyut · Çıkış: ESC");
            }
            ArayuzuGuncelle();
        }

        private void AltHud_EylemTiklandi(string eylem)
        {
            if (eylem == "ALT_KONUT_EV") { AltHud_KategoriSecildi("KAT_KONUT_EV"); return; }
            if (eylem == "ALT_KONUT_APT") { AltHud_KategoriSecildi("KAT_KONUT_APT"); return; }
            if (eylem == "ALT_KONUT_KULE") { AltHud_KategoriSecildi("KAT_KONUT_KULE"); return; }
            if (eylem == "ALT_KONUT_GERI") { AltHud_KategoriSecildi("KAT_KONUT"); return; }
            if (eylem == "HIZ_0" || eylem == "HIZ_1" || eylem == "HIZ_2" || eylem == "HIZ_3")
            {
                int yeniHiz = 1;
                if (eylem == "HIZ_0") yeniHiz = 0;
                else if (eylem == "HIZ_1") yeniHiz = 1;
                else if (eylem == "HIZ_2") yeniHiz = 2;
                else if (eylem == "HIZ_3") yeniHiz = 3;

                if (tmrOtoSim.Enabled) tmrOtoSim.Stop();
                motor.OyunHiziAyarla(yeniHiz);
                mevcutOyunHizi = motor.OyunHizi;
                ArayuzuGuncelle();
            }
            else if (eylem == "OTOSIM")
            {
                if (tmrOtoSim.Enabled) tmrOtoSim.Stop();
                int yeniHiz = motor.DuraklatildiMi ? 1 : 0;
                motor.OyunHiziAyarla(yeniHiz);
                mevcutOyunHizi = motor.OyunHizi;
                ArayuzuGuncelle();
            }
            else if (eylem == "SONRAKI_TUR")
            {
                btnSonrakiTur_Click(this, EventArgs.Empty);
            }
            else if (eylem == "SEBEKE_YUKSELT")
            {
                btnSebekeYukselt_Click(this, EventArgs.Empty);
            }
            else if (eylem == "GUVENLIK_TEST")
            {
                btnGuvenlikTest_Click(this, EventArgs.Empty);
            }
            else if (eylem == "EKONOMI")
            {
                btnEkonomiForm_Click(this, EventArgs.Empty);
            }
            else if (eylem == "ODEME")
            {
                btnSanalOdemeForm_Click(this, EventArgs.Empty);
            }
            else if (eylem == "ANALIZ")
            {
                btnSorguForm_Click(this, EventArgs.Empty);
            }
            else if (eylem == "YOLHARITASI")
            {
                btnEkipYolHaritasi_Click(this, EventArgs.Empty);
            }
            else if (eylem == "GUNZAMANI")
            {
                btnGunZamani_Click(this, EventArgs.Empty);
            }
            else if (eylem == "KAYDET")
            {
                btnKaydet_Click(this, EventArgs.Empty);
            }
            else if (eylem == "YUKLE")
            {
                btnYukle_Click(this, EventArgs.Empty);
            }
            else if (eylem == "SAGPANEL" || eylem == "BINAKARTI")
            {
                if (pnlSeciliBinaKarti != null)
                {
                    pnlSeciliBinaKarti.Visible = !pnlSeciliBinaKarti.Visible;
                    if (pnlSeciliBinaKarti.Visible) pnlSeciliBinaKarti.BringToFront();
                }
                ArayuzuGuncelle();
            }
        }

        private void SolVeSagPanelGizlemeKontrolleriniOlustur()
        {
            // Sol panel açıkken sağ üst köşede küçük "◀" gizleme ikonu
            btnSolPanelGizle = new Button();
            btnSolPanelGizle.BackColor = Color.FromArgb(30, 41, 59);
            btnSolPanelGizle.FlatStyle = FlatStyle.Flat;
            btnSolPanelGizle.FlatAppearance.BorderColor = Color.FromArgb(94, 234, 212);
            btnSolPanelGizle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            btnSolPanelGizle.ForeColor = Color.White;
            btnSolPanelGizle.Size = new Size(26, 22);
            btnSolPanelGizle.Location = new Point(pnlSolInsa.Width - 32, 4);
            btnSolPanelGizle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSolPanelGizle.Text = "◀";
            btnSolPanelGizle.Cursor = Cursors.Hand;
            btnSolPanelGizle.UseVisualStyleBackColor = false;
            btnSolPanelGizle.Click += new EventHandler(btnSolPanelGizle_Click);
            pnlSolInsa.Controls.Add(btnSolPanelGizle);
            btnSolPanelGizle.BringToFront();

            // Sol panel gizliyken haritanın sol kenarında küçük "▶" açma ikonu
            btnSolPanelAc = new Button();
            btnSolPanelAc.BackColor = Color.FromArgb(20, 42, 54);
            btnSolPanelAc.FlatStyle = FlatStyle.Flat;
            btnSolPanelAc.FlatAppearance.BorderColor = Color.FromArgb(94, 234, 212);
            btnSolPanelAc.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnSolPanelAc.ForeColor = Color.White;
            btnSolPanelAc.Size = new Size(28, 44);
            btnSolPanelAc.Location = new Point(0, 50);
            btnSolPanelAc.Text = "▶";
            btnSolPanelAc.Cursor = Cursors.Hand;
            btnSolPanelAc.Visible = false;
            btnSolPanelAc.UseVisualStyleBackColor = false;
            btnSolPanelAc.Click += new EventHandler(btnSolPanelAc_Click);
            pnlHarita.Controls.Add(btnSolPanelAc);
            btnSolPanelAc.BringToFront();

            // Sağ panel açıkken sol üst köşede küçük "▶" gizleme ikonu
            btnSagPanelGizle = new Button();
            btnSagPanelGizle.BackColor = Color.FromArgb(30, 41, 59);
            btnSagPanelGizle.FlatStyle = FlatStyle.Flat;
            btnSagPanelGizle.FlatAppearance.BorderColor = Color.FromArgb(94, 234, 212);
            btnSagPanelGizle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            btnSagPanelGizle.ForeColor = Color.White;
            btnSagPanelGizle.Size = new Size(26, 22);
            btnSagPanelGizle.Location = new Point(4, 4);
            btnSagPanelGizle.Text = "▶";
            btnSagPanelGizle.Cursor = Cursors.Hand;
            btnSagPanelGizle.UseVisualStyleBackColor = false;
            btnSagPanelGizle.Click += new EventHandler(btnSagPanelGizle_Click);
            pnlSagKontrol.Controls.Add(btnSagPanelGizle);
            btnSagPanelGizle.BringToFront();

            // Sağ panel gizliyken haritanın sağ kenarında küçük "◀" açma ikonu
            btnSagPanelAc = new Button();
            btnSagPanelAc.BackColor = Color.FromArgb(20, 42, 54);
            btnSagPanelAc.FlatStyle = FlatStyle.Flat;
            btnSagPanelAc.FlatAppearance.BorderColor = Color.FromArgb(94, 234, 212);
            btnSagPanelAc.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnSagPanelAc.ForeColor = Color.White;
            btnSagPanelAc.Size = new Size(28, 44);
            btnSagPanelAc.Location = new Point(pnlHarita.Width - 28, 66);
            btnSagPanelAc.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSagPanelAc.Text = "◀";
            btnSagPanelAc.Cursor = Cursors.Hand;
            btnSagPanelAc.Visible = false;
            btnSagPanelAc.UseVisualStyleBackColor = false;
            btnSagPanelAc.Click += new EventHandler(btnSagPanelAc_Click);
            pnlHarita.Controls.Add(btnSagPanelAc);
            btnSagPanelAc.BringToFront();
        }

        private void btnSolPanelGizle_Click(object sender, EventArgs e)
        {
            pnlSolInsa.Visible = false;
            btnSolPanelAc.Visible = true;
            pnlHarita.Invalidate();
        }

        private void btnSolPanelAc_Click(object sender, EventArgs e)
        {
            pnlSolInsa.Visible = true;
            btnSolPanelAc.Visible = false;
            pnlHarita.Invalidate();
        }

        private void btnSagPanelGizle_Click(object sender, EventArgs e)
        {
            pnlSagKontrol.Visible = false;
            if (btnSagPanelAc != null) btnSagPanelAc.Visible = false;
            ArayuzuGuncelle();
        }

        private void btnSagPanelAc_Click(object sender, EventArgs e)
        {
            // Eski beyaz sağ panel kalıcı olarak gizli tutulur; yerine yüzer koyu bina kartı açılır.
            pnlSagKontrol.Visible = false;
            if (btnSagPanelAc != null) btnSagPanelAc.Visible = false;
            if (pnlSeciliBinaKarti != null)
            {
                pnlSeciliBinaKarti.Visible = true;
                pnlSeciliBinaKarti.BringToFront();
            }
            ArayuzuGuncelle();
        }

        private void UstYardimciButonlariOlustur()
        {
            btnGunZamani = new Button();
            btnGunZamani.BackColor = Color.FromArgb(44, 62, 80);
            btnGunZamani.FlatStyle = FlatStyle.Flat;
            btnGunZamani.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btnGunZamani.ForeColor = Color.FromArgb(253, 224, 71);
            btnGunZamani.Size = new Size(92, 30);
            btnGunZamani.Location = new Point(btnSebekeYukselt.Left - 270, 11);
            btnGunZamani.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnGunZamani.Text = "Gündüz";
            btnGunZamani.UseVisualStyleBackColor = false;
            btnGunZamani.Click += new EventHandler(btnGunZamani_Click);

            btnKaydet = new Button();
            btnKaydet.BackColor = Color.FromArgb(22, 160, 133);
            btnKaydet.FlatStyle = FlatStyle.Flat;
            btnKaydet.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btnKaydet.ForeColor = Color.White;
            btnKaydet.Size = new Size(80, 30);
            btnKaydet.Location = new Point(btnSebekeYukselt.Left - 172, 11);
            btnKaydet.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnKaydet.Text = "Kaydet";
            btnKaydet.UseVisualStyleBackColor = false;
            btnKaydet.Click += new EventHandler(btnKaydet_Click);

            btnYukle = new Button();
            btnYukle.BackColor = Color.FromArgb(52, 73, 94);
            btnYukle.FlatStyle = FlatStyle.Flat;
            btnYukle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btnYukle.ForeColor = Color.White;
            btnYukle.Size = new Size(80, 30);
            btnYukle.Location = new Point(btnSebekeYukselt.Left - 86, 11);
            btnYukle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnYukle.Text = "Yükle";
            btnYukle.UseVisualStyleBackColor = false;
            btnYukle.Click += new EventHandler(btnYukle_Click);

            btnVeriKatmani = new Button();
            btnVeriKatmani.BackColor = Color.FromArgb(30, 58, 95);
            btnVeriKatmani.FlatStyle = FlatStyle.Flat;
            btnVeriKatmani.FlatAppearance.BorderColor = Color.FromArgb(125, 211, 252);
            btnVeriKatmani.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btnVeriKatmani.ForeColor = Color.FromArgb(186, 230, 253);
            btnVeriKatmani.Size = new Size(100, 30);
            btnVeriKatmani.Location = new Point(100, 6);
            btnVeriKatmani.Text = "Katman [O]";
            btnVeriKatmani.Cursor = Cursors.Hand;
            btnVeriKatmani.UseVisualStyleBackColor = false;
            btnVeriKatmani.Click += new EventHandler(btnVeriKatmani_Click);

            btnBolgeAraci = new Button();
            btnBolgeAraci.BackColor = Color.FromArgb(20, 83, 45);
            btnBolgeAraci.FlatStyle = FlatStyle.Flat;
            btnBolgeAraci.FlatAppearance.BorderColor = Color.FromArgb(134, 239, 172);
            btnBolgeAraci.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btnBolgeAraci.ForeColor = Color.FromArgb(187, 247, 208);
            btnBolgeAraci.Size = new Size(88, 30);
            btnBolgeAraci.Location = new Point(6, 6);
            btnBolgeAraci.Text = "Bölge [Z]";
            btnBolgeAraci.Cursor = Cursors.Hand;
            btnBolgeAraci.UseVisualStyleBackColor = false;
            btnBolgeAraci.Click += new EventHandler(btnBolgeAraci_Click);

            btnPluginBina = new Button();
            btnPluginBina.BackColor = Color.FromArgb(88, 28, 135);
            btnPluginBina.FlatStyle = FlatStyle.Flat;
            btnPluginBina.FlatAppearance.BorderColor = Color.FromArgb(216, 180, 254);
            btnPluginBina.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btnPluginBina.ForeColor = Color.FromArgb(243, 232, 255);
            btnPluginBina.Size = new Size(84, 30);
            btnPluginBina.Location = new Point(206, 6);
            btnPluginBina.Text = "Mod [P]";
            btnPluginBina.Cursor = Cursors.Hand;
            btnPluginBina.UseVisualStyleBackColor = false;
            btnPluginBina.Click += new EventHandler(btnPluginBina_Click);

            // Eski üst hızlı araç çubuğu gizli (Bölge [Z], Katman [O], Mod [P] kaldırıldı)
            pnlHizliAraclar = new Panel();
            pnlHizliAraclar.Size = new Size(296, 42);
            pnlHizliAraclar.Visible = false;

            // Eski dikdörtgen Label yerine tarih/saat doğrudan pnlHarita_Paint içinde yuvarlak cam kapsül çizilir
            lblUstZaman = new Label();
            lblUstZaman.Visible = false;

            // Haritanın tam orta üst noktasında tek dinamik mutluluk emojisi rozeti
            mutlulukRozeti = new MutlulukRozetiKontrolu();
            mutlulukRozeti.Size = new Size(56, 56);
            mutlulukRozeti.Location = new Point(Math.Max(12, (pnlHarita.Width - mutlulukRozeti.Width) / 2), 10);
            mutlulukRozeti.Anchor = AnchorStyles.Top;
            mutlulukRozeti.MutlulukGuncelle(motor.Mutluluk);
            pnlHarita.Controls.Add(mutlulukRozeti);
            mutlulukRozeti.BringToFront();
            pnlHarita.Resize += (s, ev) =>
            {
                if (mutlulukRozeti != null)
                {
                    mutlulukRozeti.Left = Math.Max(12, (pnlHarita.Width - mutlulukRozeti.Width) / 2);
                }
            };

            pnlKaynakCubugu.Controls.Add(btnGunZamani);
            pnlKaynakCubugu.Controls.Add(btnKaydet);
            pnlKaynakCubugu.Controls.Add(btnYukle);
        }

        private void btnPluginBina_Click(object sender, EventArgs e)
        {
            PluginBinaSec();
        }

        private void PluginBinaSec()
        {
            var liste = PluginKatalogu.Tanimlar;
            if (liste.Count == 0)
            {
                OyunMesaj.Bilgi(this, "Assets\\Plugins klasöründe yüklü JSON bina paketi bulunamadı.", "Eklenti (Mod)");
                return;
            }

            aktifPluginIndex++;
            if (aktifPluginIndex >= liste.Count)
            {
                aktifPluginIndex = -1;
                aktifInsaTuru = null;
                if (btnPluginBina != null) btnPluginBina.Text = "Mod [P]";
                ModBannerGuncelle(null);
            }
            else
            {
                PluginBinaTanimi t = liste[aktifPluginIndex];
                aktifInsaTuru = "PLUGIN:" + t.Id;
                if (btnPluginBina != null) btnPluginBina.Text = t.KisaKod;
                ModBannerGuncelle(string.Format("Eklenti Bina [{0}]: {1} ({2:N0} EcoTL) — Değiştir: P · Çıkış: ESC",
                    t.KisaKod, t.Ad, t.Maliyet));
            }
            ArayuzuGuncelle();
        }

        private void btnBolgeAraci_Click(object sender, EventArgs e)
        {
            BolgeAraciDegistir();
        }

        private void BolgeAraciDegistir()
        {
            if (aktifInsaTuru == "BOLGE_R") aktifInsaTuru = "BOLGE_C";
            else if (aktifInsaTuru == "BOLGE_C") aktifInsaTuru = "BOLGE_I";
            else if (aktifInsaTuru == "BOLGE_I") aktifInsaTuru = "BOLGE_SIL";
            else if (aktifInsaTuru == "BOLGE_SIL") aktifInsaTuru = null;
            else aktifInsaTuru = "BOLGE_R";

            if (btnBolgeAraci != null)
            {
                switch (aktifInsaTuru)
                {
                    case "BOLGE_R":
                        btnBolgeAraci.Text = "Bölge: R";
                        btnBolgeAraci.BackColor = Color.FromArgb(22, 163, 74);
                        ModBannerGuncelle("Bölgeleme [Konut R]: Yol kenarına sol tıklayın (3x3 alan) · Değiştir: Z · Çıkış: ESC");
                        break;
                    case "BOLGE_C":
                        btnBolgeAraci.Text = "Bölge: C";
                        btnBolgeAraci.BackColor = Color.FromArgb(37, 99, 235);
                        ModBannerGuncelle("Bölgeleme [Ticaret C]: Yol kenarına sol tıklayın (3x3 alan) · Değiştir: Z · Çıkış: ESC");
                        break;
                    case "BOLGE_I":
                        btnBolgeAraci.Text = "Bölge: I";
                        btnBolgeAraci.BackColor = Color.FromArgb(217, 119, 6);
                        ModBannerGuncelle("Bölgeleme [Sanayi I]: Yol kenarına sol tıklayın (3x3 alan) · Değiştir: Z · Çıkış: ESC");
                        break;
                    case "BOLGE_SIL":
                        btnBolgeAraci.Text = "Bölge: Sil";
                        btnBolgeAraci.BackColor = Color.FromArgb(153, 27, 27);
                        ModBannerGuncelle("Bölge Sil: Kaldırmak istediğiniz bölgeye sol tıklayın · Çıkış: ESC");
                        break;
                    default:
                        btnBolgeAraci.Text = "Bölge [Z]";
                        btnBolgeAraci.BackColor = Color.FromArgb(20, 83, 45);
                        ModBannerGuncelle(null);
                        break;
                }
            }
            ArayuzuGuncelle();
        }

        private void btnVeriKatmani_Click(object sender, EventArgs e)
        {
            VeriKatmaniDegistir();
        }

        private void VeriKatmaniDegistir()
        {
            if (renderer == null) return;
            renderer.AktifVeriKatmani = VeriKatmaniHesaplayici.SonrakiKatman(renderer.AktifVeriKatmani);
            if (btnVeriKatmani != null)
            {
                btnVeriKatmani.Text = (renderer.AktifVeriKatmani == VeriKatmani.Yok)
                    ? "Katman: Yok"
                    : VeriKatmaniHesaplayici.KatmanAdi(renderer.AktifVeriKatmani);
                btnVeriKatmani.BackColor = (renderer.AktifVeriKatmani == VeriKatmani.Yok)
                    ? Color.FromArgb(30, 58, 95)
                    : Color.FromArgb(14, 116, 144);
            }
            pnlHarita.Invalidate();
        }

        private void btnGunZamani_Click(object sender, EventArgs e)
        {
            motor.SonrakiGunZamaninaGec();
            ArayuzuGuncelle();
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "METROPOLY Şehrini Kaydet";
                sfd.Filter = "METROPOLY Kayıt Dosyası (*.egsave)|*.egsave|Tüm Dosyalar (*.*)|*.*";
                sfd.FileName = motor.Baskan.SehirAdi.Replace(" ", "_") + ".egsave";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        motor.OyunuKaydet(sfd.FileName);
                        ArayuzuGuncelle();
                        OyunMesaj.Basari(this, "Şehir başarıyla kaydedildi!\r\n" + sfd.FileName, "Kayıt Başarılı");
                    }
                    catch (Exception ex)
                    {
                        OyunMesaj.Hata(this, "Kayıt sırasında hata oluştu:\r\n" + ex.Message, "Kayıt Hatası");
                    }
                }
            }
        }

        private void btnYukle_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "METROPOLY Kaydı Yükle";
                ofd.Filter = "METROPOLY Kayıt Dosyası (*.egsave)|*.egsave|Tüm Dosyalar (*.*)|*.*";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        SehirMotoru yuklenen = SehirMotoru.OyunuYukle(ofd.FileName);
                        this.motor = yuklenen;
                        this.mevcutOyunHizi = yuklenen.OyunHizi;
                        if (tmrOtoSim.Enabled) tmrOtoSim.Stop();
                        this.seciliSatir = -1;
                        this.seciliSutun = -1;
                        if (pnlSeciliBinaKarti != null) pnlSeciliBinaKarti.Visible = false;
                        this.renderer.TrafikSifirla();
                        ArayuzuGuncelle();
                        OyunMesaj.Basari(this, "Kayıtlı şehir başarıyla yüklendi!\r\n" + yuklenen.Baskan.SehirAdi,
                            "Yükleme Başarılı");
                    }
                    catch (Exception ex)
                    {
                        OyunMesaj.Hata(this, "Kayıt yüklenirken hata oluştu:\r\n" + ex.Message, "Yükleme Hatası");
                    }
                }
            }
        }

        private void FormAnaSehir_MouseWheel(object sender, MouseEventArgs e)
        {
            // Fare imleci sol inşa menüsü üzerindeyse sürgü olmadan sadece tekerlekle kaydır
            if (pnlSolInsa.Visible)
            {
                Point solKonum = pnlSolInsa.PointToClient(Cursor.Position);
                if (pnlSolInsa.ClientRectangle.Contains(solKonum))
                {
                    int maksKayma = Math.Max(0, solMenuIcerikAltY - pnlSolInsa.Height);
                    if (maksKayma <= 0) return;

                    int eskiOffset = solMenuScrollOffset;
                    int adim = (e.Delta > 0) ? -42 : 42;
                    int yeniOffset = eskiOffset + adim;
                    if (yeniOffset < 0) yeniOffset = 0;
                    if (yeniOffset > maksKayma) yeniOffset = maksKayma;

                    int fark = yeniOffset - eskiOffset;
                    if (fark != 0)
                    {
                        solMenuScrollOffset = yeniOffset;
                        pnlSolInsa.SuspendLayout();
                        foreach (Control ctrl in pnlSolInsa.Controls)
                        {
                            if (ctrl == btnSolPanelGizle) continue; // Gizle butonu sağ üstte sabit kalır
                            ctrl.Top -= fark;
                        }
                        pnlSolInsa.ResumeLayout();
                    }
                    return;
                }
            }

            // Fare imleci 3D harita panelinin üzerindeyse tekerlek ile yakınlaştır/uzaklaştır
            Point haritaKonumu = pnlHarita.PointToClient(Cursor.Position);
            if (pnlHarita.ClientRectangle.Contains(haritaKonumu))
            {
                renderer.ZoomUygula(pnlHarita.Width, pnlHarita.Height, haritaKonumu, e.Delta);
                pnlHarita.Invalidate();
            }
        }

        private void tmrAnimasyon_Tick(object sender, EventArgs e)
        {
            double simdiSn = animStopwatch.Elapsed.TotalSeconds;
            double dt = simdiSn - sonAnimSn;
            sonAnimSn = simdiSn;
            // Pencere sürükleme / duraklama sonrası sıçramayı önlemek için üst sınır
            if (dt <= 0.0 || dt > 0.10) dt = 0.030;

            // Kamera yörünge dönüşü oyun duraklatıldığında da yumuşakça ilerler
            bool kameraDegisti = renderer.KamerayiGuncelle((float)dt);

            mevcutOyunHizi = motor.OyunHizi;
            bool aracDurumDegisti = false;
            bool gunDegisti = false;
            double oncekiB = motor.Butce;
            int oncekiN = motor.Nufus;

            bool zamanDegisti = motor.GercekZamanliGuncelle(dt, out gunDegisti);
            if (gunDegisti)
            {
                sonTurButceFarki = motor.Butce - oncekiB;
                sonTurNufusFarki = motor.Nufus - oncekiN;
                aracDurumDegisti = true;
            }
            else if (zamanDegisti && altHud != null)
            {
                // Alt HUD'u saniyede 30 kez değil, saat/gün veya 5 dakikalık blok değişiminde yenile
                int dkBlok = motor.Dakika / 5;
                if (dkBlok != sonHudDakikaBlok || motor.Saat != sonHudSaat || motor.Gun != sonHudGun)
                {
                    sonHudDakikaBlok = dkBlok;
                    sonHudSaat = motor.Saat;
                    sonHudGun = motor.Gun;
                    bool kartAcik = (pnlSeciliBinaKarti != null && pnlSeciliBinaKarti.Visible);
                    altHud.DurumuGuncelle(motor, mevcutOyunHizi, HudZamanMetniOlustur(), aktifInsaTuru, kartAcik, sonTurButceFarki, sonTurNufusFarki);
                }
            }

            if (!motor.DuraklatildiMi)
            {
                double simDt = dt * motor.OyunHizi;
                float simFdt = (float)simDt;

                // Araç hareketleri gerçek zamanlı oyun hızına (1x/2x/3x) göre akıcı ilerler
                renderer.SivilTrafigiGuncelle(motor, simFdt);
                if (motor.GorevAraclariniGuncelle(simFdt))
                {
                    aracDurumDegisti = true;
                }

                // 90ms bazlı sayaç ve çevre animasyonları (polis devriye, yıkıntı yeşermesi, dalga/alev hızı)
                sabitTickBirikim += simDt;
                while (sabitTickBirikim >= 0.090)
                {
                    sabitTickBirikim -= 0.090;
                    renderer.AnimasyonIlerlet();
                    if (motor.AracVeAcilDurumlariGuncelle(renderer.AnimasyonAdimi))
                    {
                        aracDurumDegisti = true;
                    }
                }
            }

            if (aracDurumDegisti)
            {
                ArayuzuGuncelle();
            }

            bool tamamlananOldu = false;
            bool insaatAktif = false;
            if (!motor.DuraklatildiMi)
            {
                insaatAktif = motor.InsaatlariGuncelle(40.0 * dt * motor.OyunHizi, out tamamlananOldu);
            }
            if (tamamlananOldu)
            {
                ArayuzuGuncelle();
                return;
            }
            if (insaatAktif && seciliSatir >= 0 && seciliSutun >= 0)
            {
                Yapi s = motor.HaritaHucresiGetir(seciliSatir, seciliSutun);
                if (s != null && s.InsaatHalindeMi)
                {
                    int yuzdeTam = (int)s.InsaatYuzdesi;
                    if (s.Kod != sonSeciliInsaatKodu || yuzdeTam != sonInsaatYuzdeTam)
                    {
                        sonSeciliInsaatKodu = s.Kod;
                        sonInsaatYuzdeTam = yuzdeTam;
                        string insaatMesaj = string.Format("{0} ({1}) — Parsel [{2},{3}]\r\nDurum: ŞANTİYE İNŞAATI DEVAM EDİYOR (%{4})\r\nİskele ve vinç kuruldu, yaklaşık 2-3 sn içinde tamamlanır.",
                            s.Ad, s.Kod, s.Satir + 1, s.Sutun + 1, yuzdeTam);
                        lblSeciliBilgi.Text = insaatMesaj;
                        if (lblKartBilgi != null) lblKartBilgi.Text = insaatMesaj;
                    }
                }
            }
            else if (sonInsaatYuzdeTam != -1)
            {
                sonSeciliInsaatKodu = null;
                sonInsaatYuzdeTam = -1;
            }

            if (!motor.DuraklatildiMi || kameraDegisti || aracDurumDegisti || insaatAktif || renderer.ZoomYenilemeHazirMi())
            {
                pnlHarita.Invalidate();
            }
        }

        private void ArayuzuGuncelle()
        {
            lblSehirBaslik.Text = motor.Baskan.SehirAdi.ToUpper() + " (" + motor.Baskan.KullaniciAdi + ")";
            string zamanMetni = motor.MevcutGunZamani == GunZamani.Gunduz ? "Gündüz"
                : (motor.MevcutGunZamani == GunZamani.Aksam ? "Akşam" : "Gece");
            lblTurHava.Text = string.Format("{0}  |  {1}  |  Mevsim: {2}  |  Hava: {3} ({4}°C)",
                motor.TarihMetni, zamanMetni, motor.MevcutMevsim, motor.MevcutHava, motor.SicaklikC);

            if (btnGunZamani != null)
            {
                btnGunZamani.Text = zamanMetni;
                if (motor.MevcutGunZamani == GunZamani.Gunduz)
                {
                    btnGunZamani.BackColor = Color.FromArgb(214, 137, 16);
                    btnGunZamani.ForeColor = Color.White;
                }
                else if (motor.MevcutGunZamani == GunZamani.Aksam)
                {
                    btnGunZamani.BackColor = Color.FromArgb(142, 68, 173);
                    btnGunZamani.ForeColor = Color.White;
                }
                else
                {
                    btnGunZamani.BackColor = Color.FromArgb(23, 32, 42);
                    btnGunZamani.ForeColor = Color.FromArgb(253, 224, 71);
                }
            }

            lblButce.Text = string.Format("Bütçe: {0:N0} EcoTL", motor.Butce);
            lblNufusKarbon.Text = string.Format("Nüfus: {0} kişi  |  Karbon: {1:F1}/100",
                motor.Nufus, motor.KarbonAyakIzi);
            lblMutlulukGuvenlik.Text = string.Format("Mutluluk: %{0:F0}  |  Güvenlik: %{1:F0}",
                motor.Mutluluk, motor.GuvenlikPuani);

            lblEkoNotu.Text = "NOT: " + motor.MevcutNot;
            switch (motor.MevcutNot)
            {
                case SehirNotu.A: lblEkoNotu.BackColor = Color.FromArgb(39, 174, 96); break;
                case SehirNotu.B: lblEkoNotu.BackColor = Color.FromArgb(41, 128, 185); break;
                case SehirNotu.C: lblEkoNotu.BackColor = Color.FromArgb(214, 137, 16); break;
                default: lblEkoNotu.BackColor = Color.FromArgb(192, 57, 43); break;
            }

            if (motor.SebekeSeviyesi < 6)
            {
                btnSebekeYukselt.Enabled = true;
                btnSebekeYukselt.Text = string.Format("Şebeke Sv.{0}->Sv.{1} ({2:F0})",
                    motor.SebekeSeviyesi, motor.SebekeSeviyesi + 1, motor.SebekeYukseltmeMaliyetiHesapla());
            }
            else
            {
                btnSebekeYukselt.Enabled = false;
                btnSebekeYukselt.Text = "Şebeke Maks. (Sv.6)";
            }

            Yapi secili = (seciliSatir >= 0 && seciliSutun >= 0) ? motor.HaritaHucresiGetir(seciliSatir, seciliSutun) : null;
            AraziTipi seciliArazi = (seciliSatir >= 0 && seciliSutun >= 0) ? motor.AraziTipiGetir(seciliSatir, seciliSutun) : AraziTipi.DogalYesilAlan;
            int seciliYukseklik = (seciliSatir >= 0 && seciliSutun >= 0) ? motor.YukseklikGetir(seciliSatir, seciliSutun) : 0;

            if (secili != null)
            {
                if (secili.InsaatHalindeMi)
                {
                    lblSeciliBilgi.Text = string.Format("{0} ({1}) — Parsel [{2},{3}]\r\nDurum: ŞANTİYE İNŞAATI DEVAM EDİYOR (%{4:F0})\r\nTamamlandığında otomatik hizmete girecek.",
                        secili.Ad, secili.Kod, secili.Satir + 1, secili.Sutun + 1, secili.InsaatYuzdesi);
                    btnYukselt.Enabled = false;
                    btnYukselt.Text = "İnşa Ediliyor...";
                    btnOnar.Enabled = false;
                    btnOzelEylem.Enabled = false;
                    btnYik.Enabled = true;
                }
                else
                {
                    string ekstra = "";
                    if (secili is IGuvenlikSaglayici)
                    {
                        IGuvenlikSaglayici g = (IGuvenlikSaglayici)secili;
                        ekstra = string.Format(" | Koruma: {0} (r={1})", g.GuvenlikGucu, g.KorumaYaricapi);
                    }
                    else if (secili is RuzgarTurbini)
                    {
                        RuzgarTurbini rt = (RuzgarTurbini)secili;
                        ekstra = string.Format(" | Rüzgar: %{0} (Kot {1})", rt.YerelRuzgarYuzdesi, motor.YukseklikGetir(rt.Satir, rt.Sutun));
                    }

                    bool yolBagli = motor.YapiYolaBagliMi(secili);
                    string yolDurum = yolBagli ? "BAĞLI" : "YOL YOK! (Çalışmıyor)";
                    lblSeciliBilgi.Text = string.Format("{0} ({1}) — Parsel [{2},{3}]\r\nSeviye: {4}/3 | Dayanıklılık: %{5} | Yol: {6}\r\nElektrik: {7:+0;-0;0} kW | Su: {8:+0;-0;0} m³{9}",
                        secili.Ad, secili.Kod, secili.Satir + 1, secili.Sutun + 1,
                        secili.Seviye, secili.Dayaniklilik, yolDurum,
                        secili.EnerjiDengesiHesapla(motor.MevcutHava), secili.SuDengesiHesapla(motor.MevcutHava), ekstra);

                    btnYukselt.Enabled = secili.Seviye < Sabitler.MAKS_SEVIYE;
                    btnYukselt.Text = secili.Seviye < Sabitler.MAKS_SEVIYE
                        ? string.Format("Kat Yükselt ({0:F0})", secili.YukseltmeMaliyetiHesapla())
                        : "Maks. Kat (Sv.3)";
                    btnOnar.Enabled = secili.Dayaniklilik < Sabitler.MAKS_DAYANIKLILIK;
                    btnOzelEylem.Enabled = true;
                    btnYik.Enabled = true;
                }
            }
            else if (seciliArazi == AraziTipi.TekSeritliYol)
            {
                lblSeciliBilgi.Text = string.Format("Tek Şeritli Mahalle Yolu — Parsel [{0},{1}]\r\nİsterseniz soldan 'Çift Şeritli Bulvar' seçip tıklayarak genişletebilirsiniz.",
                    seciliSatir + 1, seciliSutun + 1);
                btnYukselt.Enabled = false;
                btnYukselt.Text = "Kat Yükselt";
                btnOnar.Enabled = false;
                btnOzelEylem.Enabled = false;
                btnYik.Enabled = true;
            }
            else if (seciliArazi == AraziTipi.CiftSeritliYol)
            {
                lblSeciliBilgi.Text = string.Format("Çift Şeritli Duble Bulvar — Parsel [{0},{1}]\r\nÇift sarı orta refüjlü, gidiş-geliş çift yönlü ana cadde.",
                    seciliSatir + 1, seciliSutun + 1);
                btnYukselt.Enabled = false;
                btnYukselt.Text = "Kat Yükselt";
                btnOnar.Enabled = false;
                btnOzelEylem.Enabled = false;
                btnYik.Enabled = true;
            }
            else if (seciliArazi == AraziTipi.YikilmisBinaTopragi)
            {
                lblSeciliBilgi.Text = string.Format("Yıkılmış Bina Enkaz & Toprak Alanı — Parsel [{0},{1}]\r\nEski yapı yıkıldığı için toprak ve moloz zemini kaldı.\r\nSoldan yeni bir bina veya cadde seçip üzerine inşa edebilirsiniz.",
                    seciliSatir + 1, seciliSutun + 1);
                btnYukselt.Enabled = false;
                btnYukselt.Text = "Kat Yükselt";
                btnOnar.Enabled = false;
                btnOzelEylem.Enabled = false;
                btnYik.Enabled = false;
            }
            else if (seciliYukseklik >= 2)
            {
                string dagBaslik = seciliYukseklik >= 3 ? "Yüksek Dağ Zirvesi" : "Kayalık Rüzgarlı Yamaç";
                int ruzgarPct = motor.RuzgarYuzdeGetir(seciliSatir, seciliSutun);
                double tahminiKw = motor.TurbinElektrikUretimiTahmini(seciliSatir, seciliSutun, 1);
                string notMetni = seciliYukseklik == 2
                    ? string.Format("Rüzgar: %{0} (+{1:0} kW türbin) · Yalnızca Rüzgar Türbini kurulabilir.", ruzgarPct, tahminiKw)
                    : string.Format("Rüzgar: %{0} · Sarp zirve; bina, yol veya türbin yapılamaz.", ruzgarPct);
                lblSeciliBilgi.Text = string.Format("{0} (Kot +{1}) — Parsel [{2},{3}]\r\n{4}",
                    dagBaslik, seciliYukseklik, seciliSatir + 1, seciliSutun + 1, notMetni);
                btnYukselt.Enabled = false;
                btnYukselt.Text = "Kat Yükselt";
                btnOnar.Enabled = false;
                btnOzelEylem.Enabled = false;
                btnYik.Enabled = false;
            }
            else if (seciliYukseklik == 1)
            {
                lblSeciliBilgi.Text = string.Format("Alçak Yeşil Tepe / Plato (Kot +1) — Parsel [{0},{1}]\r\nRüzgar: %{2} (+{3:0} kW türbin) · Küçük yapı, yol veya türbin kurulabilir.",
                    seciliSatir + 1, seciliSutun + 1,
                    motor.RuzgarYuzdeGetir(seciliSatir, seciliSutun),
                    motor.TurbinElektrikUretimiTahmini(seciliSatir, seciliSutun, 1));
                btnYukselt.Enabled = false;
                btnYukselt.Text = "Kat Yükselt";
                btnOnar.Enabled = false;
                btnOzelEylem.Enabled = false;
                btnYik.Enabled = false;
            }
            else
            {
                lblSeciliBilgi.Text = string.Format("{0}x{1} düz vadi — Parsel [{2},{3}]\r\nRüzgar: %{4} (+{5:0} kW türbin) · Yüksek tepelerde rüzgar çok daha güçlüdür.",
                    Sabitler.HARITA_SATIR, Sabitler.HARITA_SUTUN,
                    Math.Max(1, seciliSatir + 1), Math.Max(1, seciliSutun + 1),
                    (seciliSatir >= 0 && seciliSutun >= 0) ? motor.RuzgarYuzdeGetir(seciliSatir, seciliSutun) : 55,
                    (seciliSatir >= 0 && seciliSutun >= 0) ? motor.TurbinElektrikUretimiTahmini(seciliSatir, seciliSutun, 1) : 15);
                btnYukselt.Enabled = false;
                btnYukselt.Text = "Kat Yükselt";
                btnOnar.Enabled = false;
                btnOzelEylem.Enabled = false;
                btnYik.Enabled = false;
            }

            MisyonListesiniGuncelle();
            GunlukListesiniGuncelle();

            if (pnlSeciliBinaKarti != null)
            {
                lblKartBilgi.Text = lblSeciliBilgi.Text;
                btnKartYukselt.Enabled = btnYukselt.Enabled;
                btnKartYukselt.Text = btnYukselt.Text;
                btnKartOnar.Enabled = btnOnar.Enabled;
                btnKartOzel.Enabled = btnOzelEylem.Enabled;
                btnKartYik.Enabled = btnYik.Enabled;
                lblKartBaslik.Text = (secili != null)
                    ? secili.Ad.ToUpper()
                    : (seciliArazi == AraziTipi.TekSeritliYol ? "TEK ŞERİTLİ YOL"
                    : (seciliArazi == AraziTipi.CiftSeritliYol ? "ÇİFT ŞERİTLİ BULVAR"
                    : (seciliArazi == AraziTipi.YikilmisBinaTopragi ? "ENKAZ ALANI"
                    : (seciliYukseklik >= 3 ? "DAĞ ZİRVESİ"
                    : (seciliYukseklik == 2 ? "KAYALIK YAMAÇ"
                    : (seciliYukseklik == 1 ? "YEŞİL TEPE" : "SEÇİLİ PARSEL / BİNA"))))));
            }

            pnlKaynakCubugu.Invalidate();
            pnlHarita.Invalidate();
            if (mutlulukRozeti != null)
            {
                mutlulukRozeti.MutlulukGuncelle(motor.Mutluluk);
            }
            string hudZamanMetni = HudZamanMetniOlustur();
            if (lblUstZaman != null)
            {
                lblUstZaman.Text = hudZamanMetni;
                lblUstZaman.ForeColor = motor.DuraklatildiMi
                    ? Color.FromArgb(230, 251, 191, 36)
                    : Color.FromArgb(205, 226, 232, 240);
            }
            if (altHud != null)
            {
                bool kartAcik = (pnlSeciliBinaKarti != null && pnlSeciliBinaKarti.Visible);
                altHud.DurumuGuncelle(motor, mevcutOyunHizi, hudZamanMetni, aktifInsaTuru, kartAcik, sonTurButceFarki, sonTurNufusFarki);
            }
        }

        private string HudZamanMetniOlustur()
        {
            if (motor.DuraklatildiMi)
            {
                return motor.KisaTarihSaatMetni + " · DURAK";
            }
            return motor.KisaTarihSaatMetni;
        }

        private void MisyonListesiniGuncelle()
        {
            var misyonlar = motor.Misyonlar;
            bool degisti = false;

            if (lstMisyonlar.Items.Count != misyonlar.Count)
            {
                lstMisyonlar.BeginUpdate();
                lstMisyonlar.Items.Clear();
                foreach (Misyon m in misyonlar)
                {
                    lstMisyonlar.Items.Add(m.ToString());
                }
                lstMisyonlar.EndUpdate();
                return;
            }

            for (int i = 0; i < misyonlar.Count; i++)
            {
                string yeni = misyonlar[i].ToString();
                if (!string.Equals(lstMisyonlar.Items[i] as string, yeni, StringComparison.Ordinal))
                {
                    if (!degisti)
                    {
                        lstMisyonlar.BeginUpdate();
                        degisti = true;
                    }
                    lstMisyonlar.Items[i] = yeni;
                }
            }

            if (degisti)
            {
                lstMisyonlar.EndUpdate();
            }
        }

        private void GunlukListesiniGuncelle()
        {
            var gunluk = motor.OlayGunlugu;
            if (gunluk.Count == 0)
            {
                if (lstGunluk.Items.Count > 0)
                {
                    lstGunluk.BeginUpdate();
                    lstGunluk.Items.Clear();
                    lstGunluk.EndUpdate();
                }
                sonGunlukIlkSatir = null;
                sonGunlukSayisi = 0;
                return;
            }

            string guncelIlk = gunluk[0];
            if (gunluk.Count == sonGunlukSayisi &&
                lstGunluk.Items.Count == gunluk.Count &&
                string.Equals(guncelIlk, sonGunlukIlkSatir, StringComparison.Ordinal))
            {
                return;
            }

            lstGunluk.BeginUpdate();
            try
            {
                // Yeni kayıtlar OlayGunlugu başına eklendiği için yalnızca yeni satırları başa ekle
                if (lstGunluk.Items.Count > 0 && sonGunlukIlkSatir != null)
                {
                    int eskiIlkIndeks = -1;
                    for (int i = 0; i < gunluk.Count; i++)
                    {
                        if (string.Equals(gunluk[i], sonGunlukIlkSatir, StringComparison.Ordinal))
                        {
                            eskiIlkIndeks = i;
                            break;
                        }
                    }

                    if (eskiIlkIndeks > 0)
                    {
                        for (int i = eskiIlkIndeks - 1; i >= 0; i--)
                        {
                            lstGunluk.Items.Insert(0, gunluk[i]);
                        }
                        while (lstGunluk.Items.Count > gunluk.Count)
                        {
                            lstGunluk.Items.RemoveAt(lstGunluk.Items.Count - 1);
                        }
                        sonGunlukIlkSatir = guncelIlk;
                        sonGunlukSayisi = gunluk.Count;
                        return;
                    }
                }

                // İlk yükleme veya tamamen farklı kayıt dosyası yüklendiğinde tam eşitle
                lstGunluk.Items.Clear();
                foreach (string satir in gunluk)
                {
                    lstGunluk.Items.Add(satir);
                }
                sonGunlukIlkSatir = guncelIlk;
                sonGunlukSayisi = gunluk.Count;
            }
            finally
            {
                lstGunluk.EndUpdate();
            }
        }

        // === ÜST GÜNEŞ, ELEKTRİK VE SU ANLIK BİLDİRİM ÇUBUĞU ===

        private void pnlKaynakCubugu_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Pen altCizgi = new Pen(Color.FromArgb(45, 65, 85), 1))
            {
                g.DrawLine(altCizgi, 0, pnlKaynakCubugu.Height - 1, pnlKaynakCubugu.Width, pnlKaynakCubugu.Height - 1);
            }

            KaynakGostergesiCiz(g, 14, 7, 175, 38,
                "GÜNEŞ: %" + motor.GunesVerimiYuzde,
                motor.GunesVerimiYuzde,
                Color.FromArgb(245, 158, 11),
                "G");

            string elMetin = string.Format("ELEKTRİK: %{0} ({1:+0;-0;0}kW)", motor.ElektrikDolulukYuzde, motor.EnerjiDengesi);
            Color elRenk = motor.EnerjiDengesi >= 0 ? Color.FromArgb(56, 189, 248) : Color.FromArgb(239, 68, 68);
            KaynakGostergesiCiz(g, 198, 7, 212, 38,
                elMetin,
                motor.ElektrikDolulukYuzde,
                elRenk,
                "E");

            string suMetin = string.Format("SU REZERVİ: %{0} ({1:+0;-0;0}m³)", motor.SuDolulukYuzde, motor.SuDengesi);
            Color suRenk = motor.SuDengesi >= 0 ? Color.FromArgb(34, 211, 238) : Color.FromArgb(239, 68, 68);
            KaynakGostergesiCiz(g, 419, 7, 216, 38,
                suMetin,
                motor.SuDolulukYuzde,
                suRenk,
                "S");

            int bildirimX = 646;
            int bildirimSagSinir = (btnPluginBina != null)
                ? btnPluginBina.Left
                : ((btnBolgeAraci != null)
                    ? btnBolgeAraci.Left
                    : ((btnVeriKatmani != null)
                        ? btnVeriKatmani.Left
                        : ((btnGunZamani != null) ? btnGunZamani.Left : btnSebekeYukselt.Left)));
            int bildirimW = bildirimSagSinir - bildirimX - 10;
            if (bildirimW > 120)
            {
                Rectangle bildirimRect = new Rectangle(bildirimX, 8, bildirimW, 36);
                Color arkaRenk = Color.FromArgb(22, 68, 52);
                Color kenarRenk = Color.FromArgb(46, 204, 113);
                if (motor.KaynakUyariSeviyesi == 1)
                {
                    arkaRenk = Color.FromArgb(78, 52, 18);
                    kenarRenk = Color.FromArgb(245, 158, 11);
                }
                else if (motor.KaynakUyariSeviyesi == 2)
                {
                    arkaRenk = Color.FromArgb(88, 24, 28);
                    kenarRenk = Color.FromArgb(239, 68, 68);
                }

                using (Brush ab = new SolidBrush(arkaRenk))
                using (Pen kp = new Pen(kenarRenk, 1.5f))
                using (Font bf = new Font("Segoe UI", 8.5F, FontStyle.Bold))
                using (StringFormat sf = new StringFormat())
                {
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    g.FillRectangle(ab, bildirimRect);
                    g.DrawRectangle(kp, bildirimRect);
                    Rectangle metinAlani = new Rectangle(bildirimRect.X + 8, bildirimRect.Y + 2, bildirimRect.Width - 14, bildirimRect.Height - 4);
                    g.DrawString(motor.AnlikKaynakBildirimi, bf, Brushes.White, metinAlani, sf);
                }
            }
        }

        private void KaynakGostergesiCiz(Graphics g, int x, int y, int w, int h, string baslik, int yuzde, Color vurguRenk, string ikonTipi)
        {
            Rectangle kart = new Rectangle(x, y, w, h);
            using (Brush kb = new SolidBrush(Color.FromArgb(30, 41, 59)))
            using (Pen kp = new Pen(Color.FromArgb(51, 65, 85), 1))
            {
                g.FillRectangle(kb, kart);
                g.DrawRectangle(kp, kart);
            }

            int ix = x + 14;
            int iy = y + h / 2;
            using (Brush vb = new SolidBrush(vurguRenk))
            using (Pen vp = new Pen(vurguRenk, 2f))
            {
                if (ikonTipi == "G")
                {
                    g.FillEllipse(vb, ix - 6, iy - 6, 12, 12);
                    g.DrawEllipse(vp, ix - 9, iy - 9, 18, 18);
                }
                else if (ikonTipi == "E")
                {
                    Point[] simsek = new Point[]
                    {
                        new Point(ix + 2, iy - 9),
                        new Point(ix - 5, iy + 1),
                        new Point(ix, iy + 1),
                        new Point(ix - 2, iy + 9),
                        new Point(ix + 6, iy - 1),
                        new Point(ix + 1, iy - 1)
                    };
                    g.FillPolygon(vb, simsek);
                }
                else if (ikonTipi == "S")
                {
                    Point[] damla = new Point[]
                    {
                        new Point(ix, iy - 9),
                        new Point(ix + 7, iy + 2),
                        new Point(ix, iy + 9),
                        new Point(ix - 7, iy + 2)
                    };
                    g.FillPolygon(vb, damla);
                }
            }

            using (Font f = new Font("Segoe UI", 8F, FontStyle.Bold))
            {
                g.DrawString(baslik, f, Brushes.White, x + 28, y + 4);
            }

            int barX = x + 28;
            int barY = y + 23;
            int barW = w - 36;
            int barH = 8;
            int doluW = (int)(barW * (Math.Max(0, Math.Min(100, yuzde)) / 100.0));

            using (Brush arkaBar = new SolidBrush(Color.FromArgb(15, 23, 42)))
            using (Brush doluBar = new SolidBrush(vurguRenk))
            {
                g.FillRectangle(arkaBar, barX, barY, barW, barH);
                if (doluW > 0)
                {
                    g.FillRectangle(doluBar, barX, barY, doluW, barH);
                }
            }
        }

        // === 3D HARİTA ÇİZİM VE FARE KAMERA ETKİLEŞİMLERİ ===

        private void pnlHarita_Paint(object sender, PaintEventArgs e)
        {
            renderer.SahneyiCiz(e.Graphics, pnlHarita.Width, pnlHarita.Height, motor,
                seciliSatir, seciliSutun, fareSatir, fareSutun, !string.IsNullOrEmpty(aktifInsaTuru), aktifInsaTuru);
            UstZamanRozetiCiz(e.Graphics, pnlHarita.Width);
        }

        private void UstZamanRozetiCiz(Graphics g, int haritaGenislik)
        {
            if (motor == null || haritaGenislik < 220) return;

            string metin = HudZamanMetniOlustur();
            bool durak = motor.DuraklatildiMi;

            SmoothingMode eskiMod = g.SmoothingMode;
            System.Drawing.Text.TextRenderingHint eskiText = g.TextRenderingHint;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

            try
            {
                using (Font f = new Font("Segoe UI", 8.25F, FontStyle.Regular))
                {
                    SizeF olcu = g.MeasureString(metin, f);
                    int h = 26;
                    int w = Math.Max(96, (int)Math.Ceiling(olcu.Width) + 32);
                    Rectangle r = new Rectangle(haritaGenislik - w - 14, 14, w, h);

                    using (GraphicsPath yol = new GraphicsPath())
                    {
                        int d = h;
                        yol.AddArc(r.X, r.Y, d, d, 90, 180);
                        yol.AddArc(r.Right - d, r.Y, d, d, 270, 180);
                        yol.CloseFigure();

                        using (SolidBrush arka = new SolidBrush(Color.FromArgb(115, 13, 22, 30)))
                        using (Pen kenar = new Pen(Color.FromArgb(85, 148, 163, 184), 1.0f))
                        {
                            g.FillPath(arka, yol);
                            g.DrawPath(kenar, yol);
                        }
                    }

                    Color noktaRenk = durak
                        ? Color.FromArgb(235, 251, 191, 36)
                        : Color.FromArgb(215, 94, 234, 212);
                    using (SolidBrush nokta = new SolidBrush(noktaRenk))
                    {
                        g.FillEllipse(nokta, r.X + 10, r.Y + (h - 6) / 2, 6, 6);
                    }

                    Color yaziRenk = durak
                        ? Color.FromArgb(235, 254, 240, 138)
                        : Color.FromArgb(225, 226, 232, 240);
                    using (SolidBrush yb = new SolidBrush(yaziRenk))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                    {
                        g.DrawString(metin, f, yb, new RectangleF(r.X + 16, r.Y, r.Width - 20, r.Height), sf);
                    }
                }
            }
            finally
            {
                g.SmoothingMode = eskiMod;
                g.TextRenderingHint = eskiText;
            }
        }

        private void pnlHarita_MouseDown(object sender, MouseEventArgs e)
        {
            pnlHarita.Focus();

            if (e.Button == MouseButtons.Right)
            {
                // Sağ tıkla dinamik parsel oluşturma: hem BOLGE_* hem de bina araçlarında (EV, APARTMAN, GOKDELEN, FABRIKA, vb.)
                // basılı tutup sürükleyerek istediğin NxM boyutunda parsel çiz!
                if (DinamikParselAraciMi())
                {
                    int br, bc;
                    if (renderer.EkrandanZeminKaresiBul(pnlHarita.Width, pnlHarita.Height, e.Location, motor, out br, out bc))
                    {
                        bolgeSurukleAktif = true;
                        bolgeBasR = bolgeSonR = br;
                        bolgeBasC = bolgeSonC = bc;
                        bool uygun = ParselAraligiUygunMu(br, bc, br, bc);
                        renderer.ParselOnizlemeAyarla(true, br, bc, br, bc, AktifBolgeTipiGetir(), uygun);
                        pnlHarita.Invalidate();
                    }
                    return;
                }

                // Sağ tıkla yol döşeme SADECE envanterden yol seçiliyken aktiftir!
                // Normal zamanda veya bina seçiliyken sağ tık boş bırakılır.
                if (YolAraciSeciliMi())
                {
                    sagTusBasili = true;
                    sagTusSuruklendi = false;
                    sagIlkKonum = e.Location;
                    suruklemeYolAdedi = 0;
                    suruklemeToplamMaliyet = 0;
                    suruklemeBaslangicDosendi = false;
                    yolKilitEkseni = 0;
                    renderer.EkrandanZeminKaresiBul(pnlHarita.Width, pnlHarita.Height, e.Location, motor, out yolBaslangicSatir, out yolBaslangicSutun);
                    sonYolSatir = yolBaslangicSatir;
                    sonYolSutun = yolBaslangicSutun;
                }
                return;
            }

            if (e.Button != MouseButtons.Left) return;

            // 1) Harita üstü HUD butonu kontrolü (Merkeze Dön)
            if (renderer.RectKameraSifirla.Contains(e.Location))
            {
                renderer.KamerayiSifirla();
                pnlHarita.Invalidate();
                return;
            }

            // 2) Sol tık basılı sürükleme (Pan) veya tıklama başlangıcı
            solTusBasili = true;
            suruklendiMi = false;
            ilkBasmaKonumu = e.Location;
            sonFareKonumu = e.Location;
        }

        private bool YolAraciSeciliMi()
        {
            return aktifInsaTuru == "YOL_TEK" || aktifInsaTuru == "YOL_CIFT" || aktifInsaTuru == "BORU";
        }

        private bool DinamikParselAraciMi()
        {
            if (string.IsNullOrEmpty(aktifInsaTuru)) return false;
            if (aktifInsaTuru.StartsWith("BOLGE_")) return motor.Bolgeleme != null;
            if (aktifInsaTuru.StartsWith("PLUGIN:")) return true;
            switch (aktifInsaTuru)
            {
                case "EV":
                case "APARTMAN":
                case "GOKDELEN":
                case "TICARET":
                case "IS_MERKEZI":
                case "ATOLYE":
                case "FABRIKA":
                case "PARK":
                case "DONUSUM":
                case "OKUL":
                case "POLIS":
                case "ITFAIYE":
                case "ASKERI":
                    return true;
                default:
                    return false;
            }
        }

        private bool ParselAraligiUygunMu(int r0, int c0, int r1, int c1)
        {
            if (!string.IsNullOrEmpty(aktifInsaTuru) && aktifInsaTuru.StartsWith("BOLGE_"))
                return true;

            int minR = Math.Min(r0, r1);
            int maxR = Math.Max(r0, r1);
            int minC = Math.Min(c0, c1);
            int maxC = Math.Max(c0, c1);
            int h = maxR - minR + 1;
            int w = maxC - minC + 1;
            if (h > 8 || w > 8) return false;
            return motor.AlanInsaIcinUygunMu(minR, minC, h, w);
        }

        private BolgeTipi AktifBolgeTipiGetir()
        {
            if (aktifInsaTuru == "BOLGE_R") return BolgeTipi.Konut;
            if (aktifInsaTuru == "BOLGE_C") return BolgeTipi.Ticaret;
            if (aktifInsaTuru == "BOLGE_I") return BolgeTipi.Sanayi;
            return BolgeTipi.Yok;
        }

        private bool AktifYolTipiCiftMi()
        {
            return aktifInsaTuru == "YOL_CIFT";
        }

        private void BirimYolUygula(int r, int c, bool ciftMi)
        {
            double maliyet;
            bool butceYetersiz;
            if (aktifInsaTuru == "BORU")
            {
                if (motor.BoruBirimDoseSessiz(r, c, out maliyet, out butceYetersiz))
                {
                    suruklemeYolAdedi++;
                    suruklemeToplamMaliyet += maliyet;
                }
                else if (butceYetersiz)
                {
                    lblHaritaModBilgi.Text = "Bütçe sınırına ulaşıldı! Boru hattı döşeme durakladı.";
                    ModBannerGuncelle("Bütçe sınırına ulaşıldı! Boru hattı döşeme durakladı.");
                }
                return;
            }

            if (motor.YolBirimDoseSessiz(r, c, ciftMi, out maliyet, out butceYetersiz))
            {
                suruklemeYolAdedi++;
                suruklemeToplamMaliyet += maliyet;
            }
            else if (butceYetersiz)
            {
                lblHaritaModBilgi.Text = "Bütçe sınırına ulaşıldı! Sağ tık şerit yol döşeme durakladı.";
                ModBannerGuncelle("Bütçe sınırına ulaşıldı! Sağ tık şerit yol döşeme durakladı.");
            }
        }

        /// <summary>
        /// Cities: Skylines tarzı eksen kilitli (tek hat) düz yol çekme:
        /// Sadece (r0,c0) ile (r1,c1) arasındaki düz satır veya sütun karelerini döşer.
        /// </summary>
        private void BoruUcKareUygula(int r, int c, int eksen)
        {
            // Eksen 1: yatay sürükleme (satır sabit) -> r-1, r, r+1 (sol/orta/sağ 3 kare)
            // Eksen 2: dikey sürükleme (sütun sabit) -> c-1, c, c+1 (sol/orta/sağ 3 kare)
            // Eksen 0: tek tık -> c-1, c, c+1
            if (eksen == 1)
            {
                for (int dr = -1; dr <= 1; dr++)
                {
                    BirimYolUygula(r + dr, c, false);
                }
            }
            else
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    BirimYolUygula(r, c + dc, false);
                }
            }
        }

        private void DuzHatYolDose(int r0, int c0, int r1, int c1, bool ciftMi)
        {
            int curR = r0;
            int curC = c0;
            int dr = Math.Sign(r1 - r0);
            int dc = Math.Sign(c1 - c0);
            int guvenlikSayaci = 0;

            while ((curR != r1 || curC != c1) && guvenlikSayaci < 40)
            {
                guvenlikSayaci++;
                if (curR != r1) curR += dr;
                else if (curC != c1) curC += dc;

                if (aktifInsaTuru == "BORU")
                {
                    int eksen = (yolKilitEkseni != 0) ? yolKilitEkseni : (dc != 0 ? 1 : 2);
                    BoruUcKareUygula(curR, curC, eksen);
                }
                else
                {
                    BirimYolUygula(curR, curC, ciftMi);
                }
            }
        }

        private void pnlHarita_MouseMove(object sender, MouseEventArgs e)
        {
            // Sağ tık basılı tutarak dikdörtgen R/C/I parsel sürükleme önizlemesi
            if (bolgeSurukleAktif)
            {
                int zr, zc;
                if (renderer.EkrandanZeminKaresiBul(pnlHarita.Width, pnlHarita.Height, e.Location, motor, out zr, out zc))
                {
                    if (zr != bolgeSonR || zc != bolgeSonC)
                    {
                        bolgeSonR = zr;
                        bolgeSonC = zc;
                        bool uygun = ParselAraligiUygunMu(bolgeBasR, bolgeBasC, bolgeSonR, bolgeSonC);
                        renderer.ParselOnizlemeAyarla(true, bolgeBasR, bolgeBasC, bolgeSonR, bolgeSonC, AktifBolgeTipiGetir(), uygun);
                        pnlHarita.Invalidate();
                    }
                }
                return;
            }

            // Cities: Skylines tarzı Sağ Tık Basılı Tutup Sürükleyerek TEK HAT Düz Yol Döşeme
            // (Sadece envanterden Tek/Çift Şeritli Yol seçiliyse çalışır!)
            if (sagTusBasili && YolAraciSeciliMi())
            {
                int sagHareket = Math.Abs(e.X - sagIlkKonum.X) + Math.Abs(e.Y - sagIlkKonum.Y);
                if (sagHareket > 4)
                {
                    sagTusSuruklendi = true;
                    pnlHarita.Cursor = Cursors.Cross;
                }

                if (sagTusSuruklendi)
                {
                    bool ciftMi = AktifYolTipiCiftMi();
                    int zr, zc;
                    if (renderer.EkrandanZeminKaresiBul(pnlHarita.Width, pnlHarita.Height, e.Location, motor, out zr, out zc))
                    {
                        if (yolBaslangicSatir < 0 || yolBaslangicSutun < 0)
                        {
                            yolBaslangicSatir = zr;
                            yolBaslangicSutun = zc;
                            sonYolSatir = zr;
                            sonYolSutun = zc;
                        }

                        // İlk komşu kareye çekildiği an yönü (satır veya sütun) kilitle!
                        if (yolKilitEkseni == 0 && (zr != yolBaslangicSatir || zc != yolBaslangicSutun))
                        {
                            int farkR = Math.Abs(zr - yolBaslangicSatir);
                            int farkC = Math.Abs(zc - yolBaslangicSutun);
                            yolKilitEkseni = (farkC >= farkR) ? 1 : 2;
                        }

                        if (!suruklemeBaslangicDosendi)
                        {
                            if (aktifInsaTuru == "BORU")
                            {
                                // İlk komşu kareye geçildiyse başlangıcı da aynı eksende 3 kare döşe
                                if (yolKilitEkseni != 0)
                                {
                                    BoruUcKareUygula(yolBaslangicSatir, yolBaslangicSutun, yolKilitEkseni);
                                    suruklemeBaslangicDosendi = true;
                                }
                            }
                            else
                            {
                                BirimYolUygula(yolBaslangicSatir, yolBaslangicSutun, ciftMi);
                                suruklemeBaslangicDosendi = true;
                            }
                        }

                        int hedefR = zr;
                        int hedefC = zc;
                        if (yolKilitEkseni == 1)
                        {
                            hedefR = yolBaslangicSatir; // Yatay (sabit satır) düz hat
                        }
                        else if (yolKilitEkseni == 2)
                        {
                            hedefC = yolBaslangicSutun; // Dikey (sabit sütun) düz hat
                        }

                        fareSatir = hedefR;
                        fareSutun = hedefC;

                        if (hedefR != sonYolSatir || hedefC != sonYolSutun)
                        {
                            DuzHatYolDose(sonYolSatir, sonYolSutun, hedefR, hedefC, ciftMi);
                            sonYolSatir = hedefR;
                            sonYolSutun = hedefC;
                        }
                    }

                    lblButce.Text = string.Format("Bütçe: {0:N0} EcoTL", motor.Butce);
                    if (altHud != null)
                    {
                        bool kartAcik = (pnlSeciliBinaKarti != null && pnlSeciliBinaKarti.Visible);
                        altHud.DurumuGuncelle(motor, mevcutOyunHizi, HudZamanMetniOlustur(), aktifInsaTuru, kartAcik, sonTurButceFarki, sonTurNufusFarki);
                    }
                    pnlHarita.Invalidate();
                    return;
                }
            }

            if (solTusBasili)
            {
                int toplamHareket = Math.Abs(e.X - ilkBasmaKonumu.X) + Math.Abs(e.Y - ilkBasmaKonumu.Y);
                if (toplamHareket > 5)
                {
                    suruklendiMi = true;
                    pnlHarita.Cursor = Cursors.SizeAll;
                }

                if (suruklendiMi)
                {
                    renderer.PanX += (e.X - sonFareKonumu.X);
                    renderer.PanY += (e.Y - sonFareKonumu.Y);
                    renderer.KamerayiSinirla();
                    sonFareKonumu = e.Location;
                    pnlHarita.Invalidate();
                    return;
                }
            }

            // Sürükleme yoksa farenin altındaki 3D izometrik kareyi vurgula
            // (İnşa modunda zemin karesini kullan ki yüksek binaların çatısı yan parsele tıklamayı engellemesin!)
            int r, c;
            bool kareBulundu = (!string.IsNullOrEmpty(aktifInsaTuru) && aktifInsaTuru != "SIL")
                ? renderer.EkrandanZeminKaresiBul(pnlHarita.Width, pnlHarita.Height, e.Location, motor, out r, out c)
                : renderer.EkrandanHaritaKaresiBul(pnlHarita.Width, pnlHarita.Height, e.Location, motor, out r, out c);
            if (kareBulundu)
            {
                if (r != fareSatir || c != fareSutun)
                {
                    fareSatir = r;
                    fareSutun = c;
                    pnlHarita.Invalidate();
                }
            }
            else if (fareSatir != -1 || fareSutun != -1)
            {
                fareSatir = -1;
                fareSutun = -1;
                pnlHarita.Invalidate();
            }
        }

        private void pnlHarita_MouseUp(object sender, MouseEventArgs e)
        {
            pnlHarita.Cursor = Cursors.Hand;

            if (e.Button == MouseButtons.Right && bolgeSurukleAktif)
            {
                int minR = Math.Min(bolgeBasR, bolgeSonR);
                int maxR = Math.Max(bolgeBasR, bolgeSonR);
                int minC = Math.Min(bolgeBasC, bolgeSonC);
                int maxC = Math.Max(bolgeBasC, bolgeSonC);
                int parselH = Math.Min(8, maxR - minR + 1);
                int parselW = Math.Min(8, maxC - minC + 1);

                if (!string.IsNullOrEmpty(aktifInsaTuru) && aktifInsaTuru.StartsWith("BOLGE_"))
                {
                    BolgeTipi tip = AktifBolgeTipiGetir();
                    if (motor.Bolgeleme != null)
                    {
                        motor.Bolgeleme.ParselOlusturAralik(motor, minR, minC, minR + parselH - 1, minC + parselW - 1, tip);
                        motor.Bolgeleme.TalepleriHesapla(motor);
                    }
                }
                else
                {
                    Yapi yeniBina = null;
                    if (!string.IsNullOrEmpty(aktifInsaTuru) && aktifInsaTuru.StartsWith("PLUGIN:"))
                    {
                        PluginBinaTanimi pt = PluginKatalogu.Bul(aktifInsaTuru.Substring("PLUGIN:".Length));
                        if (pt != null) yeniBina = new PluginYapi(pt, minR, minC);
                    }
                    else
                    {
                        yeniBina = YeniYapiUret(aktifInsaTuru, minR, minC);
                    }

                    if (yeniBina != null)
                    {
                        yeniBina.BoyutVeMaliyetAyarla(parselH, parselW);
                        string parselMesaj = motor.YapiInsaEt(yeniBina);
                        if (parselMesaj.Contains("gereklidir") || parselMesaj.Contains("uygun değil"))
                        {
                            OyunMesaj.Uyari(this, parselMesaj, yeniBina.Ad + " (" + parselH + "×" + parselW + ")");
                        }
                        seciliSatir = minR;
                        seciliSutun = minC;
                    }
                }

                bolgeSurukleAktif = false;
                renderer.ParselOnizlemeAyarla(false, -1, -1, -1, -1, BolgeTipi.Yok, true);
                ArayuzuGuncelle();
                return;
            }

            if (e.Button == MouseButtons.Right && sagTusBasili)
            {
                if (sagTusSuruklendi)
                {
                    if (suruklemeYolAdedi > 0)
                    {
                        if (aktifInsaTuru == "BORU")
                        {
                            motor.GunlugeYaz(string.Format("[BORU HATTI] {0} kare yer altı su borusu (3 kare genişlik) döşendi (-{1:N0} EcoTL).",
                                suruklemeYolAdedi, suruklemeToplamMaliyet));
                        }
                        else
                        {
                            string tipAdi = AktifYolTipiCiftMi() ? "Çift Şeritli Bulvar" : "Tek Şeritli Yol";
                            motor.GunlugeYaz(string.Format("[ŞERİT YOL] {0} kare {1} düz hat boyunca döşendi (-{2:N0} EcoTL).",
                                suruklemeYolAdedi, tipAdi, suruklemeToplamMaliyet));
                        }
                        motor.MetrikleriGuncelle(false);
                    }
                    ArayuzuGuncelle();
                }
                else if (YolAraciSeciliMi())
                {
                    HaritaTiklamasiniIsle(e.Location);
                }

                sagTusBasili = false;
                sagTusSuruklendi = false;
                yolKilitEkseni = 0;
                return;
            }

            if (e.Button == MouseButtons.Left && solTusBasili && !suruklendiMi)
            {
                HaritaTiklamasiniIsle(e.Location);
            }

            solTusBasili = false;
            suruklendiMi = false;
        }

        private void HaritaTiklamasiniIsle(Point konum)
        {
            int r, c;
            bool insaYerlestirme = !string.IsNullOrEmpty(aktifInsaTuru) && aktifInsaTuru != "SIL";
            bool kareBulundu = insaYerlestirme
                ? renderer.EkrandanZeminKaresiBul(pnlHarita.Width, pnlHarita.Height, konum, motor, out r, out c)
                : renderer.EkrandanHaritaKaresiBul(pnlHarita.Width, pnlHarita.Height, konum, motor, out r, out c);
            if (!kareBulundu)
            {
                return;
            }

            // Yık / Sil modu aktifse tıklanan bina veya yolu doğrudan silip parasını %100 geri verir!
            if (aktifInsaTuru == "SIL")
            {
                Yapi silinecekYapi = motor.HaritaHucresiGetir(r, c);
                if (silinecekYapi != null || motor.YolVarMi(r, c))
                {
                    motor.YapiYik(r, c);
                    seciliSatir = -1;
                    seciliSutun = -1;
                    ArayuzuGuncelle();
                }
                return;
            }

            Yapi mevcut = motor.HaritaHucresiGetir(r, c);
            if (mevcut != null && !insaYerlestirme)
            {
                seciliSatir = mevcut.Satir;
                seciliSutun = mevcut.Sutun;
                if (pnlSeciliBinaKarti != null && string.IsNullOrEmpty(aktifInsaTuru))
                {
                    pnlSeciliBinaKarti.Visible = true;
                    pnlSeciliBinaKarti.BringToFront();
                }
                ArayuzuGuncelle();
                return;
            }

            if (!string.IsNullOrEmpty(aktifInsaTuru))
            {
                if (aktifInsaTuru.StartsWith("PLUGIN:"))
                {
                    string pid = aktifInsaTuru.Substring("PLUGIN:".Length);
                    PluginBinaTanimi tanim = PluginKatalogu.Bul(pid);
                    if (tanim != null)
                    {
                        PluginYapi py = new PluginYapi(tanim, r, c);
                        string pluginMesaj = motor.YapiInsaEt(py);
                        if (pluginMesaj.Contains("gereklidir") || pluginMesaj.Contains("uygun değil"))
                        {
                            OyunMesaj.Uyari(this, pluginMesaj, tanim.Ad);
                        }
                        seciliSatir = r;
                        seciliSutun = c;
                        ArayuzuGuncelle();
                    }
                    return;
                }

                if (aktifInsaTuru.StartsWith("BOLGE_") && motor.Bolgeleme != null)
                {
                    BolgeTipi tip = (aktifInsaTuru == "BOLGE_R") ? BolgeTipi.Konut
                        : (aktifInsaTuru == "BOLGE_C") ? BolgeTipi.Ticaret
                        : (aktifInsaTuru == "BOLGE_I") ? BolgeTipi.Sanayi
                        : BolgeTipi.Yok;
                    motor.Bolgeleme.ParselOlustur(motor, r, c, 3, 3, tip);
                    motor.Bolgeleme.TalepleriHesapla(motor);
                    seciliSatir = r;
                    seciliSutun = c;
                    ArayuzuGuncelle();
                    return;
                }

                if (aktifInsaTuru == "BORU")
                {
                    bool butceUyarisi = false;
                    string sonMesaj = "";
                    for (int dc = -1; dc <= 1; dc++)
                    {
                        int cc = c + dc;
                        if (cc < 0 || cc >= Sabitler.HARITA_SUTUN) continue;
                        string boruMesaj = motor.BoruInsaEt(r, cc);
                        sonMesaj = boruMesaj;
                        if (boruMesaj.Contains("gereklidir"))
                        {
                            butceUyarisi = true;
                            break;
                        }
                    }
                    seciliSatir = r;
                    seciliSutun = c;
                    if (butceUyarisi)
                    {
                        OyunMesaj.Uyari(this, sonMesaj, "Boru Hattı");
                    }
                    ArayuzuGuncelle();
                    return;
                }

                if (aktifInsaTuru == "YOL_TEK" || aktifInsaTuru == "YOL_CIFT")
                {
                    bool ciftMi = (aktifInsaTuru == "YOL_CIFT");
                    string yolMesaj = motor.YolInsaEt(r, c, ciftMi);
                    seciliSatir = r;
                    seciliSutun = c;
                    if (yolMesaj.Contains("gereklidir"))
                    {
                        OyunMesaj.Uyari(this, yolMesaj, "Yol Yapımı");
                    }
                    ArayuzuGuncelle();
                    return;
                }

                if (aktifInsaTuru != null && aktifInsaTuru.StartsWith("YOL_YON_"))
                {
                    YolYonu secilenYon = aktifInsaTuru == "YOL_YON_KUZEY" ? YolYonu.Kuzey
                        : (aktifInsaTuru == "YOL_YON_GUNEY" ? YolYonu.Guney
                        : (aktifInsaTuru == "YOL_YON_DOGU" ? YolYonu.Dogu
                        : (aktifInsaTuru == "YOL_YON_BATI" ? YolYonu.Bati : YolYonu.CiftYonlu)));
                    string yonMesaj = motor.YolYonuAyarla(r, c, secilenYon);
                    seciliSatir = r;
                    seciliSutun = c;
                    lblHaritaModBilgi.Text = yonMesaj;
                    ArayuzuGuncelle();
                    return;
                }

                string insaEdilenTur = aktifInsaTuru;
                Yapi yeni = YeniYapiUret(insaEdilenTur, r, c);
                if (yeni is PeyzajSusu)
                {
                    yeni.YonNo = peyzajYonNo % 4;
                    yeni.YatayAynaliMi = (yeni.YonNo == 1 || yeni.YonNo == 3);
                }
                string mesaj = motor.YapiInsaEt(yeni);
                if (motor.HaritaHucresiGetir(r, c) != null)
                {
                    seciliSatir = r;
                    seciliSutun = c;
                    // Su pompası yerleştirildiğinde inşa modunu kapat -> yer altı boruları otomatik gizlensin
                    if (insaEdilenTur == "SU_POMPASI")
                    {
                        aktifInsaTuru = null;
                        ModBannerGuncelle(null);
                    }
                }
                else
                {
                    OyunMesaj.Uyari(this, mesaj, "İnşa Uyarısı");
                }
                ArayuzuGuncelle();
            }
            else
            {
                seciliSatir = r;
                seciliSutun = c;
                ArayuzuGuncelle();
            }
        }

        private void btnSebekeYukselt_Click(object sender, EventArgs e)
        {
            string mesaj = motor.SebekeKapasitesiYukselt();
            ArayuzuGuncelle();
            OyunMesaj.Bilgi(this, mesaj, "Şehir Elektrik & Su Şebekesi");
        }

        private void btnModIncele_Click(object sender, EventArgs e)
        {
            aktifInsaTuru = null;
            lblHaritaModBilgi.Text = "3D Kamera: Sol Tık Basılı Tutup Sürükleyerek Gezinin | Fare Tekerleği ile Yakınlaşın | Binaya Tıklayıp Seçin";
            pnlHarita.Invalidate();
        }

        private void btnInsaSecim_Click(object sender, EventArgs e)
        {
            Button btn = (Button)sender;
            aktifInsaTuru = btn.Tag.ToString();
            if (aktifInsaTuru == "SIL")
            {
                lblHaritaModBilgi.Text = "Yık / Sil Modu: Silmek istediğiniz bina veya yola sol tıklayın (Maliyetin %100'ü iade edilir!)";
            }
            else if (aktifInsaTuru == "YOL_CIFT")
            {
                lblHaritaModBilgi.Text = "Çift Şeritli Bulvar Modu: Sağ Tık Basılı Tutup İlk Kareyi Seçerek Tek Hat Boyunca Düz Çekin!";
            }
            else if (aktifInsaTuru == "YOL_TEK")
            {
                lblHaritaModBilgi.Text = "Tek Şeritli Yol Modu: Sağ Tık Basılı Tutup İlk Kareyi Seçerek Tek Hat Boyunca Düz Çekin!";
            }
            else
            {
                lblHaritaModBilgi.Text = "3D İnşa Modu: " + btn.Text + " — Boş parsele sol tıklayın (Çıkmak için İnceleme Modu)";
            }
            pnlHarita.Invalidate();
        }

        private Yapi YeniYapiUret(string turKodu, int r, int c)
        {
            switch (turKodu)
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

        private void btnSonrakiTur_Click(object sender, EventArgs e)
        {
            double oncekiB = motor.Butce;
            int oncekiN = motor.Nufus;
            motor.TurIlerlet();
            sonTurButceFarki = motor.Butce - oncekiB;
            sonTurNufusFarki = motor.Nufus - oncekiN;
            ArayuzuGuncelle();
        }

        private void btnOtoSim_Click(object sender, EventArgs e)
        {
            if (tmrOtoSim.Enabled)
            {
                tmrOtoSim.Stop();
                btnOtoSim.Text = "Oto Sim: BAŞLAT";
                btnOtoSim.BackColor = Color.FromArgb(41, 128, 185);
            }
            else
            {
                tmrOtoSim.Start();
                btnOtoSim.Text = "Oto Sim: DURDUR";
                btnOtoSim.BackColor = Color.FromArgb(214, 137, 16);
            }
        }

        private void tmrOtoSim_Tick(object sender, EventArgs e)
        {
            double oncekiB = motor.Butce;
            int oncekiN = motor.Nufus;
            motor.TurIlerlet();
            sonTurButceFarki = motor.Butce - oncekiB;
            sonTurNufusFarki = motor.Nufus - oncekiN;
            ArayuzuGuncelle();
        }

        private void btnGuvenlikTest_Click(object sender, EventArgs e)
        {
            SehirOlayi testOlay;
            testOlaySayaci = (testOlaySayaci + 1) % 3;
            if (testOlaySayaci == 0) testOlay = new HirsizlikOlayi();
            else if (testOlaySayaci == 1) testOlay = new TerorSabotajOlayi();
            else testOlay = new YanginOlayi();

            string sonuc = motor.BelirliOlayTetikle(testOlay);
            ArayuzuGuncelle();
            OyunMesaj.Bilgi(this, sonuc, "Güvenlik Olayı Sonucu");
        }

        private void btnYukselt_Click(object sender, EventArgs e)
        {
            string mesaj = motor.YapiYukselt(seciliSatir, seciliSutun);
            ArayuzuGuncelle();
            if (mesaj.Contains("Yetersiz") || mesaj.Contains("maksimum"))
            {
                OyunMesaj.Uyari(this, mesaj, "Kat Yükseltme");
            }
        }

        private void btnOnar_Click(object sender, EventArgs e)
        {
            string mesaj = motor.YapiOnar(seciliSatir, seciliSutun);
            ArayuzuGuncelle();
            if (mesaj.Contains("Yetersiz"))
            {
                OyunMesaj.Uyari(this, mesaj, "Onarım");
            }
        }

        private void btnOzelEylem_Click(object sender, EventArgs e)
        {
            string mesaj = motor.YapiOzelEylem(seciliSatir, seciliSutun);
            ArayuzuGuncelle();
            OyunMesaj.Bilgi(this, mesaj, "Bina Özel Eylemi");
        }

        private void btnYik_Click(object sender, EventArgs e)
        {
            motor.YapiYik(seciliSatir, seciliSutun);
            seciliSatir = -1;
            seciliSutun = -1;
            if (pnlSeciliBinaKarti != null) pnlSeciliBinaKarti.Visible = false;
            ArayuzuGuncelle();
        }

        private void btnEkonomiForm_Click(object sender, EventArgs e)
        {
            FormEkonomiVeFilo f = new FormEkonomiVeFilo(motor);
            f.ShowDialog(this);
            ArayuzuGuncelle();
        }

        private void btnSanalOdemeForm_Click(object sender, EventArgs e)
        {
            FormSanalOdeme f = new FormSanalOdeme(motor);
            f.ShowDialog(this);
            ArayuzuGuncelle();
        }

        private void btnSorguForm_Click(object sender, EventArgs e)
        {
            FormSorguVeAnaliz f = new FormSorguVeAnaliz(motor, 0);
            f.ShowDialog(this);
            ArayuzuGuncelle();
        }

        private void btnEkipYolHaritasi_Click(object sender, EventArgs e)
        {
            FormSorguVeAnaliz f = new FormSorguVeAnaliz(motor, 4);
            f.ShowDialog(this);
        }
    }
}
