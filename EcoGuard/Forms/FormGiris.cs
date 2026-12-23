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

            // Ana menüde ESC ile Ayarlar & Kayıt menüsünü aç
            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape && aktifOyunFormu == null && pnlAnaMenu.Visible)
                {
                    AyarlarMenusunuAc();
                    e.Handled = true;
                }
            };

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

            // Oyun ekranındayken ESC tuşu önce inşa modunu kapatır, değilse modern ESC / Ayarlar menüsünü açar
            if (keyData == Keys.Escape && aktifOyunFormu != null && pnlOyunHost.Visible)
            {
                aktifOyunFormu.EscTusunuIsle();
                return true;
            }

            // Yalnızca yerel geliştirici erişimine açık zaman atlama kısayolu (Ctrl+Shift+T)
            if (keyData == (Keys.Control | Keys.Shift | Keys.T)
                && aktifOyunFormu != null
                && pnlOyunHost.Visible
                && FormZamanHilesi.YetkiliMi())
            {
                aktifOyunFormu.GelistiriciZamanHilesiAc();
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
            int solX = Math.Max(46, Math.Min(96, pnlAnaMenu.Width / 16));
            int h = Math.Max(520, pnlAnaMenu.Height);
            int btnW = Math.Min(360, Math.Max(300, pnlAnaMenu.Width / 3 - 40));
            int btnH = 62;
            int aralik = 12;
            int basY = Math.Max(228, (h - (4 * btnH + 3 * aralik)) / 2 + 54);

            for (int i = 0; i < 4; i++)
            {
                menuButonAlanlari[i] = new Rectangle(solX, basY + i * (btnH + aralik), btnW, btnH);
            }
        }

        private void TmrMenuAnim_Tick(object sender, EventArgs e)
        {
            if (!Visible || !pnlAnaMenu.Visible) return;
            animFaz += 0.03f;
            pnlAnaMenu.Invalidate(new Rectangle(0, 0, Math.Min(560, pnlAnaMenu.Width), 220));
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
                OyunAyarlari.TikSesiCal();
                btnMenuYeniSehir_Click(sender, EventArgs.Empty);
            }
            else if (menuButonAlanlari[1].Contains(e.Location))
            {
                OyunAyarlari.TikSesiCal();
                btnDemoSehir_Click(sender, EventArgs.Empty);
            }
            else if (menuButonAlanlari[2].Contains(e.Location))
            {
                OyunAyarlari.TikSesiCal();
                AyarlarMenusunuAc();
            }
            else if (menuButonAlanlari[3].Contains(e.Location))
            {
                OyunAyarlari.TikSesiCal();
                Close();
            }
        }

        private void AyarlarMenusunuAc()
        {
            using (FormEscMenu menu = new FormEscMenu(false))
            {
                menu.ShowDialog(this);
                if (menu.Sonuc == EscMenuSonucu.Yukle)
                {
                    KayitDosyasindanBaslat();
                }
            }
        }

        private void KayitDosyasindanBaslat()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "METROPOLY Kaydı Yükle";
                ofd.Filter = "METROPOLY Kayıt Dosyası (*.egsave)|*.egsave|Tüm Dosyalar (*.*)|*.*";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    SehirMotoru motor = SehirMotoru.OyunuYukle(ofd.FileName);
                    OyunFormunuTemizle();
                    tmrMenuAnim.Stop();
                    GecisPerdesiGoster("METROPOLY", motor.Baskan.SehirAdi + " yükleniyor...");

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
                    this.Text = "METROPOLY — " + motor.Baskan.SehirAdi;

                    aktifOyunFormu.Show();
                    pnlGecis.BringToFront();
                }
                catch (Exception ex)
                {
                    OyunMesaj.Hata(this, "Kayıt yüklenirken hata oluştu:\r\n" + ex.Message, "Yükleme Hatası");
                }
            }
        }

        private void PnlYeniSehirForm_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            int w = pnlYeniSehirForm.Width;
            int h = pnlYeniSehirForm.Height;

            // 1) Modern koyu cam gövde (Alt HUD ve ESC menüsüyle birebir uyumlu)
            using (LinearGradientBrush arka = new LinearGradientBrush(
                new Rectangle(0, 0, w, h),
                Color.FromArgb(20, 35, 48),
                Color.FromArgb(10, 18, 26),
                90f))
            {
                g.FillRectangle(arka, 0, 0, w, h);
            }

            // 2) Üstte ince parlayan teal → mavi vurgu şeridi
            using (LinearGradientBrush serit = new LinearGradientBrush(
                new Rectangle(0, 0, w, 4),
                Color.FromArgb(45, 212, 191),
                Color.FromArgb(56, 189, 248),
                0f))
            {
                g.FillRectangle(serit, 0, 0, w, 4);
            }

            // 3) İnce dış kenarlık
            using (Pen kenar = new Pen(Color.FromArgb(100, 94, 234, 212), 1.4f))
            {
                g.DrawRectangle(kenar, 1, 1, w - 3, h - 3);
            }

            // 4) Temiz modern başlık alanı (kaba altın/elmas süsleri olmadan)
            using (Font rozetFont = new Font("Segoe UI", 7.5F, FontStyle.Bold))
            using (Font baslikFont = new Font("Segoe UI", 22F, FontStyle.Bold))
            using (Font altFont = new Font("Segoe UI", 9F, FontStyle.Regular))
            using (SolidBrush teal = new SolidBrush(Color.FromArgb(94, 234, 212)))
            using (SolidBrush beyaz = new SolidBrush(Color.FromArgb(244, 248, 252)))
            using (SolidBrush gri = new SolidBrush(Color.FromArgb(148, 168, 184)))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString("●  YENİ ŞEHİR KURULUMU", rozetFont, teal, new RectangleF(0, 16, w, 16), sf);
                g.DrawString("METROPOLY", baslikFont, beyaz, new RectangleF(0, 32, w, 38), sf);
                g.DrawString("Belediye Başkanı Girişi", altFont, gri, new RectangleF(0, 69, w, 18), sf);
            }

            using (Pen ayrac = new Pen(Color.FromArgb(46, 70, 88), 1f))
            {
                g.DrawLine(ayrac, 34, 96, w - 34, 96);
            }

            // 5) 3 adet temiz koyu yuvarlatılmış giriş kutusu + sade vektör ikonlar
            RectangleF[] satirlar =
            {
                new RectangleF(34, 132, 392, 38),
                new RectangleF(34, 206, 342, 38),
                new RectangleF(34, 296, 342, 38)
            };
            using (SolidBrush kutuArka = new SolidBrush(Color.FromArgb(15, 26, 36)))
            using (Pen kutuKenar = new Pen(Color.FromArgb(62, 92, 114), 1.2f))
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

            // Sol ikon 1: Kullanıcı profili
            using (SolidBrush ib = new SolidBrush(Color.FromArgb(94, 234, 212)))
            {
                g.FillEllipse(ib, 48, 141, 10, 10);
                g.FillPie(ib, 44, 152, 18, 15, 180, 180);
            }

            // Sol ikon 2: Kilit
            using (SolidBrush kilitGovde = new SolidBrush(Color.FromArgb(125, 211, 252)))
            using (Pen kilitKemeri = new Pen(Color.FromArgb(125, 211, 252), 2.0f))
            {
                g.DrawArc(kilitKemeri, 47, 214, 12, 12, 180, 180);
                g.FillRectangle(kilitGovde, 44, 222, 18, 12);
            }

            // Sol ikon 3: Şehir binaları
            using (SolidBrush b1 = new SolidBrush(Color.FromArgb(134, 239, 172)))
            using (SolidBrush b2 = new SolidBrush(Color.FromArgb(74, 222, 128)))
            {
                g.FillRectangle(b1, 44, 311, 8, 14);
                g.FillRectangle(b2, 53, 305, 9, 20);
            }
        }

        private void FormGiris_Load(object sender, EventArgs e)
        {
            cmbZorluk.Items.Add("Kolay (8.500 EcoTL)");
            cmbZorluk.Items.Add("Normal (6.000 EcoTL)");
            cmbZorluk.Items.Add("Zor (4.200 EcoTL)");
            cmbZorluk.SelectedIndex = 1;
            if (lblSurum != null) lblSurum.Visible = false;
            if (lblEkipBilgi != null) lblEkipBilgi.Visible = false;
            MenuButonAlanlariniHesapla();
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
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // 1) Tam ekran izometrik şehir arka planı — ORANTILI (Cover / Center-Crop, sıfır sündürme!)
            if (arkaPlanGorsel != null)
            {
                float imgOran = arkaPlanGorsel.Width / (float)arkaPlanGorsel.Height;
                float ekranOran = w / (float)Math.Max(1, h);
                float srcX = 0f, srcY = 0f, srcW = arkaPlanGorsel.Width, srcH = arkaPlanGorsel.Height;

                if (ekranOran > imgOran)
                {
                    srcH = arkaPlanGorsel.Width / ekranOran;
                    srcY = (arkaPlanGorsel.Height - srcH) * 0.5f;
                }
                else
                {
                    srcW = arkaPlanGorsel.Height * ekranOran;
                    srcX = (arkaPlanGorsel.Width - srcW) * 0.5f;
                }

                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(arkaPlanGorsel,
                    new RectangleF(0, 0, w, h),
                    new RectangleF(srcX, srcY, srcW, srcH),
                    GraphicsUnit.Pixel);
            }
            else
            {
                using (LinearGradientBrush arka = new LinearGradientBrush(
                    new Rectangle(0, 0, w, h),
                    Color.FromArgb(20, 56, 66),
                    Color.FromArgb(10, 22, 30),
                    90f))
                {
                    g.FillRectangle(arka, 0, 0, w, h);
                }
            }

            if (!menuIcerigiCiz)
            {
                using (SolidBrush perde = new SolidBrush(Color.FromArgb(128, 8, 18, 28)))
                {
                    g.FillRectangle(perde, 0, 0, w, h);
                }
                return;
            }

            // 2) Modern asimetrik sol sinematik gradyan: sağdaki güzel şehir manzarası açık ve parlak kalır,
            //    soldaki logo ve menü butonları kristal netlikte okunur!
            int gradGen = Math.Max(520, (int)(w * 0.62f));
            using (LinearGradientBrush solGradyan = new LinearGradientBrush(
                new Rectangle(0, 0, gradGen, h),
                Color.FromArgb(232, 9, 20, 30),
                Color.FromArgb(0, 9, 20, 30),
                0f))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[]
                {
                    Color.FromArgb(234, 9, 20, 30),
                    Color.FromArgb(182, 12, 26, 38),
                    Color.FromArgb(0, 12, 26, 38)
                };
                cb.Positions = new float[] { 0f, 0.52f, 1f };
                solGradyan.InterpolationColors = cb;
                g.FillRectangle(solGradyan, 0, 0, gradGen, h);
            }

            // İnce alt şerit gölgesi (GDI+ wrap seam olmadan)
            using (LinearGradientBrush altGolge = new LinearGradientBrush(
                new Rectangle(0, h - 58, w, 58),
                Color.FromArgb(0, 8, 18, 28),
                Color.FromArgb(165, 8, 18, 28),
                90f))
            {
                altGolge.WrapMode = WrapMode.TileFlipXY;
                g.FillRectangle(altGolge, 0, h - 57, w, 57);
            }

            MenuButonAlanlariniHesapla();
            int solX = menuButonAlanlari[0].X;
            int basY = menuButonAlanlari[0].Y;

            // 3) Modern, düz, güçlü tipografik METROPOLY başlığı (eğik WordArt / çubuk vinç yok!)
            float nabiz = 0.78f + (float)Math.Sin(animFaz) * 0.22f;
            using (SolidBrush nokta = new SolidBrush(Color.FromArgb((int)(255 * nabiz), 52, 211, 153)))
            using (Font ustEtiketFont = new Font("Segoe UI", 8.5F, FontStyle.Bold))
            using (SolidBrush etiketYazi = new SolidBrush(Color.FromArgb(110, 231, 210)))
            {
                g.FillEllipse(nokta, solX + 2, basY - 122, 8, 8);
                g.DrawString("SÜRDÜRÜLEBİLİR ŞEHİR SİMÜLASYONU", ustEtiketFont, etiketYazi, solX + 16, basY - 126);
            }

            using (Font logoFont = new Font("Segoe UI Black", 40F, FontStyle.Bold))
            using (SolidBrush golge = new SolidBrush(Color.FromArgb(115, 0, 0, 0)))
            {
                RectangleF logoRect = new RectangleF(solX - 3, basY - 106, 480, 68);
                g.DrawString("METROPOLY", logoFont, golge, new RectangleF(logoRect.X + 2, logoRect.Y + 4, logoRect.Width, logoRect.Height));
                using (LinearGradientBrush onYuz = new LinearGradientBrush(
                    logoRect,
                    Color.FromArgb(255, 255, 255),
                    Color.FromArgb(228, 240, 246),
                    90f))
                {
                    g.DrawString("METROPOLY", logoFont, onYuz, logoRect);
                }
            }

            // İnce camgöbeği → altın vurgu çizgisi
            using (LinearGradientBrush cizgiFirca = new LinearGradientBrush(
                new Rectangle(solX, basY - 34, 160, 4),
                Color.FromArgb(45, 212, 191),
                Color.FromArgb(0, 56, 189, 248),
                0f))
            {
                g.FillRectangle(cizgiFirca, solX, basY - 34, 160, 3);
            }

            using (Font mottoFont = new Font("Segoe UI", 9.5F, FontStyle.Regular))
            using (SolidBrush mottoYazi = new SolidBrush(Color.FromArgb(196, 214, 228)))
            {
                g.DrawString("Şehrini tasarla, doğayı koru, metropolünü büyüt.", mottoFont, mottoYazi, solX + 1, basY - 24);
            }

            // 4) 4 adet şık modern cam buton (alt açıklamalı + sol vurgu şeritli + vektör ikonlu)
            string[] basliklar = { "Yeni Şehir Kur", "Hazır Demo Şehir", "Ayarlar & Kayıt", "Çıkış" };
            string[] aciklamalar =
            {
                "Sıfırdan kendi eko-şehrini inşa et",
                "Kurulu canlı metropolü hemen keşfet",
                "Grafik, ses, müzik ve kayıt yükle",
                "Uygulamadan çıkış yap"
            };
            Color[] vurgular =
            {
                Color.FromArgb(45, 212, 191),
                Color.FromArgb(56, 189, 248),
                Color.FromArgb(250, 204, 21),
                Color.FromArgb(248, 113, 113)
            };

            for (int i = 0; i < 4; i++)
            {
                Rectangle r = menuButonAlanlari[i];
                bool hover = (hoverIndeks == i);
                bool anaCta = (i == 0);
                int kayma = hover ? 6 : 0;
                Rectangle drawR = new Rectangle(r.X + kayma, r.Y, r.Width, r.Height);

                Color c1, c2, kenarRenk;
                if (anaCta)
                {
                    c1 = hover ? Color.FromArgb(242, 24, 174, 152) : Color.FromArgb(232, 16, 148, 134);
                    c2 = hover ? Color.FromArgb(242, 16, 134, 132) : Color.FromArgb(232, 12, 112, 118);
                    kenarRenk = hover ? Color.FromArgb(230, 153, 246, 228) : Color.FromArgb(165, 94, 234, 212);
                }
                else
                {
                    c1 = hover ? Color.FromArgb(228, 32, 54, 72) : Color.FromArgb(196, 16, 30, 44);
                    c2 = hover ? Color.FromArgb(228, 22, 40, 56) : Color.FromArgb(196, 12, 22, 34);
                    kenarRenk = hover ? Color.FromArgb(200, vurgular[i]) : Color.FromArgb(88, 130, 165, 190);
                }

                // Hafif gölge
                using (GraphicsPath golgeYol = YuvarlatilmisDikdortgen(new RectangleF(drawR.X + 2, drawR.Y + 4, drawR.Width, drawR.Height), 12f))
                using (SolidBrush gb = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
                {
                    g.FillPath(gb, golgeYol);
                }

                // Gövde + ince kenarlık
                using (GraphicsPath bp = YuvarlatilmisDikdortgen(drawR, 12f))
                using (LinearGradientBrush bb = new LinearGradientBrush(drawR, c1, c2, 90f))
                using (Pen bk = new Pen(kenarRenk, hover ? 1.8f : 1.1f))
                {
                    g.FillPath(bb, bp);
                    g.DrawPath(bk, bp);
                }

                // Hover'da sol dikey renkli vurgu çubuğu
                if (hover && !anaCta)
                {
                    using (GraphicsPath bar = YuvarlatilmisDikdortgen(new RectangleF(drawR.X + 4, drawR.Y + 12, 4, drawR.Height - 24), 2f))
                    using (SolidBrush sb = new SolidBrush(vurgular[i]))
                    {
                        g.FillPath(sb, bar);
                    }
                }

                // İkon yuvası (yuvarlak yumuşak rozet)
                Rectangle ikonKutu = new Rectangle(drawR.X + 16, drawR.Y + 12, 38, 38);
                using (SolidBrush ikb = new SolidBrush(anaCta ? Color.FromArgb(52, 255, 255, 255) : Color.FromArgb(30, vurgular[i])))
                {
                    g.FillEllipse(ikb, ikonKutu);
                }
                MenuIkonuCiz(g, i, ikonKutu.X + 5, ikonKutu.Y + 5, anaCta ? Color.White : vurgular[i]);

                // Başlık ve alt açıklama
                using (Font bf = new Font("Segoe UI", 11.5F, FontStyle.Bold))
                using (Font af = new Font("Segoe UI", 8F, FontStyle.Regular))
                using (SolidBrush yb = new SolidBrush(Color.White))
                using (SolidBrush ab = new SolidBrush(anaCta ? Color.FromArgb(224, 250, 244) : Color.FromArgb(156, 178, 196)))
                {
                    g.DrawString(basliklar[i], bf, yb, drawR.X + 66, drawR.Y + 11);
                    g.DrawString(aciklamalar[i], af, ab, drawR.X + 66, drawR.Y + 34);
                }

                // Sağ ok göstergesi
                using (Pen okP = new Pen(hover ? Color.White : Color.FromArgb(110, 203, 213, 225), 1.8f))
                {
                    okP.StartCap = LineCap.Round;
                    okP.EndCap = LineCap.Round;
                    int ox = drawR.Right - 22;
                    int oy = drawR.Y + drawR.Height / 2;
                    g.DrawLine(okP, ox - 3, oy - 5, ox + 2, oy);
                    g.DrawLine(okP, ox + 2, oy, ox - 3, oy + 5);
                }
            }

            // 5) Alt köşe temiz bilgi çubuğu
            using (Font surumFont = new Font("Segoe UI", 8F, FontStyle.Bold))
            using (SolidBrush surumYazi = new SolidBrush(Color.FromArgb(206, 232, 240)))
            using (SolidBrush pillArka = new SolidBrush(Color.FromArgb(155, 10, 20, 30)))
            using (StringFormat pillSf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                string surumMetin = "METROPOLY  ·  v2.0";
                SizeF sSz = g.MeasureString(surumMetin, surumFont);
                RectangleF solPill = new RectangleF(solX, h - 38, sSz.Width + 28, 26);
                using (GraphicsPath sp = YuvarlatilmisDikdortgen(solPill, 13f))
                {
                    g.FillPath(pillArka, sp);
                }
                g.DrawString(surumMetin, surumFont, surumYazi, solPill, pillSf);

                string ipucu = "F11  Tam Ekran     ·     ESC  Ayarlar";
                SizeF ipSz = g.MeasureString(ipucu, surumFont);
                RectangleF sagPill = new RectangleF(w - ipSz.Width - 48, h - 38, ipSz.Width + 28, 26);
                using (GraphicsPath sp2 = YuvarlatilmisDikdortgen(sagPill, 13f))
                {
                    g.FillPath(pillArka, sp2);
                }
                g.DrawString(ipucu, surumFont, surumYazi, sagPill, pillSf);
            }
        }

        private static void MenuIkonuCiz(Graphics g, int tip, float x, float y, Color renk)
        {
            float cx = x + 14f;
            float cy = y + 14f;
            using (SolidBrush b = new SolidBrush(renk))
            using (Pen p = new Pen(renk, 2.0f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;

                if (tip == 0)
                {
                    // Modern bina + artı (Yeni Şehir Kur)
                    g.FillRectangle(b, cx - 8, cy - 3, 7, 11);
                    g.FillRectangle(b, cx + 1, cy - 8, 7, 16);
                    using (Pen arti = new Pen(Color.FromArgb(14, 122, 116), 2.0f))
                    {
                        g.DrawLine(arti, cx + 4.5f, cy - 2, cx + 4.5f, cy + 4);
                        g.DrawLine(arti, cx + 1.5f, cy + 1, cx + 7.5f, cy + 1);
                    }
                }
                else if (tip == 1)
                {
                    // Modern oynat üçgeni (Hazır Demo Şehir)
                    PointF[] tri = { new PointF(cx - 5, cy - 7), new PointF(cx + 8, cy), new PointF(cx - 5, cy + 7) };
                    g.FillPolygon(b, tri);
                }
                else if (tip == 2)
                {
                    // Gerçek dişli çark (Ayarlar & Kayıt)
                    using (Pen disP = new Pen(renk, 3.0f))
                    using (SolidBrush icDelik = new SolidBrush(Color.FromArgb(20, 34, 48)))
                    {
                        disP.StartCap = LineCap.Round;
                        disP.EndCap = LineCap.Round;
                        for (int k = 0; k < 8; k++)
                        {
                            double rad = k * Math.PI / 4.0;
                            float dx = (float)Math.Cos(rad) * 8.5f;
                            float dy = (float)Math.Sin(rad) * 8.5f;
                            g.DrawLine(disP, cx + dx * 0.6f, cy + dy * 0.6f, cx + dx, cy + dy);
                        }
                        g.DrawEllipse(p, cx - 5.5f, cy - 5.5f, 11, 11);
                        g.FillEllipse(icDelik, cx - 2.8f, cy - 2.8f, 5.6f, 5.6f);
                    }
                }
                else
                {
                    // Minimal çıkış kapısı + ok
                    g.DrawLine(p, cx - 6, cy - 7, cx + 1, cy - 7);
                    g.DrawLine(p, cx - 6, cy - 7, cx - 6, cy + 7);
                    g.DrawLine(p, cx - 6, cy + 7, cx + 1, cy + 7);
                    g.DrawLine(p, cx - 2, cy, cx + 8, cy);
                    g.DrawLine(p, cx + 4, cy - 4, cx + 8, cy);
                    g.DrawLine(p, cx + 4, cy + 4, cx + 8, cy);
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
