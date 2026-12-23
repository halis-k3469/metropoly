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
        private int fareSutun;
        private bool guvenlikTestSirasiHirsizlik;
        private int testOlaySayaci = -1;

        // 3D Kamera sol tık basılı sürükleme (Pan) durumu
        private bool solTusBasili;
        private bool suruklendiMi;
        private Point ilkBasmaKonumu;
        private Point sonFareKonumu;

        // Cities: Skylines tarzı sağ tık eksen kilitli (tek hat) yol döşeme durumu
        private bool sagTusBasili;
        private bool sagTusSuruklendi;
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
            this.guvenlikTestSirasiHirsizlik = true;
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

            ArayuzuGuncelle();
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
            btnSagPanelAc.Location = new Point(pnlHarita.Width - 28, 66);
            btnSagPanelAc.Visible = true;
            pnlHarita.Invalidate();
        }

        private void btnSagPanelAc_Click(object sender, EventArgs e)
        {
            pnlSagKontrol.Visible = true;
            btnSagPanelAc.Visible = false;
            pnlHarita.Invalidate();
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

            pnlKaynakCubugu.Controls.Add(btnGunZamani);
            pnlKaynakCubugu.Controls.Add(btnKaydet);
            pnlKaynakCubugu.Controls.Add(btnYukle);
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
                        MessageBox.Show("Şehir başarıyla kaydedildi!\r\n" + sfd.FileName, "Kayıt Başarılı",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Kayıt sırasında hata oluştu:\r\n" + ex.Message, "Kayıt Hatası",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                        this.seciliSatir = -1;
                        this.seciliSutun = -1;
                        this.renderer.TrafikSifirla();
                        ArayuzuGuncelle();
                        MessageBox.Show("Kayıtlı şehir başarıyla yüklendi!\r\n" + yuklenen.Baskan.SehirAdi,
                            "Yükleme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Kayıt yüklenirken hata oluştu:\r\n" + ex.Message, "Yükleme Hatası",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            float fdt = (float)dt;

            // Araç hareketleri her karede (~33 FPS) gerçek deltaTime ile akıcı ilerler
            renderer.SivilTrafigiGuncelle(motor, fdt);
            bool aracDurumDegisti = motor.GorevAraclariniGuncelle(fdt);

            // Eski 90ms bazlı sayaç ve çevre animasyonları (polis devriye, yıkıntı yeşermesi, dalga/alev hızı) aynı hızda kalır
            sabitTickBirikim += dt;
            while (sabitTickBirikim >= 0.090)
            {
                sabitTickBirikim -= 0.090;
                renderer.AnimasyonIlerlet();
                if (motor.AracVeAcilDurumlariGuncelle(renderer.AnimasyonAdimi))
                {
                    aracDurumDegisti = true;
                }
            }

            if (aracDurumDegisti)
            {
                ArayuzuGuncelle();
            }

            bool tamamlananOldu;
            bool insaatAktif = motor.InsaatlariGuncelle(40.0 * dt, out tamamlananOldu);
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
                        lblSeciliBilgi.Text = string.Format("{0} ({1}) — Parsel [{2},{3}]\r\nDurum: ŞANTİYE İNŞAATI DEVAM EDİYOR (%{4})\r\nİskele ve vinç kuruldu, yaklaşık 2-3 sn içinde tamamlanır.",
                            s.Ad, s.Kod, s.Satir + 1, s.Sutun + 1, yuzdeTam);
                    }
                }
            }
            else if (sonInsaatYuzdeTam != -1)
            {
                sonSeciliInsaatKodu = null;
                sonInsaatYuzdeTam = -1;
            }

            pnlHarita.Invalidate();
        }

        private void ArayuzuGuncelle()
        {
            lblSehirBaslik.Text = motor.Baskan.SehirAdi.ToUpper() + " (" + motor.Baskan.KullaniciAdi + ")";
            string zamanMetni = motor.MevcutGunZamani == GunZamani.Gunduz ? "Gündüz"
                : (motor.MevcutGunZamani == GunZamani.Aksam ? "Akşam" : "Gece");
            lblTurHava.Text = string.Format("Tur {0}  |  {1}  |  Mevsim: {2}  |  Hava: {3}",
                motor.Tur, zamanMetni, motor.MevcutMevsim, motor.MevcutHava);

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
            else
            {
                lblSeciliBilgi.Text = "20x20 doğal adadan bir binaya tıklayın veya soldan yapı seçip yeşil alana inşa başlatın.";
                btnYukselt.Enabled = false;
                btnYukselt.Text = "Kat Yükselt";
                btnOnar.Enabled = false;
                btnOzelEylem.Enabled = false;
                btnYik.Enabled = false;
            }

            MisyonListesiniGuncelle();
            GunlukListesiniGuncelle();

            pnlKaynakCubugu.Invalidate();
            pnlHarita.Invalidate();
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
            int bildirimSagSinir = (btnGunZamani != null) ? btnGunZamani.Left : btnSebekeYukselt.Left;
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
                seciliSatir, seciliSutun, fareSatir, fareSutun, !string.IsNullOrEmpty(aktifInsaTuru));
        }

        private void pnlHarita_MouseDown(object sender, MouseEventArgs e)
        {
            pnlHarita.Focus();

            if (e.Button == MouseButtons.Right)
            {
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
                    renderer.EkrandanZeminKaresiBul(pnlHarita.Width, pnlHarita.Height, e.Location, out yolBaslangicSatir, out yolBaslangicSutun);
                    sonYolSatir = yolBaslangicSatir;
                    sonYolSutun = yolBaslangicSutun;
                }
                return;
            }

            if (e.Button != MouseButtons.Left) return;

            // 1) Harita üstü HUD butonları kontrolü (< , > , Merkeze Dön, Mini Harita)
            if (renderer.RectSolDondur.Contains(e.Location))
            {
                renderer.HaritayiDondur(-1);
                pnlHarita.Invalidate();
                return;
            }
            if (renderer.RectSagDondur.Contains(e.Location))
            {
                renderer.HaritayiDondur(1);
                pnlHarita.Invalidate();
                return;
            }
            if (renderer.RectKameraSifirla.Contains(e.Location))
            {
                renderer.KamerayiSifirla();
                pnlHarita.Invalidate();
                return;
            }
            if (renderer.MiniHaritadanOdakla(e.Location, pnlHarita.Width, pnlHarita.Height))
            {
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
            return aktifInsaTuru == "YOL_TEK" || aktifInsaTuru == "YOL_CIFT";
        }

        private bool AktifYolTipiCiftMi()
        {
            return aktifInsaTuru == "YOL_CIFT";
        }

        private void BirimYolUygula(int r, int c, bool ciftMi)
        {
            double maliyet;
            bool butceYetersiz;
            if (motor.YolBirimDoseSessiz(r, c, ciftMi, out maliyet, out butceYetersiz))
            {
                suruklemeYolAdedi++;
                suruklemeToplamMaliyet += maliyet;
            }
            else if (butceYetersiz)
            {
                lblHaritaModBilgi.Text = "Bütçe sınırına ulaşıldı! Sağ tık şerit yol döşeme durakladı.";
            }
        }

        /// <summary>
        /// Cities: Skylines tarzı eksen kilitli (tek hat) düz yol çekme:
        /// Sadece (r0,c0) ile (r1,c1) arasındaki düz satır veya sütun karelerini döşer.
        /// </summary>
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

                BirimYolUygula(curR, curC, ciftMi);
            }
        }

        private void pnlHarita_MouseMove(object sender, MouseEventArgs e)
        {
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
                    if (renderer.EkrandanZeminKaresiBul(pnlHarita.Width, pnlHarita.Height, e.Location, out zr, out zc))
                    {
                        if (yolBaslangicSatir < 0 || yolBaslangicSutun < 0)
                        {
                            yolBaslangicSatir = zr;
                            yolBaslangicSutun = zc;
                            sonYolSatir = zr;
                            sonYolSutun = zc;
                        }

                        if (!suruklemeBaslangicDosendi)
                        {
                            BirimYolUygula(yolBaslangicSatir, yolBaslangicSutun, ciftMi);
                            suruklemeBaslangicDosendi = true;
                        }

                        // İlk komşu kareye çekildiği an yönü (satır veya sütun) kilitle!
                        if (yolKilitEkseni == 0 && (zr != yolBaslangicSatir || zc != yolBaslangicSutun))
                        {
                            int farkR = Math.Abs(zr - yolBaslangicSatir);
                            int farkC = Math.Abs(zc - yolBaslangicSutun);
                            yolKilitEkseni = (farkC >= farkR) ? 1 : 2;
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
                    sonFareKonumu = e.Location;
                    pnlHarita.Invalidate();
                    return;
                }
            }

            // Sürükleme yoksa farenin altındaki 3D izometrik kareyi vurgula
            int r, c;
            if (renderer.EkrandanHaritaKaresiBul(pnlHarita.Width, pnlHarita.Height, e.Location, motor, out r, out c))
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

            if (e.Button == MouseButtons.Right && sagTusBasili)
            {
                if (sagTusSuruklendi)
                {
                    if (suruklemeYolAdedi > 0)
                    {
                        string tipAdi = AktifYolTipiCiftMi() ? "Çift Şeritli Bulvar" : "Tek Şeritli Yol";
                        motor.GunlugeYaz(string.Format("[ŞERİT YOL] {0} kare {1} düz hat boyunca döşendi (-{2:N0} EcoTL).",
                            suruklemeYolAdedi, tipAdi, suruklemeToplamMaliyet));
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
            if (!renderer.EkrandanHaritaKaresiBul(pnlHarita.Width, pnlHarita.Height, konum, motor, out r, out c))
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
            if (mevcut != null)
            {
                seciliSatir = r;
                seciliSutun = c;
                ArayuzuGuncelle();
                return;
            }

            if (!string.IsNullOrEmpty(aktifInsaTuru))
            {
                if (aktifInsaTuru == "YOL_TEK" || aktifInsaTuru == "YOL_CIFT")
                {
                    bool ciftMi = (aktifInsaTuru == "YOL_CIFT");
                    string yolMesaj = motor.YolInsaEt(r, c, ciftMi);
                    seciliSatir = r;
                    seciliSutun = c;
                    if (yolMesaj.Contains("gereklidir"))
                    {
                        MessageBox.Show(yolMesaj, "Yol Yapımı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    ArayuzuGuncelle();
                    return;
                }

                Yapi yeni = YeniYapiUret(aktifInsaTuru, r, c);
                string mesaj = motor.YapiInsaEt(yeni);
                if (motor.HaritaHucresiGetir(r, c) != null)
                {
                    seciliSatir = r;
                    seciliSutun = c;
                }
                else
                {
                    MessageBox.Show(mesaj, "İnşa Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            MessageBox.Show(mesaj, "Şehir Elektrik & Su Şebekesi", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                case "APARTMAN": return new EkoApartman(r, c);
                case "GOKDELEN": return new Gokdelen(r, c);
                case "OKUL": return new SaglikVeEgitimMerkezi(r, c);
                case "PARK": return new SehirParki(r, c);
                case "DONUSUM": return new GeriDonusumMerkezi(r, c);
                case "FABRIKA": return new SanayiTesisi(r, c);
                case "POLIS": return new PolisMerkezi(r, c);
                case "ITFAIYE": return new ItfaiyeMerkezi(r, c);
                case "ASKERI": return new AskeriKomutanlik(r, c);
                default: return null;
            }
        }

        private void btnSonrakiTur_Click(object sender, EventArgs e)
        {
            motor.TurIlerlet();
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
            motor.TurIlerlet();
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
            MessageBox.Show(sonuc, "Güvenlik Olayı Sonucu", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnYukselt_Click(object sender, EventArgs e)
        {
            string mesaj = motor.YapiYukselt(seciliSatir, seciliSutun);
            ArayuzuGuncelle();
            if (mesaj.Contains("Yetersiz") || mesaj.Contains("maksimum"))
            {
                MessageBox.Show(mesaj, "Kat Yükseltme");
            }
        }

        private void btnOnar_Click(object sender, EventArgs e)
        {
            string mesaj = motor.YapiOnar(seciliSatir, seciliSutun);
            ArayuzuGuncelle();
            if (mesaj.Contains("Yetersiz"))
            {
                MessageBox.Show(mesaj, "Onarım");
            }
        }

        private void btnOzelEylem_Click(object sender, EventArgs e)
        {
            string mesaj = motor.YapiOzelEylem(seciliSatir, seciliSutun);
            ArayuzuGuncelle();
            MessageBox.Show(mesaj, "Bina Özel Eylemi");
        }

        private void btnYik_Click(object sender, EventArgs e)
        {
            motor.YapiYik(seciliSatir, seciliSutun);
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
