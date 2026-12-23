namespace EcoGuard.Forms
{
    partial class FormSanalOdeme
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.Panel pnlUst;
        private System.Windows.Forms.Label lblBaslik;
        private System.Windows.Forms.Label lblTestUyari;
        private System.Windows.Forms.GroupBox grpPaketler;
        private System.Windows.Forms.ListBox lstPaketler;
        private System.Windows.Forms.Label lblPaketOzeti;
        private System.Windows.Forms.GroupBox grpKart;
        private System.Windows.Forms.Label lblKartSahibi;
        private System.Windows.Forms.TextBox txtKartSahibi;
        private System.Windows.Forms.Label lblKartNo;
        private System.Windows.Forms.TextBox txtKartNo;
        private System.Windows.Forms.Label lblSkt;
        private System.Windows.Forms.TextBox txtSkt;
        private System.Windows.Forms.Label lblCvv;
        private System.Windows.Forms.TextBox txtCvv;
        private System.Windows.Forms.Button btnTestKartDoldur;
        private System.Windows.Forms.Button btnOdemeyiBaslat;
        private System.Windows.Forms.ProgressBar prgIslem;
        private System.Windows.Forms.GroupBox grp3DSecure;
        private System.Windows.Forms.Label lblSmsBilgi;
        private System.Windows.Forms.TextBox txtSmsKodu;
        private System.Windows.Forms.Button btnSmsOnayla;
        private System.Windows.Forms.Label lblDurum;
        private System.Windows.Forms.Timer tmrOdeme;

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
            this.components = new System.ComponentModel.Container();
            this.pnlUst = new System.Windows.Forms.Panel();
            this.lblTestUyari = new System.Windows.Forms.Label();
            this.lblBaslik = new System.Windows.Forms.Label();
            this.grpPaketler = new System.Windows.Forms.GroupBox();
            this.lblPaketOzeti = new System.Windows.Forms.Label();
            this.lstPaketler = new System.Windows.Forms.ListBox();
            this.grpKart = new System.Windows.Forms.GroupBox();
            this.btnOdemeyiBaslat = new System.Windows.Forms.Button();
            this.btnTestKartDoldur = new System.Windows.Forms.Button();
            this.txtCvv = new System.Windows.Forms.TextBox();
            this.lblCvv = new System.Windows.Forms.Label();
            this.txtSkt = new System.Windows.Forms.TextBox();
            this.lblSkt = new System.Windows.Forms.Label();
            this.txtKartNo = new System.Windows.Forms.TextBox();
            this.lblKartNo = new System.Windows.Forms.Label();
            this.txtKartSahibi = new System.Windows.Forms.TextBox();
            this.lblKartSahibi = new System.Windows.Forms.Label();
            this.prgIslem = new System.Windows.Forms.ProgressBar();
            this.grp3DSecure = new System.Windows.Forms.GroupBox();
            this.btnSmsOnayla = new System.Windows.Forms.Button();
            this.txtSmsKodu = new System.Windows.Forms.TextBox();
            this.lblSmsBilgi = new System.Windows.Forms.Label();
            this.lblDurum = new System.Windows.Forms.Label();
            this.tmrOdeme = new System.Windows.Forms.Timer(this.components);
            this.pnlUst.SuspendLayout();
            this.grpPaketler.SuspendLayout();
            this.grpKart.SuspendLayout();
            this.grp3DSecure.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlUst
            // 
            this.pnlUst.BackColor = System.Drawing.Color.FromArgb(20, 88, 214);
            this.pnlUst.Controls.Add(this.lblTestUyari);
            this.pnlUst.Controls.Add(this.lblBaslik);
            this.pnlUst.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlUst.Location = new System.Drawing.Point(0, 0);
            this.pnlUst.Name = "pnlUst";
            this.pnlUst.Size = new System.Drawing.Size(740, 74);
            this.pnlUst.TabIndex = 0;
            // 
            // lblBaslik
            // 
            this.lblBaslik.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Bold);
            this.lblBaslik.ForeColor = System.Drawing.Color.White;
            this.lblBaslik.Location = new System.Drawing.Point(18, 10);
            this.lblBaslik.Name = "lblBaslik";
            this.lblBaslik.Size = new System.Drawing.Size(540, 30);
            this.lblBaslik.TabIndex = 0;
            this.lblBaslik.Text = "EcoPay Sandbox — Sanal Bütçe Ödeme Simülatörü";
            // 
            // lblTestUyari
            // 
            this.lblTestUyari.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblTestUyari.ForeColor = System.Drawing.Color.FromArgb(219, 234, 254);
            this.lblTestUyari.Location = new System.Drawing.Point(20, 44);
            this.lblTestUyari.Name = "lblTestUyari";
            this.lblTestUyari.Size = new System.Drawing.Size(700, 20);
            this.lblTestUyari.TabIndex = 1;
            this.lblTestUyari.Text = "UYARI: Tamamen yerel simülasyon/test ekranıdır (iyzico Sandbox tarzı). Gerçek ücret alınmaz, gerçek kart girmeyiniz.";
            // 
            // grpPaketler
            // 
            this.grpPaketler.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.grpPaketler.Location = new System.Drawing.Point(18, 88);
            this.grpPaketler.Name = "grpPaketler";
            this.grpPaketler.Size = new System.Drawing.Size(310, 260);
            this.grpPaketler.TabIndex = 1;
            this.grpPaketler.TabStop = false;
            this.grpPaketler.Text = "1. Oyun İçi Bütçe Paketi Seçin";
            this.grpPaketler.Controls.Add(this.lblPaketOzeti);
            this.grpPaketler.Controls.Add(this.lstPaketler);
            // 
            // lstPaketler
            // 
            this.lstPaketler.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lstPaketler.ItemHeight = 20;
            this.lstPaketler.Location = new System.Drawing.Point(12, 28);
            this.lstPaketler.Name = "lstPaketler";
            this.lstPaketler.Size = new System.Drawing.Size(286, 124);
            this.lstPaketler.TabIndex = 0;
            this.lstPaketler.SelectedIndexChanged += new System.EventHandler(this.lstPaketler_SelectedIndexChanged);
            // 
            // lblPaketOzeti
            // 
            this.lblPaketOzeti.BackColor = System.Drawing.Color.FromArgb(239, 246, 255);
            this.lblPaketOzeti.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lblPaketOzeti.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblPaketOzeti.Location = new System.Drawing.Point(12, 162);
            this.lblPaketOzeti.Name = "lblPaketOzeti";
            this.lblPaketOzeti.Padding = new System.Windows.Forms.Padding(6);
            this.lblPaketOzeti.Size = new System.Drawing.Size(286, 84);
            this.lblPaketOzeti.TabIndex = 1;
            this.lblPaketOzeti.Text = "Paket seçiniz...";
            // 
            // grpKart
            // 
            this.grpKart.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.grpKart.Location = new System.Drawing.Point(342, 88);
            this.grpKart.Name = "grpKart";
            this.grpKart.Size = new System.Drawing.Size(380, 260);
            this.grpKart.TabIndex = 2;
            this.grpKart.TabStop = false;
            this.grpKart.Text = "2. Sanal Test Kart Bilgileri";
            this.grpKart.Controls.Add(this.btnOdemeyiBaslat);
            this.grpKart.Controls.Add(this.btnTestKartDoldur);
            this.grpKart.Controls.Add(this.txtCvv);
            this.grpKart.Controls.Add(this.lblCvv);
            this.grpKart.Controls.Add(this.txtSkt);
            this.grpKart.Controls.Add(this.lblSkt);
            this.grpKart.Controls.Add(this.txtKartNo);
            this.grpKart.Controls.Add(this.lblKartNo);
            this.grpKart.Controls.Add(this.txtKartSahibi);
            this.grpKart.Controls.Add(this.lblKartSahibi);
            // 
            // lblKartSahibi
            // 
            this.lblKartSahibi.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblKartSahibi.Location = new System.Drawing.Point(14, 28);
            this.lblKartSahibi.Name = "lblKartSahibi";
            this.lblKartSahibi.Size = new System.Drawing.Size(160, 18);
            this.lblKartSahibi.TabIndex = 0;
            this.lblKartSahibi.Text = "Kart Üzerindeki İsim:";
            // 
            // txtKartSahibi
            // 
            this.txtKartSahibi.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.txtKartSahibi.Location = new System.Drawing.Point(14, 48);
            this.txtKartSahibi.Name = "txtKartSahibi";
            this.txtKartSahibi.Size = new System.Drawing.Size(350, 25);
            this.txtKartSahibi.TabIndex = 1;
            // 
            // lblKartNo
            // 
            this.lblKartNo.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblKartNo.Location = new System.Drawing.Point(14, 82);
            this.lblKartNo.Name = "lblKartNo";
            this.lblKartNo.Size = new System.Drawing.Size(220, 18);
            this.lblKartNo.TabIndex = 2;
            this.lblKartNo.Text = "Test Kart Numarası (16 Hane):";
            // 
            // txtKartNo
            // 
            this.txtKartNo.Font = new System.Drawing.Font("Consolas", 10.5F);
            this.txtKartNo.Location = new System.Drawing.Point(14, 102);
            this.txtKartNo.Name = "txtKartNo";
            this.txtKartNo.Size = new System.Drawing.Size(350, 24);
            this.txtKartNo.TabIndex = 3;
            // 
            // lblSkt
            // 
            this.lblSkt.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblSkt.Location = new System.Drawing.Point(14, 136);
            this.lblSkt.Name = "lblSkt";
            this.lblSkt.Size = new System.Drawing.Size(120, 18);
            this.lblSkt.TabIndex = 4;
            this.lblSkt.Text = "SKT (AA/YY):";
            // 
            // txtSkt
            // 
            this.txtSkt.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.txtSkt.Location = new System.Drawing.Point(14, 156);
            this.txtSkt.Name = "txtSkt";
            this.txtSkt.Size = new System.Drawing.Size(110, 25);
            this.txtSkt.TabIndex = 5;
            // 
            // lblCvv
            // 
            this.lblCvv.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblCvv.Location = new System.Drawing.Point(144, 136);
            this.lblCvv.Name = "lblCvv";
            this.lblCvv.Size = new System.Drawing.Size(80, 18);
            this.lblCvv.TabIndex = 6;
            this.lblCvv.Text = "CVV (3 Hane):";
            // 
            // txtCvv
            // 
            this.txtCvv.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.txtCvv.Location = new System.Drawing.Point(144, 156);
            this.txtCvv.Name = "txtCvv";
            this.txtCvv.Size = new System.Drawing.Size(80, 25);
            this.txtCvv.TabIndex = 7;
            // 
            // btnTestKartDoldur
            // 
            this.btnTestKartDoldur.BackColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.btnTestKartDoldur.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnTestKartDoldur.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnTestKartDoldur.Location = new System.Drawing.Point(238, 154);
            this.btnTestKartDoldur.Name = "btnTestKartDoldur";
            this.btnTestKartDoldur.Size = new System.Drawing.Size(126, 29);
            this.btnTestKartDoldur.TabIndex = 8;
            this.btnTestKartDoldur.Text = "Test Kartı Doldur";
            this.btnTestKartDoldur.UseVisualStyleBackColor = false;
            this.btnTestKartDoldur.Click += new System.EventHandler(this.btnTestKartDoldur_Click);
            // 
            // btnOdemeyiBaslat
            // 
            this.btnOdemeyiBaslat.BackColor = System.Drawing.Color.FromArgb(20, 88, 214);
            this.btnOdemeyiBaslat.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnOdemeyiBaslat.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnOdemeyiBaslat.ForeColor = System.Drawing.Color.White;
            this.btnOdemeyiBaslat.Location = new System.Drawing.Point(14, 200);
            this.btnOdemeyiBaslat.Name = "btnOdemeyiBaslat";
            this.btnOdemeyiBaslat.Size = new System.Drawing.Size(350, 42);
            this.btnOdemeyiBaslat.TabIndex = 9;
            this.btnOdemeyiBaslat.Text = "3D Güvenli Sanal Ödemeyi Başlat";
            this.btnOdemeyiBaslat.UseVisualStyleBackColor = false;
            this.btnOdemeyiBaslat.Click += new System.EventHandler(this.btnOdemeyiBaslat_Click);
            // 
            // prgIslem
            // 
            this.prgIslem.Location = new System.Drawing.Point(18, 358);
            this.prgIslem.Name = "prgIslem";
            this.prgIslem.Size = new System.Drawing.Size(704, 18);
            this.prgIslem.TabIndex = 3;
            // 
            // grp3DSecure
            // 
            this.grp3DSecure.Enabled = false;
            this.grp3DSecure.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.grp3DSecure.Location = new System.Drawing.Point(18, 384);
            this.grp3DSecure.Name = "grp3DSecure";
            this.grp3DSecure.Size = new System.Drawing.Size(704, 92);
            this.grp3DSecure.TabIndex = 4;
            this.grp3DSecure.TabStop = false;
            this.grp3DSecure.Text = "3. Sanal 3D Secure SMS Onayı";
            this.grp3DSecure.Controls.Add(this.btnSmsOnayla);
            this.grp3DSecure.Controls.Add(this.txtSmsKodu);
            this.grp3DSecure.Controls.Add(this.lblSmsBilgi);
            // 
            // lblSmsBilgi
            // 
            this.lblSmsBilgi.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblSmsBilgi.ForeColor = System.Drawing.Color.FromArgb(30, 64, 175);
            this.lblSmsBilgi.Location = new System.Drawing.Point(14, 26);
            this.lblSmsBilgi.Name = "lblSmsBilgi";
            this.lblSmsBilgi.Size = new System.Drawing.Size(676, 22);
            this.lblSmsBilgi.TabIndex = 0;
            this.lblSmsBilgi.Text = "Ödeme başlatıldığında sanal 6 haneli doğrulama kodu burada görüntülenecektir.";
            // 
            // txtSmsKodu
            // 
            this.txtSmsKodu.Font = new System.Drawing.Font("Consolas", 11F, System.Drawing.FontStyle.Bold);
            this.txtSmsKodu.Location = new System.Drawing.Point(14, 52);
            this.txtSmsKodu.Name = "txtSmsKodu";
            this.txtSmsKodu.Size = new System.Drawing.Size(180, 25);
            this.txtSmsKodu.TabIndex = 1;
            // 
            // btnSmsOnayla
            // 
            this.btnSmsOnayla.BackColor = System.Drawing.Color.FromArgb(22, 163, 74);
            this.btnSmsOnayla.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSmsOnayla.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnSmsOnayla.ForeColor = System.Drawing.Color.White;
            this.btnSmsOnayla.Location = new System.Drawing.Point(208, 50);
            this.btnSmsOnayla.Name = "btnSmsOnayla";
            this.btnSmsOnayla.Size = new System.Drawing.Size(210, 30);
            this.btnSmsOnayla.TabIndex = 2;
            this.btnSmsOnayla.Text = "Kodu Doğrula ve Bakiye Ekle";
            this.btnSmsOnayla.UseVisualStyleBackColor = false;
            this.btnSmsOnayla.Click += new System.EventHandler(this.btnSmsOnayla_Click);
            // 
            // lblDurum
            // 
            this.lblDurum.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblDurum.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblDurum.Location = new System.Drawing.Point(18, 484);
            this.lblDurum.Name = "lblDurum";
            this.lblDurum.Size = new System.Drawing.Size(704, 38);
            this.lblDurum.TabIndex = 5;
            this.lblDurum.Text = "Hazır.";
            // 
            // tmrOdeme
            // 
            this.tmrOdeme.Interval = 40;
            this.tmrOdeme.Tick += new System.EventHandler(this.tmrOdeme_Tick);
            // 
            // FormSanalOdeme
            // 
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(740, 532);
            this.Controls.Add(this.lblDurum);
            this.Controls.Add(this.grp3DSecure);
            this.Controls.Add(this.prgIslem);
            this.Controls.Add(this.grpKart);
            this.Controls.Add(this.grpPaketler);
            this.Controls.Add(this.pnlUst);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormSanalOdeme";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "EcoPay Sandbox — Sanal Bütçe Alım Ekranı";
            this.Load += new System.EventHandler(this.FormSanalOdeme_Load);
            this.pnlUst.ResumeLayout(false);
            this.grpPaketler.ResumeLayout(false);
            this.grpKart.ResumeLayout(false);
            this.grpKart.PerformLayout();
            this.grp3DSecure.ResumeLayout(false);
            this.grp3DSecure.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
