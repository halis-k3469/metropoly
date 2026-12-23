namespace EcoGuard.Forms
{
    partial class FormGiris
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.Panel pnlSol;
        private System.Windows.Forms.Label lblLogo;
        private System.Windows.Forms.Label lblAltBaslik;
        private System.Windows.Forms.Label lblEkipBilgi;
        private System.Windows.Forms.Panel pnlSag;
        private System.Windows.Forms.Label lblFormBaslik;
        private System.Windows.Forms.Label lblKullanici;
        private System.Windows.Forms.TextBox txtKullaniciAdi;
        private System.Windows.Forms.Label lblSifre;
        private System.Windows.Forms.TextBox txtSifre;
        private System.Windows.Forms.Label lblSifreKurali;
        private System.Windows.Forms.Label lblSehirAdi;
        private System.Windows.Forms.TextBox txtSehirAdi;
        private System.Windows.Forms.Label lblZorluk;
        private System.Windows.Forms.ComboBox cmbZorluk;
        private System.Windows.Forms.Button btnOrnekDoldur;
        private System.Windows.Forms.Button btnYeniSehir;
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
            this.pnlSol = new System.Windows.Forms.Panel();
            this.lblEkipBilgi = new System.Windows.Forms.Label();
            this.lblAltBaslik = new System.Windows.Forms.Label();
            this.lblLogo = new System.Windows.Forms.Label();
            this.pnlSag = new System.Windows.Forms.Panel();
            this.lblHata = new System.Windows.Forms.Label();
            this.btnDemoSehir = new System.Windows.Forms.Button();
            this.btnYeniSehir = new System.Windows.Forms.Button();
            this.btnOrnekDoldur = new System.Windows.Forms.Button();
            this.cmbZorluk = new System.Windows.Forms.ComboBox();
            this.lblZorluk = new System.Windows.Forms.Label();
            this.txtSehirAdi = new System.Windows.Forms.TextBox();
            this.lblSehirAdi = new System.Windows.Forms.Label();
            this.lblSifreKurali = new System.Windows.Forms.Label();
            this.txtSifre = new System.Windows.Forms.TextBox();
            this.lblSifre = new System.Windows.Forms.Label();
            this.txtKullaniciAdi = new System.Windows.Forms.TextBox();
            this.lblKullanici = new System.Windows.Forms.Label();
            this.lblFormBaslik = new System.Windows.Forms.Label();
            this.pnlSol.SuspendLayout();
            this.pnlSag.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlSol
            // 
            this.pnlSol.BackColor = System.Drawing.Color.FromArgb(15, 39, 46);
            this.pnlSol.Controls.Add(this.lblEkipBilgi);
            this.pnlSol.Controls.Add(this.lblAltBaslik);
            this.pnlSol.Controls.Add(this.lblLogo);
            this.pnlSol.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlSol.Location = new System.Drawing.Point(0, 0);
            this.pnlSol.Name = "pnlSol";
            this.pnlSol.Size = new System.Drawing.Size(310, 500);
            this.pnlSol.TabIndex = 0;
            // 
            // lblLogo
            // 
            this.lblLogo.Font = new System.Drawing.Font("Segoe UI", 28F, System.Drawing.FontStyle.Bold);
            this.lblLogo.ForeColor = System.Drawing.Color.FromArgb(46, 204, 113);
            this.lblLogo.Location = new System.Drawing.Point(26, 48);
            this.lblLogo.Name = "lblLogo";
            this.lblLogo.Size = new System.Drawing.Size(260, 55);
            this.lblLogo.TabIndex = 0;
            this.lblLogo.Text = "METROPOLY";
            // 
            // lblAltBaslik
            // 
            this.lblAltBaslik.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Regular);
            this.lblAltBaslik.ForeColor = System.Drawing.Color.FromArgb(209, 242, 235);
            this.lblAltBaslik.Location = new System.Drawing.Point(30, 108);
            this.lblAltBaslik.Name = "lblAltBaslik";
            this.lblAltBaslik.Size = new System.Drawing.Size(255, 62);
            this.lblAltBaslik.TabIndex = 1;
            this.lblAltBaslik.Text = "Sürdürülebilir Eko-Şehir ve\r\nKritik Altyapı Güvenlik Simülasyonu";
            // 
            // lblEkipBilgi
            // 
            this.lblEkipBilgi.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Regular);
            this.lblEkipBilgi.ForeColor = System.Drawing.Color.FromArgb(163, 203, 210);
            this.lblEkipBilgi.Location = new System.Drawing.Point(30, 200);
            this.lblEkipBilgi.Name = "lblEkipBilgi";
            this.lblEkipBilgi.Size = new System.Drawing.Size(255, 250);
            this.lblEkipBilgi.TabIndex = 2;
            this.lblEkipBilgi.Text = "3 Kişilik Ortak Proje İskeleti:\r\n\r\n• Üye 1: Canlı 8x8 Harita,\r\n  Güvenlik Kurumları & Olaylar\r\n\r\n• Üye 2: OOP Bina & Taşıt\r\n  Hiyerarşisi + Simülasyon Motoru\r\n\r\n• Üye 3: Ekonomi, Fatura,\r\n  Sanal 3D Ödeme & Sorgu Merkezi\r\n\r\nNesne Yönelimli Programlama I\r\nFinal Projesi (v1.0 İskelet)";
            // 
            // pnlSag
            // 
            this.pnlSag.BackColor = System.Drawing.Color.FromArgb(245, 248, 250);
            this.pnlSag.Controls.Add(this.lblHata);
            this.pnlSag.Controls.Add(this.btnDemoSehir);
            this.pnlSag.Controls.Add(this.btnYeniSehir);
            this.pnlSag.Controls.Add(this.btnOrnekDoldur);
            this.pnlSag.Controls.Add(this.cmbZorluk);
            this.pnlSag.Controls.Add(this.lblZorluk);
            this.pnlSag.Controls.Add(this.txtSehirAdi);
            this.pnlSag.Controls.Add(this.lblSehirAdi);
            this.pnlSag.Controls.Add(this.lblSifreKurali);
            this.pnlSag.Controls.Add(this.txtSifre);
            this.pnlSag.Controls.Add(this.lblSifre);
            this.pnlSag.Controls.Add(this.txtKullaniciAdi);
            this.pnlSag.Controls.Add(this.lblKullanici);
            this.pnlSag.Controls.Add(this.lblFormBaslik);
            this.pnlSag.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlSag.Location = new System.Drawing.Point(310, 0);
            this.pnlSag.Name = "pnlSag";
            this.pnlSag.Size = new System.Drawing.Size(450, 500);
            this.pnlSag.TabIndex = 1;
            // 
            // lblFormBaslik
            // 
            this.lblFormBaslik.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            this.lblFormBaslik.ForeColor = System.Drawing.Color.FromArgb(20, 45, 56);
            this.lblFormBaslik.Location = new System.Drawing.Point(36, 28);
            this.lblFormBaslik.Name = "lblFormBaslik";
            this.lblFormBaslik.Size = new System.Drawing.Size(380, 36);
            this.lblFormBaslik.TabIndex = 0;
            this.lblFormBaslik.Text = "Belediye Başkanı Giriş Ekranı";
            // 
            // lblKullanici
            // 
            this.lblKullanici.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblKullanici.ForeColor = System.Drawing.Color.FromArgb(52, 73, 94);
            this.lblKullanici.Location = new System.Drawing.Point(36, 82);
            this.lblKullanici.Name = "lblKullanici";
            this.lblKullanici.Size = new System.Drawing.Size(280, 20);
            this.lblKullanici.TabIndex = 1;
            this.lblKullanici.Text = "Başkan Kullanıcı Adı (En az 5 karakter):";
            // 
            // txtKullaniciAdi
            // 
            this.txtKullaniciAdi.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtKullaniciAdi.Location = new System.Drawing.Point(36, 106);
            this.txtKullaniciAdi.Name = "txtKullaniciAdi";
            this.txtKullaniciAdi.Size = new System.Drawing.Size(374, 26);
            this.txtKullaniciAdi.TabIndex = 2;
            // 
            // lblSifre
            // 
            this.lblSifre.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblSifre.ForeColor = System.Drawing.Color.FromArgb(52, 73, 94);
            this.lblSifre.Location = new System.Drawing.Point(36, 144);
            this.lblSifre.Name = "lblSifre";
            this.lblSifre.Size = new System.Drawing.Size(260, 20);
            this.lblSifre.TabIndex = 3;
            this.lblSifre.Text = "Yönetim Şifresi:";
            // 
            // txtSifre
            // 
            this.txtSifre.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtSifre.Location = new System.Drawing.Point(36, 168);
            this.txtSifre.Name = "txtSifre";
            this.txtSifre.PasswordChar = '●';
            this.txtSifre.Size = new System.Drawing.Size(374, 26);
            this.txtSifre.TabIndex = 4;
            // 
            // lblSifreKurali
            // 
            this.lblSifreKurali.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Italic);
            this.lblSifreKurali.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblSifreKurali.Location = new System.Drawing.Point(36, 198);
            this.lblSifreKurali.Name = "lblSifreKurali";
            this.lblSifreKurali.Size = new System.Drawing.Size(374, 18);
            this.lblSifreKurali.TabIndex = 5;
            this.lblSifreKurali.Text = "Kural: En az 1 büyük harf (A-Z) ve en az 1 rakam (0-9) içermelidir.";
            // 
            // lblSehirAdi
            // 
            this.lblSehirAdi.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblSehirAdi.ForeColor = System.Drawing.Color.FromArgb(52, 73, 94);
            this.lblSehirAdi.Location = new System.Drawing.Point(36, 228);
            this.lblSehirAdi.Name = "lblSehirAdi";
            this.lblSehirAdi.Size = new System.Drawing.Size(260, 20);
            this.lblSehirAdi.TabIndex = 6;
            this.lblSehirAdi.Text = "Kurulacak Şehir Adı:";
            // 
            // txtSehirAdi
            // 
            this.txtSehirAdi.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtSehirAdi.Location = new System.Drawing.Point(36, 252);
            this.txtSehirAdi.Name = "txtSehirAdi";
            this.txtSehirAdi.Size = new System.Drawing.Size(374, 26);
            this.txtSehirAdi.TabIndex = 7;
            this.txtSehirAdi.Text = "YeşilUfuk";
            // 
            // lblZorluk
            // 
            this.lblZorluk.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblZorluk.ForeColor = System.Drawing.Color.FromArgb(52, 73, 94);
            this.lblZorluk.Location = new System.Drawing.Point(36, 290);
            this.lblZorluk.Name = "lblZorluk";
            this.lblZorluk.Size = new System.Drawing.Size(200, 20);
            this.lblZorluk.TabIndex = 8;
            this.lblZorluk.Text = "Simülasyon Zorluğu:";
            // 
            // cmbZorluk
            // 
            this.cmbZorluk.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbZorluk.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.cmbZorluk.Location = new System.Drawing.Point(36, 314);
            this.cmbZorluk.Name = "cmbZorluk";
            this.cmbZorluk.Size = new System.Drawing.Size(210, 25);
            this.cmbZorluk.TabIndex = 9;
            // 
            // btnOrnekDoldur
            // 
            this.btnOrnekDoldur.BackColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.btnOrnekDoldur.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnOrnekDoldur.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnOrnekDoldur.ForeColor = System.Drawing.Color.FromArgb(30, 41, 59);
            this.btnOrnekDoldur.Location = new System.Drawing.Point(258, 312);
            this.btnOrnekDoldur.Name = "btnOrnekDoldur";
            this.btnOrnekDoldur.Size = new System.Drawing.Size(152, 29);
            this.btnOrnekDoldur.TabIndex = 10;
            this.btnOrnekDoldur.Text = "Örnek Giriş Doldur";
            this.btnOrnekDoldur.UseVisualStyleBackColor = false;
            this.btnOrnekDoldur.Click += new System.EventHandler(this.btnOrnekDoldur_Click);
            // 
            // btnYeniSehir
            // 
            this.btnYeniSehir.BackColor = System.Drawing.Color.FromArgb(39, 174, 96);
            this.btnYeniSehir.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnYeniSehir.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold);
            this.btnYeniSehir.ForeColor = System.Drawing.Color.White;
            this.btnYeniSehir.Location = new System.Drawing.Point(36, 366);
            this.btnYeniSehir.Name = "btnYeniSehir";
            this.btnYeniSehir.Size = new System.Drawing.Size(180, 44);
            this.btnYeniSehir.TabIndex = 11;
            this.btnYeniSehir.Text = "Sıfırdan Şehir Kur";
            this.btnYeniSehir.UseVisualStyleBackColor = false;
            this.btnYeniSehir.Click += new System.EventHandler(this.btnYeniSehir_Click);
            // 
            // btnDemoSehir
            // 
            this.btnDemoSehir.BackColor = System.Drawing.Color.FromArgb(41, 128, 185);
            this.btnDemoSehir.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDemoSehir.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold);
            this.btnDemoSehir.ForeColor = System.Drawing.Color.White;
            this.btnDemoSehir.Location = new System.Drawing.Point(228, 366);
            this.btnDemoSehir.Name = "btnDemoSehir";
            this.btnDemoSehir.Size = new System.Drawing.Size(182, 44);
            this.btnDemoSehir.TabIndex = 12;
            this.btnDemoSehir.Text = "Hazır Demo Şehir";
            this.btnDemoSehir.UseVisualStyleBackColor = false;
            this.btnDemoSehir.Click += new System.EventHandler(this.btnDemoSehir_Click);
            // 
            // lblHata
            // 
            this.lblHata.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblHata.ForeColor = System.Drawing.Color.FromArgb(192, 57, 43);
            this.lblHata.Location = new System.Drawing.Point(36, 424);
            this.lblHata.Name = "lblHata";
            this.lblHata.Size = new System.Drawing.Size(374, 48);
            this.lblHata.TabIndex = 13;
            this.lblHata.Text = "";
            // 
            // FormGiris
            // 
            this.ClientSize = new System.Drawing.Size(760, 500);
            this.Controls.Add(this.pnlSag);
            this.Controls.Add(this.pnlSol);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "FormGiris";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "METROPOLY — Belediye Başkanı Girişi";
            this.Load += new System.EventHandler(this.FormGiris_Load);
            this.pnlSol.ResumeLayout(false);
            this.pnlSag.ResumeLayout(false);
            this.pnlSag.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
