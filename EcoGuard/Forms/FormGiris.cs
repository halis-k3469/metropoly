using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using EcoGuard.Engine;
using EcoGuard.Models;

namespace EcoGuard.Forms
{
    /// <summary>
    /// Titreşimsiz (DoubleBuffered) ana menü paneli.
    /// </summary>
    internal class OyunMenuPaneli : Panel
    {
        public OyunMenuPaneli()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            UpdateStyles();
        }
    }

    /// <summary>
    /// Belediye Başkanı giriş ve doğrulama formu (iki aşamalı oyun ana menüsü).
    /// (Müfredat: Kullanıcı adı >= 5 karakter, şifrede Char.IsDigit ve Char.IsUpper doğrulaması)
    /// Üye 3 sorumluluk alanı.
    /// </summary>
    public partial class FormGiris : Form
    {
        private bool sifreGorunur;
        private readonly Timer tmrMenuAnim;
        private float animFaz;
        private Image arkaPlanGorsel;

        // Tek pencere oyun host durumu ve F11 tam ekran durumu
        private FormAnaSehir aktifOyunFormu;
        private bool tamEkranMi;
        private FormBorderStyle oncekiKenarStili = FormBorderStyle.Sizable;
        private FormWindowState oncekiPencereDurumu = FormWindowState.Normal;
        private Rectangle oncekiPencereAlani;

        // Oyun açılışında pikselleşme / yarım çizim görüntüsünü gizleyen şık geçiş perdesi
        private OyunMenuPaneli pnlGecis;
        private readonly Timer tmrGecis;
        private int gecisAdim;
        private const int GECIS_TOPLAM_ADIM = 10;
        private string gecisBaslik = "METROPOLY";
        private string gecisAltYazi = "Şehir hazırlanıyor...";

        // Özel cam kart buton dikdörtgenleri ve hover takibi
        private readonly Rectangle[] menuButonAlanlari = new Rectangle[4];
        private int hoverIndeks = -1;

        public FormGiris()
        {
            InitializeComponent();
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            UpdateStyles();

            ArkaPlanGorseliniYukle();
            MenuButonAlanlariniHesapla();

            pnlYeniSehirForm.Paint += PnlYeniSehirForm_Paint;

            // Çok yavaş ve zarif logo nefes animasyonu (~30 FPS)
            tmrMenuAnim = new Timer();
            tmrMenuAnim.Interval = 33;
            tmrMenuAnim.Tick += TmrMenuAnim_Tick;
            tmrMenuAnim.Start();

            // Şık oyun geçiş perdesi (ilk kare hazır olana kadar pikselleşmeyi tamamen gizler)
            pnlGecis = new OyunMenuPaneli();
            pnlGecis.Dock = DockStyle.Fill;
            pnlGecis.BackColor = Color.FromArgb(14, 34, 46);
            pnlGecis.Visible = false;
            pnlGecis.Paint += PnlGecis_Paint;
            Controls.Add(pnlGecis);

            tmrGecis = new Timer();
            tmrGecis.Interval = 28;
            tmrGecis.Tick += TmrGecis_Tick;

            Resize += (s, e) =>
            {
                MenuButonAlanlariniHesapla();
                YeniSehirKartiniOrtala();
                lblSurum.Location = new Point(18, Math.Max(10, pnlAnaMenu.Height - 30));
                lblEkipBilgi.Location = new Point(Math.Max(280, pnlAnaMenu.Width - 340), Math.Max(10, pnlAnaMenu.Height - 30));
                pnlAnaMenu.Invalidate();
            };

            FormClosing += (s, e) =>
            {
                tmrMenuAnim.Stop();
                tmrMenuAnim.Dispose();
                tmrGecis.Stop();
                tmrGecis.Dispose();
                OyunFormunuTemizle();
                if (arkaPlanGorsel != null)
                {
                    arkaPlanGorsel.Dispose();
                    arkaPlanGorsel = null;
                }
            };
        }

        private void GecisPerdesiGoster(string baslik, string altYazi)
        {
            gecisBaslik = baslik;
            gecisAltYazi = altYazi;
            gecisAdim = 0;
            pnlGecis.Visible = true;
            pnlGecis.BringToFront();
            pnlGecis.Refresh();
            tmrGecis.Start();
        }

        private void TmrGecis_Tick(object sender, EventArgs e)
        {
            gecisAdim++;
            pnlGecis.Invalidate();
            if (gecisAdim >= GECIS_TOPLAM_ADIM)
            {
                tmrGecis.Stop();
                pnlGecis.Visible = false;
            }
        }

        private void PnlGecis_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = pnlGecis.Width;
            int h = pnlGecis.Height;

            // Koyu zümrüt / lacivert gradyan arka plan
            using (LinearGradientBrush arka = new LinearGradientBrush(
                new Rectangle(0, 0, Math.Max(1, w), Math.Max(1, h)),
                Color.FromArgb(14, 48, 44),
                Color.FromArgb(10, 22, 34),
                90f))
            {
                g.FillRectangle(arka, 0, 0, w, h);
            }

            // Ortada altın METROPOLY + şehir adı + zarif ilerleme çubuğu
            using (Font baslikFont = new Font("Segoe UI Black", 34F, FontStyle.Bold))
            using (Font altFont = new Font("Segoe UI", 12F, FontStyle.Bold))
            using (LinearGradientBrush altin = new LinearGradientBrush(
                new Rectangle(0, h / 2 - 70, Math.Max(1, w), 56),
                Color.FromArgb(255, 248, 214),
                Color.FromArgb(245, 185, 76),
                90f))
            using (SolidBrush acik = new SolidBrush(Color.FromArgb(209, 242, 235)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(gecisBaslik, baslikFont, altin, new RectangleF(0, h / 2 - 72, w, 58), sf);
                g.DrawString(gecisAltYazi, altFont, acik, new RectangleF(0, h / 2 - 10, w, 28), sf);
            }

            int barW = 280;
            int barH = 8;
            int barX = (w - barW) / 2;
            int barY = h / 2 + 32;
            float oran = Math.Min(1f, (gecisAdim + 1) / (float)GECIS_TOPLAM_ADIM);

            using (GraphicsPath arkaBar = YuvarlatilmisDikdortgen(new RectangleF(barX, barY, barW, barH), 4f))
            using (SolidBrush arkaFirca = new SolidBrush(Color.FromArgb(90, 255, 255, 255)))
            {
                g.FillPath(arkaFirca, arkaBar);
            }
            if (oran > 0.02f)
            {
                using (GraphicsPath doluBar = YuvarlatilmisDikdortgen(new RectangleF(barX, barY, Math.Max(8f, barW * oran), barH), 4f))
                using (LinearGradientBrush doluFirca = new LinearGradientBrush(
                    new Rectangle(barX, barY, barW, barH),
                    Color.FromArgb(74, 222, 128),
                    Color.FromArgb(56, 189, 248),
                    0f))
                {
                    g.FillPath(doluFirca, doluBar);
                }
            }
        }

        private void YeniSehirKartiniOrtala()
        {
            if (pnlYeniSehirForm == null) return;
            pnlYeniSehirForm.Location = new Point(
                Math.Max(0, (ClientSize.Width - pnlYeniSehirForm.Width) / 2),
                Math.Max(0, (ClientSize.Height - pnlYeniSehirForm.Height) / 2));
        }

        private void TamEkranDegistir()
        {
            if (!tamEkranMi)
            {
                oncekiKenarStili = FormBorderStyle;
                oncekiPencereDurumu = WindowState;
                oncekiPencereAlani = Bounds;

                // Gerçek kenarlıksız tam ekran
                if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
                tamEkranMi = true;
            }
            else
            {
                FormBorderStyle = oncekiKenarStili;
                WindowState = oncekiPencereDurumu;
                if (oncekiPencereDurumu == FormWindowState.Normal && !oncekiPencereAlani.IsEmpty)
                {
                    Bounds = oncekiPencereAlani;
                }
                tamEkranMi = false;
            }
        }

        private void OyunFormunuTemizle()
        {
            if (aktifOyunFormu != null)
            {
                FormAnaSehir eski = aktifOyunFormu;
                aktifOyunFormu = null;
                eski.FormClosed -= AnaForm_FormClosed;
                pnlOyunHost.Controls.Remove(eski);
                eski.Close();
                eski.Dispose();
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // F11 her ekranda tam ekranı açar / kapatır
            if (keyData == Keys.F11)
            {
                TamEkranDegistir();
                return true;
            }

            // Oyun ekranındayken ESC tuşu hiçbir onay sormadan anında ana menüye döner
            if (keyData == Keys.Escape && aktifOyunFormu != null && pnlOyunHost.Visible)
            {
                AnaMenuyeDon();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void ArkaPlanGorseliniYukle()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("EcoGuard.Assets.menu_arkaplan.jpg"))
                {
                    if (s != null)
                    {
                        using (Image ham = Image.FromStream(s))
                        {
                            arkaPlanGorsel = new Bitmap(ham);
                        }
                    }
                }
            }
            catch
            {
                arkaPlanGorsel = null;
            }
        }

        private void MenuButonAlanlariniHesapla()
        {
            int kartW = 316;
            int kartX = (Math.Max(360, pnlAnaMenu.Width) - kartW) / 2;
            int kartY = Math.Max(185, (pnlAnaMenu.Height - 280) / 2 + 66);
            int basY = kartY + 18;
            int btnW = kartW - 36;
            int btnH = 52;
            int aralik = 12;

            for (int i = 0; i < 4; i++)
            {
                menuButonAlanlari[i] = new Rectangle(kartX + 18, basY + i * (btnH + aralik), btnW, btnH);
            }
        }

        private void TmrMenuAnim_Tick(object sender, EventArgs e)
        {
            if (!Visible || !pnlAnaMenu.Visible) return;
            // Çok yavaş nefes alma (~13 sn tam döngü)
            animFaz += 0.016f;
            pnlAnaMenu.Invalidate(new Rectangle(0, 0, pnlAnaMenu.Width, 198));
        }

        private void btnSifreGoster_Click(object sender, EventArgs e)
        {
            sifreGorunur = !sifreGorunur;
            txtSifre.PasswordChar = sifreGorunur ? '\0' : '●';
            btnSifreGoster.Text = sifreGorunur ? "◎" : "◉";
        }

        private void pnlAnaMenu_MouseMove(object sender, MouseEventArgs e)
        {
            int yeniHover = -1;
            for (int i = 0; i < menuButonAlanlari.Length; i++)
            {
                if (menuButonAlanlari[i].Contains(e.Location))
                {
                    yeniHover = i;
                    break;
                }
            }

            if (yeniHover != hoverIndeks)
            {
                hoverIndeks = yeniHover;
                pnlAnaMenu.Cursor = (hoverIndeks >= 0 && hoverIndeks != 2) ? Cursors.Hand : Cursors.Default;
                pnlAnaMenu.Invalidate();
            }
        }

        private void pnlAnaMenu_MouseLeave(object sender, EventArgs e)
        {
            if (hoverIndeks != -1)
            {
                hoverIndeks = -1;
                pnlAnaMenu.Cursor = Cursors.Default;
                pnlAnaMenu.Invalidate();
            }
        }

        private void pnlAnaMenu_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;

            if (menuButonAlanlari[0].Contains(e.Location))
            {
                btnMenuYeniSehir_Click(sender, EventArgs.Empty);
            }
            else if (menuButonAlanlari[1].Contains(e.Location))
            {
                btnDemoSehir_Click(sender, EventArgs.Empty);
            }
            else if (menuButonAlanlari[3].Contains(e.Location))
            {
                Close();
            }
        }

        private void PnlYeniSehirForm_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = pnlYeniSehirForm.Width;
            int h = pnlYeniSehirForm.Height;

            // 1) Koyu lacivert-slate oyun kartı gradyan gövdesi
            using (LinearGradientBrush arka = new LinearGradientBrush(
                new Rectangle(0, 0, w, h),
                Color.FromArgb(24, 46, 62),
                Color.FromArgb(14, 28, 40),
                90f))
            {
                g.FillRectangle(arka, 0, 0, w, h);
            }

            // 2) Altın/bronz dış çerçeve + iç turkuaz ince çizgi
            using (Pen disAltin = new Pen(Color.FromArgb(217, 174, 92), 3.0f))
            {
                g.DrawRectangle(disAltin, 2, 2, w - 5, h - 5);
            }
            using (Pen icCizgi = new Pen(Color.FromArgb(70, 125, 211, 252), 1.2f))
            {
                g.DrawRectangle(icCizgi, 7, 7, w - 15, h - 15);
            }

            // 3) 4 köşede küçük altın-turkuaz elmas köşe süsleri
            PointF[] koseler = { new PointF(9, 9), new PointF(w - 10, 9), new PointF(9, h - 10), new PointF(w - 10, h - 10) };
            using (SolidBrush elmasFirca = new SolidBrush(Color.FromArgb(56, 189, 248)))
            using (Pen elmasKenar = new Pen(Color.FromArgb(245, 208, 120), 1.6f))
            {
                foreach (PointF k in koseler)
                {
                    PointF[] elmas = { new PointF(k.X, k.Y - 6), new PointF(k.X + 6, k.Y), new PointF(k.X, k.Y + 6), new PointF(k.X - 6, k.Y) };
                    g.FillPolygon(elmasFirca, elmas);
                    g.DrawPolygon(elmasKenar, elmas);
                }
            }

            // 4) Üst orta armalı METROPOLY — Belediye Başkanı Girişi şeridi
            using (GraphicsPath serit = YuvarlatilmisDikdortgen(new RectangleF(58, 16, w - 116, 74), 14f))
            using (LinearGradientBrush seritArka = new LinearGradientBrush(
                new Rectangle(58, 16, w - 116, 74),
                Color.FromArgb(22, 42, 68),
                Color.FromArgb(14, 28, 48),
                90f))
            using (Pen seritKenar = new Pen(Color.FromArgb(234, 190, 102), 2.4f))
            {
                g.FillPath(seritArka, serit);
                g.DrawPath(seritKenar, serit);
            }

            // Minik altın yaprak/defne detayları
            using (SolidBrush yaprak = new SolidBrush(Color.FromArgb(74, 222, 128)))
            {
                g.FillEllipse(yaprak, 66, 36, 12, 22);
                g.FillEllipse(yaprak, w - 78, 36, 12, 22);
            }

            using (Font baslikFont = new Font("Segoe UI Black", 22F, FontStyle.Bold))
            using (Font altFont = new Font("Segoe UI", 9.5F, FontStyle.Bold))
            using (LinearGradientBrush altinYazi = new LinearGradientBrush(
                new Rectangle(0, 22, w, 40),
                Color.FromArgb(255, 248, 214),
                Color.FromArgb(245, 185, 76),
                90f))
            using (SolidBrush altYazi = new SolidBrush(Color.FromArgb(203, 228, 244)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString("METROPOLY", baslikFont, altinYazi, new RectangleF(0, 20, w, 42), sf);
                g.DrawString("— Belediye Başkanı Girişi —", altFont, altYazi, new RectangleF(0, 61, w, 20), sf);
            }

            // 5) 3 adet oyunvari koyu yuvarlatılmış giriş satırı kutusu + sol ikonlar
            RectangleF[] satirlar =
            {
                new RectangleF(34, 132, 392, 38),
                new RectangleF(34, 206, 342, 38),
                new RectangleF(34, 296, 342, 38)
            };
            using (SolidBrush kutuArka = new SolidBrush(Color.FromArgb(30, 50, 68)))
            using (Pen kutuKenar = new Pen(Color.FromArgb(100, 152, 186), 1.6f))
            {
                foreach (RectangleF r in satirlar)
                {
                    using (GraphicsPath kp = YuvarlatilmisDikdortgen(r, 9f))
                    {
                        g.FillPath(kutuArka, kp);
                        g.DrawPath(kutuKenar, kp);
                    }
                }
            }

            // Sol ikon 1: Altın rozet (Başkan Kullanıcı Adı)
            using (SolidBrush rozet = new SolidBrush(Color.FromArgb(245, 185, 76)))
            using (SolidBrush rozetIc = new SolidBrush(Color.FromArgb(30, 50, 68)))
            {
                g.FillEllipse(rozet, 44, 141, 18, 18);
                g.FillEllipse(rozetIc, 49, 146, 8, 8);
                g.FillRectangle(rozet, 48, 157, 4, 7);
                g.FillRectangle(rozet, 54, 157, 4, 7);
            }

            // Sol ikon 2: Kilit (Yönetim Şifresi)
            using (SolidBrush kilitGovde = new SolidBrush(Color.FromArgb(148, 184, 208)))
            using (Pen kilitKemeri = new Pen(Color.FromArgb(148, 184, 208), 2.2f))
            {
                g.DrawArc(kilitKemeri, 47, 214, 12, 12, 180, 180);
                g.FillRectangle(kilitGovde, 44, 221, 18, 14);
            }

            // Sol ikon 3: Şehir binaları (Kurulacak Şehir Adı)
            using (SolidBrush b1 = new SolidBrush(Color.FromArgb(148, 184, 208)))
            using (SolidBrush b2 = new SolidBrush(Color.FromArgb(196, 220, 236)))
            {
                g.FillRectangle(b1, 44, 311, 8, 15);
                g.FillRectangle(b2, 53, 305, 9, 21);
            }
        }

        private void FormGiris_Load(object sender, EventArgs e)
        {
            cmbZorluk.Items.Add("Kolay (8.500 EcoTL)");
            cmbZorluk.Items.Add("Normal (6.000 EcoTL)");
            cmbZorluk.Items.Add("Zor (4.200 EcoTL)");
            cmbZorluk.SelectedIndex = 1;
        }

        private void btnOrnekDoldur_Click(object sender, EventArgs e)
        {
            txtKullaniciAdi.Text = "BaskanHalis";
            txtSifre.Text = "Eco2026";
            txtSehirAdi.Text = "Metropoly Vadisi";
            lblHata.Text = "";
        }

        private bool GirisBilgileriniDogrula(out string kullaniciAdi, out string sehirAdi, out OyunZorlugu zorluk)
        {
            kullaniciAdi = txtKullaniciAdi.Text.Trim();
            string sifre = txtSifre.Text;
            sehirAdi = txtSehirAdi.Text.Trim();
            zorluk = (OyunZorlugu)cmbZorluk.SelectedIndex;

            if (kullaniciAdi.Length < 5)
            {
                lblHata.Text = "Kullanıcı adı en az 5 karakter olmalıdır!";
                return false;
            }

            bool rakamVar = false;
            bool buyukHarfVar = false;
            foreach (char c in sifre)
            {
                if (Char.IsDigit(c)) rakamVar = true;
                if (Char.IsUpper(c)) buyukHarfVar = true;
            }

            if (!rakamVar || !buyukHarfVar)
            {
                lblHata.Text = "Şifre en az 1 büyük harf (A-Z) ve en az 1 rakam (0-9) içermelidir!";
                return false;
            }

            if (string.IsNullOrWhiteSpace(sehirAdi))
            {
                lblHata.Text = "Lütfen şehrinize bir ad veriniz!";
                return false;
            }

            lblHata.Text = "";
            return true;
        }

        private void OyunuBaslat(bool demoModu)
        {
            string kullaniciAdi;
            string sehirAdi;
            OyunZorlugu zorluk;

            if (!GirisBilgileriniDogrula(out kullaniciAdi, out sehirAdi, out zorluk))
            {
                return;
            }

            SehirMotoru motor = new SehirMotoru(kullaniciAdi, sehirAdi, zorluk);
            if (demoModu)
            {
                motor.DemoSehirOlustur();
            }

            OyunFormunuTemizle();

            // Önce şık geçiş perdesini göster; oyun arka planda tamamen yerleşip çizilene kadar pikselleşme görünmez
            tmrMenuAnim.Stop();
            GecisPerdesiGoster("METROPOLY", sehirAdi + " hazırlanıyor...");

            pnlOyunHost.SuspendLayout();
            aktifOyunFormu = new FormAnaSehir(motor);
            aktifOyunFormu.TopLevel = false;
            aktifOyunFormu.FormBorderStyle = FormBorderStyle.None;
            aktifOyunFormu.Dock = DockStyle.Fill;
            aktifOyunFormu.FormClosed += new FormClosedEventHandler(AnaForm_FormClosed);

            pnlAnaMenu.Visible = false;
            pnlYeniSehirForm.Visible = false;
            pnlOyunHost.Controls.Clear();
            pnlOyunHost.Controls.Add(aktifOyunFormu);
            pnlOyunHost.Visible = true;
            pnlOyunHost.ResumeLayout(true);
            this.Text = "METROPOLY — " + sehirAdi;

            // Pencere boyutu hiç değiştirilmez; perde arkasında form hazır olur
            aktifOyunFormu.Show();
            pnlGecis.BringToFront();
        }

        private void AnaMenuyeDon()
        {
            GecisPerdesiGoster("METROPOLY", "Ana menüye dönülüyor...");
            OyunFormunuTemizle();
            pnlOyunHost.Visible = false;
            pnlYeniSehirForm.Visible = false;
            pnlAnaMenu.Visible = true;
            this.Text = "METROPOLY — Ana Menü";
            pnlGecis.BringToFront();
            tmrMenuAnim.Start();
        }

        private void AnaForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            if (aktifOyunFormu != null)
            {
                AnaMenuyeDon();
            }
        }

        private void btnMenuYeniSehir_Click(object sender, EventArgs e)
        {
            lblHata.Text = "";
            pnlAnaMenu.Visible = false;
            pnlYeniSehirForm.Visible = true;
            pnlYeniSehirForm.BringToFront();
            this.Text = "METROPOLY — Yeni Şehir Kur";
            txtKullaniciAdi.Focus();
        }

        private void btnGeri_Click(object sender, EventArgs e)
        {
            lblHata.Text = "";
            pnlYeniSehirForm.Visible = false;
            pnlAnaMenu.Visible = true;
            this.Text = "METROPOLY — Ana Menü";
        }

        private void pnlAnaMenu_Paint(object sender, PaintEventArgs e)
        {
            ArkaPlanCiz(e.Graphics, pnlAnaMenu.Width, pnlAnaMenu.Height, true);
        }

        private void FormGiris_Paint(object sender, PaintEventArgs e)
        {
            ArkaPlanCiz(e.Graphics, ClientSize.Width, ClientSize.Height, false);
        }

        private static GraphicsPath YuvarlatilmisDikdortgen(RectangleF r, float cap)
        {
            GraphicsPath p = new GraphicsPath();
            float d = cap * 2f;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private void ArkaPlanCiz(Graphics g, int w, int h, bool menuIcerigiCiz)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 1) Tam ekran izometrik şehir arka planı
            if (arkaPlanGorsel != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.DrawImage(arkaPlanGorsel, 0, 0, w, h);
            }
            else
            {
                using (LinearGradientBrush arka = new LinearGradientBrush(
                    new Rectangle(0, 0, w, h),
                    Color.FromArgb(20, 74, 62),
                    Color.FromArgb(10, 22, 30),
                    90f))
                {
                    g.FillRectangle(arka, 0, 0, w, h);
                }
            }

            // 2) Logo ve butonların net okunması için hafif koyu vignette / alt gölge
            using (LinearGradientBrush ustGolge = new LinearGradientBrush(
                new Rectangle(0, 0, w, 210),
                Color.FromArgb(120, 10, 24, 38),
                Color.FromArgb(0, 10, 24, 38),
                90f))
            {
                g.FillRectangle(ustGolge, 0, 0, w, 210);
            }
            using (LinearGradientBrush altGolge = new LinearGradientBrush(
                new Rectangle(0, h - 60, w, 60),
                Color.FromArgb(0, 8, 20, 32),
                Color.FromArgb(150, 8, 20, 32),
                90f))
            {
                g.FillRectangle(altGolge, 0, h - 60, w, 60);
            }

            if (!menuIcerigiCiz) return;

            // 3) Üstte büyük 3D koyu lacivert ekstrüzyonlu, sıcak altın-krem METROPOLY logosu (yavaş nefes animasyonu)
            float olcek = 1.0f + (float)Math.Sin(animFaz) * 0.014f;
            var durum = g.Save();
            g.TranslateTransform(w * 0.5f, 112f);
            g.RotateTransform(-2.4f);
            g.ScaleTransform(olcek, olcek);

            // Logonun üstüne minik sarı inşaat vinci (referans görsel dokunuşu!)
            using (Pen vincKalem = new Pen(Color.FromArgb(245, 185, 36), 3.2f))
            using (Pen vincInce = new Pen(Color.FromArgb(217, 150, 16), 1.8f))
            {
                g.DrawLine(vincKalem, 152, -34, 152, -88);
                g.DrawLine(vincKalem, 162, -34, 162, -88);
                g.DrawLine(vincKalem, 128, -82, 224, -82);
                g.DrawLine(vincInce, 157, -96, 128, -82);
                g.DrawLine(vincInce, 157, -96, 224, -82);
                g.DrawLine(vincInce, 212, -82, 212, -62);
            }

            using (FontFamily aile = new FontFamily("Segoe UI Black"))
            using (StringFormat sf = new StringFormat())
            using (GraphicsPath anaYol = new GraphicsPath())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                float emBoyut = 66f * g.DpiY / 72f;
                anaYol.AddString("METROPOLY", aile, (int)FontStyle.Bold, emBoyut, new RectangleF(-460f, -54f, 920f, 108f), sf);

                // Kalın 3D lacivert blok ekstrüzyonu
                using (GraphicsPath katman = new GraphicsPath())
                {
                    int derinlik = 12;
                    for (int i = derinlik; i >= 1; i--)
                    {
                        using (Matrix m = new Matrix())
                        {
                            m.Translate(i * 0.9f, i * 1.1f);
                            katman.Reset();
                            katman.AddPath(anaYol, false);
                            katman.Transform(m);
                        }
                        Color katRenk = (i > 8)
                            ? Color.FromArgb(240, 12, 26, 48)
                            : Color.FromArgb(255, 22, 48, 84);
                        using (SolidBrush kb = new SolidBrush(katRenk))
                        {
                            g.FillPath(kb, katman);
                        }
                    }
                }

                // Kalın koyu lacivert dış kontur
                using (Pen disKontur = new Pen(Color.FromArgb(14, 30, 56), 11f))
                {
                    disKontur.LineJoin = LineJoin.Round;
                    g.DrawPath(disKontur, anaYol);
                }

                // Sıcak krem-altın gradyan dolgu
                using (LinearGradientBrush onYuz = new LinearGradientBrush(
                    new Rectangle(-360, -48, 720, 96),
                    Color.FromArgb(255, 248, 214),
                    Color.FromArgb(251, 191, 96),
                    90f))
                {
                    g.FillPath(onYuz, anaYol);
                }

                // İnce parlak iç vurgu
                using (Pen parlak = new Pen(Color.FromArgb(150, 255, 255, 240), 2.0f))
                {
                    parlak.LineJoin = LineJoin.Round;
                    g.DrawPath(parlak, anaYol);
                }
            }
            g.Restore(durum);

            // 4) Ortada yarı saydam koyu cam menü kartı (pencere boyutuna göre dinamik ortalı)
            int kartW = 316;
            int kartH = 280;
            int kartX = (w - kartW) / 2;
            int kartY = Math.Max(185, (h - kartH) / 2 + 66);
            RectangleF kartRect = new RectangleF(kartX, kartY, kartW, kartH);

            using (GraphicsPath kartGolge = YuvarlatilmisDikdortgen(new RectangleF(kartX + 4, kartY + 6, kartW, kartH), 16f))
            using (SolidBrush gb = new SolidBrush(Color.FromArgb(95, 6, 16, 28)))
            {
                g.FillPath(gb, kartGolge);
            }

            using (GraphicsPath kartYol = YuvarlatilmisDikdortgen(kartRect, 16f))
            using (SolidBrush kb = new SolidBrush(Color.FromArgb(208, 26, 48, 66)))
            using (Pen kk = new Pen(Color.FromArgb(130, 148, 195, 218), 2.0f))
            {
                g.FillPath(kb, kartYol);
                g.DrawPath(kk, kartYol);
            }

            // 5) 4 adet renkli özel ikonlu yuvarlatılmış buton
            string[] metinler = { "Yeni Şehir Kur", "Hazır Demo Şehir", "Son Şehrini Yükle", "Çıkış" };
            for (int i = 0; i < 4; i++)
            {
                Rectangle r = menuButonAlanlari[i];
                bool hover = (hoverIndeks == i && i != 2);
                bool pasif = (i == 2);

                Color ustRenk = pasif
                    ? Color.FromArgb(150, 52, 72, 88)
                    : (hover ? Color.FromArgb(238, 64, 96, 120) : Color.FromArgb(228, 44, 70, 92));
                Color altRenk = pasif
                    ? Color.FromArgb(150, 38, 54, 68)
                    : (hover ? Color.FromArgb(238, 48, 76, 98) : Color.FromArgb(228, 34, 54, 74));

                using (GraphicsPath bp = YuvarlatilmisDikdortgen(r, 11f))
                using (LinearGradientBrush bb = new LinearGradientBrush(r, ustRenk, altRenk, 90f))
                using (Pen bk = new Pen(hover ? Color.FromArgb(220, 186, 230, 253) : Color.FromArgb(120, 130, 170, 195), hover ? 2.2f : 1.4f))
                {
                    g.FillPath(bb, bp);
                    g.DrawPath(bk, bp);
                }

                // Özel vektör ikon
                MenuIkonuCiz(g, i, r.X + 14, r.Y + 11);

                // Buton metni
                Color yaziRenk = pasif ? Color.FromArgb(180, 200, 215) : Color.White;
                using (Font f = new Font("Segoe UI", 12F, FontStyle.Bold))
                using (SolidBrush yb = new SolidBrush(yaziRenk))
                using (StringFormat sf = new StringFormat())
                {
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(metinler[i], f, yb, new RectangleF(r.X + 54, r.Y, r.Width - 62, r.Height), sf);
                }
            }
        }

        private static void MenuIkonuCiz(Graphics g, int tip, float x, float y)
        {
            if (tip == 0)
            {
                // Yeşil bina + artı ikonu (Yeni Şehir Kur)
                using (SolidBrush b1 = new SolidBrush(Color.FromArgb(74, 222, 128)))
                using (SolidBrush b2 = new SolidBrush(Color.FromArgb(22, 163, 74)))
                using (Pen arti = new Pen(Color.White, 2.2f))
                {
                    g.FillRectangle(b2, x + 2, y + 8, 12, 20);
                    g.FillRectangle(b1, x + 11, y + 2, 13, 26);
                    g.FillEllipse(b2, x + 16, y + 15, 14, 14);
                    g.DrawLine(arti, x + 23, y + 18, x + 23, y + 26);
                    g.DrawLine(arti, x + 19, y + 22, x + 27, y + 22);
                }
            }
            else if (tip == 1)
            {
                // Mavi oynat/demo ikonu (Hazır Demo Şehir)
                using (SolidBrush mb = new SolidBrush(Color.FromArgb(56, 189, 248)))
                using (SolidBrush wb = new SolidBrush(Color.White))
                {
                    g.FillEllipse(mb, x + 1, y + 2, 26, 26);
                    PointF[] ucgen = { new PointF(x + 11, y + 9), new PointF(x + 21, y + 15), new PointF(x + 11, y + 21) };
                    g.FillPolygon(wb, ucgen);
                }
            }
            else if (tip == 2)
            {
                // Mavi-gri disket ikonu (Son Şehrini Yükle - Yakında)
                using (SolidBrush db = new SolidBrush(Color.FromArgb(96, 140, 185)))
                using (SolidBrush acik = new SolidBrush(Color.FromArgb(214, 228, 242)))
                {
                    g.FillRectangle(db, x + 3, y + 3, 22, 24);
                    g.FillRectangle(acik, x + 7, y + 3, 12, 9);
                    g.FillRectangle(acik, x + 6, y + 16, 16, 9);
                }
            }
            else
            {
                // Kırmızı çıkış kapısı ikonu
                using (SolidBrush kb = new SolidBrush(Color.FromArgb(248, 113, 113)))
                using (Pen ok = new Pen(Color.White, 2.3f))
                {
                    g.FillRectangle(kb, x + 3, y + 3, 16, 24);
                    g.DrawLine(ok, x + 13, y + 15, x + 26, y + 15);
                    g.DrawLine(ok, x + 22, y + 11, x + 26, y + 15);
                    g.DrawLine(ok, x + 22, y + 19, x + 26, y + 15);
                }
            }
        }

        private void btnYeniSehir_Click(object sender, EventArgs e)
        {
            OyunuBaslat(false);
        }

        private void btnDemoSehir_Click(object sender, EventArgs e)
        {
            // Demo modunda boşsa otomatik örnek kullanıcı doldur
            if (string.IsNullOrWhiteSpace(txtKullaniciAdi.Text) || string.IsNullOrWhiteSpace(txtSifre.Text))
            {
                btnOrnekDoldur_Click(sender, e);
            }
            OyunuBaslat(true);
        }
    }
}
