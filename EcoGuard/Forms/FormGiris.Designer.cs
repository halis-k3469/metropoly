namespace EcoGuard.Forms
{
    partial class FormGiris
    {
        private System.ComponentModel.IContainer components = null;

        // Aşama 1: Ana Menü Paneli (çift tamponlu, tam ekran şehir arka planı + cam kart)
        private OyunMenuPaneli pnlAnaMenu;
        private System.Windows.Forms.Label lblSurum;
        private System.Windows.Forms.Label lblEkipBilgi;

        // Aşama 2: Yeni Şehir Kur Form Paneli
        private System.Windows.Forms.Panel pnlYeniSehirForm;
        private System.Windows.Forms.Label lblFormBaslik;
        private System.Windows.Forms.Label lblFormAltBaslik;
        private System.Windows.Forms.Label lblKullanici;
        private System.Windows.Forms.TextBox txtKullaniciAdi;
        private System.Windows.Forms.Label lblSifre;
        private System.Windows.Forms.TextBox txtSifre;
        private System.Windows.Forms.Button btnSifreGoster;
        private System.Windows.Forms.Label lblSifreKurali;
        private System.Windows.Forms.Label lblSehirAdi;
        private System.Windows.Forms.TextBox txtSehirAdi;
        private System.Windows.Forms.Label lblZorluk;
        private System.Windows.Forms.ComboBox cmbZorluk;
        private System.Windows.Forms.Button btnOrnekDoldur;
        private System.Windows.Forms.Button btnYeniSehir;
        private System.Windows.Forms.Button btnGeri;
        private System.Windows.Forms.Button btnDemoSehir;
        private System.Windows.Forms.Label lblHata;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.pnlAnaMenu = new OyunMenuPaneli();
            this.lblEkipBilgi = new System.Windows.Forms.Label();
            this.lblSurum = new System.Windows.Forms.Label();
            this.pnlYeniSehirForm = new System.Windows.Forms.Panel();
            this.lblHata = new System.Windows.Forms.Label();
            this.btnGeri = new System.Windows.Forms.Button();
            this.btnYeniSehir = new System.Windows.Forms.Button();
            this.btnOrnekDoldur = new System.Windows.Forms.Button();
            this.cmbZorluk = new System.Windows.Forms.ComboBox();
            this.lblZorluk = new System.Windows.Forms.Label();
            this.txtSehirAdi = new System.Windows.Forms.TextBox();
            this.lblSehirAdi = new System.Windows.Forms.Label();
            this.lblSifreKurali = new System.Windows.Forms.Label();
            this.btnSifreGoster = new System.Windows.Forms.Button();
            this.txtSifre = new System.Windows.Forms.TextBox();
            this.lblSifre = new System.Windows.Forms.Label();
            this.txtKullaniciAdi = new System.Windows.Forms.TextBox();
            this.lblKullanici = new System.Windows.Forms.Label();
            this.lblFormAltBaslik = new System.Windows.Forms.Label();
            this.lblFormBaslik = new System.Windows.Forms.Label();
            this.btnDemoSehir = new System.Windows.Forms.Button();
            this.pnlAnaMenu.SuspendLayout();
            this.pnlYeniSehirForm.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlAnaMenu (Logo, yarı saydam cam kart ve 4 ikonlu buton doğrudan çift tamponlu çizilir)
            // 
            this.pnlAnaMenu.BackColor = System.Drawing.Color.FromArgb(18, 36, 48);
            this.pnlAnaMenu.Controls.Add(this.lblSurum);
            this.pnlAnaMenu.Controls.Add(this.lblEkipBilgi);
            this.pnlAnaMenu.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlAnaMenu.Location = new System.Drawing.Point(0, 0);
            this.pnlAnaMenu.Name = "pnlAnaMenu";
            this.pnlAnaMenu.Size = new System.Drawing.Size(960, 560);
            this.pnlAnaMenu.TabIndex = 0;
            this.pnlAnaMenu.Paint += new System.Windows.Forms.PaintEventHandler(this.pnlAnaMenu_Paint);
            this.pnlAnaMenu.MouseMove += new System.Windows.Forms.MouseEventHandler(this.pnlAnaMenu_MouseMove);
            this.pnlAnaMenu.MouseLeave += new System.EventHandler(this.pnlAnaMenu_MouseLeave);
            this.pnlAnaMenu.MouseClick += new System.Windows.Forms.MouseEventHandler(this.pnlAnaMenu_MouseClick);
            // 
            // lblSurum
            // 
            this.lblSurum.BackColor = System.Drawing.Color.Transparent;
            this.lblSurum.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.lblSurum.ForeColor = System.Drawing.Color.FromArgb(236, 253, 245);
            this.lblSurum.Location = new System.Drawing.Point(18, 530);
            this.lblSurum.Name = "lblSurum";
            this.lblSurum.Size = new System.Drawing.Size(260, 20);
            this.lblSurum.TabIndex = 0;
            this.lblSurum.Text = "v1.0  |  Üye 1, 2, 3";
            // 
            // lblEkipBilgi
            // 
            this.lblEkipBilgi.BackColor = System.Drawing.Color.Transparent;
            this.lblEkipBilgi.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.lblEkipBilgi.ForeColor = System.Drawing.Color.FromArgb(236, 253, 245);
            this.lblEkipBilgi.Location = new System.Drawing.Point(620, 530);
            this.lblEkipBilgi.Name = "lblEkipBilgi";
            this.lblEkipBilgi.Size = new System.Drawing.Size(320, 20);
            this.lblEkipBilgi.TabIndex = 1;
            this.lblEkipBilgi.Text = "Nesne Yönelimli Programlama I — Final Projesi";
            this.lblEkipBilgi.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // pnlYeniSehirForm
            // 
            this.pnlYeniSehirForm.BackColor = System.Drawing.Color.FromArgb(245, 248, 250);
            this.pnlYeniSehirForm.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pnlYeniSehirForm.Controls.Add(this.lblHata);
            this.pnlYeniSehirForm.Controls.Add(this.btnGeri);
            this.pnlYeniSehirForm.Controls.Add(this.btnYeniSehir);
            this.pnlYeniSehirForm.Controls.Add(this.btnOrnekDoldur);
            this.pnlYeniSehirForm.Controls.Add(this.cmbZorluk);
            this.pnlYeniSehirForm.Controls.Add(this.lblZorluk);
            this.pnlYeniSehirForm.Controls.Add(this.txtSehirAdi);
            this.pnlYeniSehirForm.Controls.Add(this.lblSehirAdi);
            this.pnlYeniSehirForm.Controls.Add(this.lblSifreKurali);
            this.pnlYeniSehirForm.Controls.Add(this.btnSifreGoster);
            this.pnlYeniSehirForm.Controls.Add(this.txtSifre);
            this.pnlYeniSehirForm.Controls.Add(this.lblSifre);
            this.pnlYeniSehirForm.Controls.Add(this.txtKullaniciAdi);
            this.pnlYeniSehirForm.Controls.Add(this.lblKullanici);
            this.pnlYeniSehirForm.Controls.Add(this.lblFormAltBaslik);
            this.pnlYeniSehirForm.Controls.Add(this.lblFormBaslik);
            this.pnlYeniSehirForm.Location = new System.Drawing.Point(220, 46);
            this.pnlYeniSehirForm.Name = "pnlYeniSehirForm";
            this.pnlYeniSehirForm.Size = new System.Drawing.Size(520, 468);
            this.pnlYeniSehirForm.TabIndex = 1;
            this.pnlYeniSehirForm.Visible = false;
            // 
            // lblFormBaslik
            // 
            this.lblFormBaslik.Font = new System.Drawing.Font("Segoe UI", 18F, System.Drawing.FontStyle.Bold);
            this.lblFormBaslik.ForeColor = System.Drawing.Color.FromArgb(15, 39, 46);
            this.lblFormBaslik.Location = new System.Drawing.Point(34, 20);
            this.lblFormBaslik.Name = "lblFormBaslik";
            this.lblFormBaslik.Size = new System.Drawing.Size(452, 34);
            this.lblFormBaslik.TabIndex = 0;
            this.lblFormBaslik.Text = "Yeni Şehir Kur";
            // 
            // lblFormAltBaslik
            // 
            this.lblFormAltBaslik.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblFormAltBaslik.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblFormAltBaslik.Location = new System.Drawing.Point(36, 54);
            this.lblFormAltBaslik.Name = "lblFormAltBaslik";
            this.lblFormAltBaslik.Size = new System.Drawing.Size(450, 20);
            this.lblFormAltBaslik.TabIndex = 1;
            this.lblFormAltBaslik.Text = "Belediye başkanı hesabını ve şehir ayarlarını gir.";
            // 
            // lblKullanici
            // 
            this.lblKullanici.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblKullanici.ForeColor = System.Drawing.Color.FromArgb(52, 73, 94);
            this.lblKullanici.Location = new System.Drawing.Point(36, 90);
            this.lblKullanici.Name = "lblKullanici";
            this.lblKullanici.Size = new System.Drawing.Size(340, 20);
            this.lblKullanici.TabIndex = 2;
            this.lblKullanici.Text = "Başkan Kullanıcı Adı (En az 5 karakter):";
            // 
            // txtKullaniciAdi
            // 
            this.txtKullaniciAdi.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtKullaniciAdi.Location = new System.Drawing.Point(36, 113);
            this.txtKullaniciAdi.Name = "txtKullaniciAdi";
            this.txtKullaniciAdi.Size = new System.Drawing.Size(446, 26);
            this.txtKullaniciAdi.TabIndex = 3;
            // 
            // lblSifre
            // 
            this.lblSifre.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblSifre.ForeColor = System.Drawing.Color.FromArgb(52, 73, 94);
            this.lblSifre.Location = new System.Drawing.Point(36, 149);
            this.lblSifre.Name = "lblSifre";
            this.lblSifre.Size = new System.Drawing.Size(260, 20);
            this.lblSifre.TabIndex = 4;
            this.lblSifre.Text = "Yönetim Şifresi:";
            // 
            // txtSifre
            // 
            this.txtSifre.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtSifre.Location = new System.Drawing.Point(36, 172);
            this.txtSifre.Name = "txtSifre";
            this.txtSifre.PasswordChar = '●';
            this.txtSifre.Size = new System.Drawing.Size(392, 26);
            this.txtSifre.TabIndex = 5;
            // 
            // btnSifreGoster
            // 
            this.btnSifreGoster.BackColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.btnSifreGoster.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSifreGoster.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(148, 163, 184);
            this.btnSifreGoster.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSifreGoster.Font = new System.Drawing.Font("Segoe UI Symbol", 10F, System.Drawing.FontStyle.Bold);
            this.btnSifreGoster.ForeColor = System.Drawing.Color.FromArgb(30, 41, 59);
            this.btnSifreGoster.Location = new System.Drawing.Point(434, 171);
            this.btnSifreGoster.Name = "btnSifreGoster";
            this.btnSifreGoster.Size = new System.Drawing.Size(48, 28);
            this.btnSifreGoster.TabIndex = 6;
            this.btnSifreGoster.Text = "◉";
            this.btnSifreGoster.UseVisualStyleBackColor = false;
            this.btnSifreGoster.Click += new System.EventHandler(this.btnSifreGoster_Click);
            // 
            // lblSifreKurali
            // 
            this.lblSifreKurali.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Italic);
            this.lblSifreKurali.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblSifreKurali.Location = new System.Drawing.Point(36, 202);
            this.lblSifreKurali.Name = "lblSifreKurali";
            this.lblSifreKurali.Size = new System.Drawing.Size(446, 18);
            this.lblSifreKurali.TabIndex = 7;
            this.lblSifreKurali.Text = "Kural: En az 1 büyük harf (A-Z) ve en az 1 rakam (0-9) içermelidir.";
            // 
            // lblSehirAdi
            // 
            this.lblSehirAdi.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblSehirAdi.ForeColor = System.Drawing.Color.FromArgb(52, 73, 94);
            this.lblSehirAdi.Location = new System.Drawing.Point(36, 230);
            this.lblSehirAdi.Name = "lblSehirAdi";
            this.lblSehirAdi.Size = new System.Drawing.Size(260, 20);
            this.lblSehirAdi.TabIndex = 8;
            this.lblSehirAdi.Text = "Kurulacak Şehir Adı:";
            // 
            // txtSehirAdi
            // 
            this.txtSehirAdi.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtSehirAdi.Location = new System.Drawing.Point(36, 253);
            this.txtSehirAdi.Name = "txtSehirAdi";
            this.txtSehirAdi.Size = new System.Drawing.Size(446, 26);
            this.txtSehirAdi.TabIndex = 9;
            this.txtSehirAdi.Text = "YeşilUfuk";
            // 
            // lblZorluk
            // 
            this.lblZorluk.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblZorluk.ForeColor = System.Drawing.Color.FromArgb(52, 73, 94);
            this.lblZorluk.Location = new System.Drawing.Point(36, 291);
            this.lblZorluk.Name = "lblZorluk";
            this.lblZorluk.Size = new System.Drawing.Size(220, 20);
            this.lblZorluk.TabIndex = 10;
            this.lblZorluk.Text = "Simülasyon Zorluğu:";
            // 
            // cmbZorluk
            // 
            this.cmbZorluk.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbZorluk.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.cmbZorluk.Location = new System.Drawing.Point(36, 315);
            this.cmbZorluk.Name = "cmbZorluk";
            this.cmbZorluk.Size = new System.Drawing.Size(266, 25);
            this.cmbZorluk.TabIndex = 11;
            // 
            // btnOrnekDoldur
            // 
            this.btnOrnekDoldur.BackColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.btnOrnekDoldur.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnOrnekDoldur.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(148, 163, 184);
            this.btnOrnekDoldur.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnOrnekDoldur.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnOrnekDoldur.ForeColor = System.Drawing.Color.FromArgb(30, 41, 59);
            this.btnOrnekDoldur.Location = new System.Drawing.Point(314, 313);
            this.btnOrnekDoldur.Name = "btnOrnekDoldur";
            this.btnOrnekDoldur.Size = new System.Drawing.Size(168, 29);
            this.btnOrnekDoldur.TabIndex = 12;
            this.btnOrnekDoldur.Text = "Örnek Giriş Doldur";
            this.btnOrnekDoldur.UseVisualStyleBackColor = false;
            this.btnOrnekDoldur.Click += new System.EventHandler(this.btnOrnekDoldur_Click);
            // 
            // btnGeri
            // 
            this.btnGeri.BackColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.btnGeri.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnGeri.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(148, 163, 184);
            this.btnGeri.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnGeri.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold);
            this.btnGeri.ForeColor = System.Drawing.Color.FromArgb(30, 41, 59);
            this.btnGeri.Location = new System.Drawing.Point(36, 362);
            this.btnGeri.Name = "btnGeri";
            this.btnGeri.Size = new System.Drawing.Size(140, 44);
            this.btnGeri.TabIndex = 13;
            this.btnGeri.Text = "← Geri";
            this.btnGeri.UseVisualStyleBackColor = false;
            this.btnGeri.Click += new System.EventHandler(this.btnGeri_Click);
            // 
            // btnYeniSehir
            // 
            this.btnYeniSehir.BackColor = System.Drawing.Color.FromArgb(34, 165, 91);
            this.btnYeniSehir.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnYeniSehir.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(22, 101, 52);
            this.btnYeniSehir.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnYeniSehir.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.btnYeniSehir.ForeColor = System.Drawing.Color.White;
            this.btnYeniSehir.Location = new System.Drawing.Point(190, 362);
            this.btnYeniSehir.Name = "btnYeniSehir";
            this.btnYeniSehir.Size = new System.Drawing.Size(292, 44);
            this.btnYeniSehir.TabIndex = 14;
            this.btnYeniSehir.Text = "Şehri Kur ve Başlat";
            this.btnYeniSehir.UseVisualStyleBackColor = false;
            this.btnYeniSehir.Click += new System.EventHandler(this.btnYeniSehir_Click);
            // 
            // lblHata
            // 
            this.lblHata.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblHata.ForeColor = System.Drawing.Color.FromArgb(192, 57, 43);
            this.lblHata.Location = new System.Drawing.Point(36, 416);
            this.lblHata.Name = "lblHata";
            this.lblHata.Size = new System.Drawing.Size(446, 40);
            this.lblHata.TabIndex = 15;
            this.lblHata.Text = "";
            // 
            // btnDemoSehir (uyumluluk)
            // 
            this.btnDemoSehir.Name = "btnDemoSehir";
            this.btnDemoSehir.Visible = false;
            this.btnDemoSehir.Click += new System.EventHandler(this.btnDemoSehir_Click);
            // 
            // FormGiris
            // 
            this.BackColor = System.Drawing.Color.FromArgb(18, 36, 48);
            this.ClientSize = new System.Drawing.Size(960, 560);
            this.Controls.Add(this.pnlYeniSehirForm);
            this.Controls.Add(this.pnlAnaMenu);
            this.DoubleBuffered = true;
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "FormGiris";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "METROPOLY — Ana Menü";
            this.Load += new System.EventHandler(this.FormGiris_Load);
            this.Paint += new System.Windows.Forms.PaintEventHandler(this.FormGiris_Paint);
            this.pnlAnaMenu.ResumeLayout(false);
            this.pnlYeniSehirForm.ResumeLayout(false);
            this.pnlYeniSehirForm.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
