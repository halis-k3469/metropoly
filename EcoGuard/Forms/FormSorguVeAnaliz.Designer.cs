namespace EcoGuard.Forms
{
    partial class FormSorguVeAnaliz
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.TabControl tabAnaliz;
        private System.Windows.Forms.TabPage tabSorgu;
        private System.Windows.Forms.TabPage tabGrafik;
        private System.Windows.Forms.TabPage tabRekursif;
        private System.Windows.Forms.TabPage tabMetin;
        private System.Windows.Forms.TabPage tabEkip;

        // Sorgu sekmesi
        private System.Windows.Forms.ComboBox cmbKategoriFiltre;
        private System.Windows.Forms.ComboBox cmbSeviyeFiltre;
        private System.Windows.Forms.TextBox txtArama;
        private System.Windows.Forms.Button btnFiltrele;
        private System.Windows.Forms.Button btnRaporKaydet;
        private System.Windows.Forms.DataGridView dgvYapilar;
        private System.Windows.Forms.Label lblStaticOzet;

        // Grafik sekmesi
        private System.Windows.Forms.Panel pnlGrafik;
        private System.Windows.Forms.Label lblGrafikIstatistik;

        // Rekürsif & Karne sekmesi
        private System.Windows.Forms.NumericUpDown numProjeksiyonYil;
        private System.Windows.Forms.Button btnRekursifHesapla;
        private System.Windows.Forms.TextBox txtRekursifSonuc;

        // Metin analizi sekmesi
        private System.Windows.Forms.TextBox txtVatandasMesaji;
        private System.Windows.Forms.TextBox txtArananKelime;
        private System.Windows.Forms.Button btnMetinAnaliz;
        private System.Windows.Forms.TextBox txtMetinSonuc;

        // Ekip yol haritası sekmesi
        private System.Windows.Forms.TextBox txtEkipYolHaritasi;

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
            this.tabAnaliz = new System.Windows.Forms.TabControl();
            this.tabSorgu = new System.Windows.Forms.TabPage();
            this.lblStaticOzet = new System.Windows.Forms.Label();
            this.dgvYapilar = new System.Windows.Forms.DataGridView();
            this.btnRaporKaydet = new System.Windows.Forms.Button();
            this.btnFiltrele = new System.Windows.Forms.Button();
            this.txtArama = new System.Windows.Forms.TextBox();
            this.cmbSeviyeFiltre = new System.Windows.Forms.ComboBox();
            this.cmbKategoriFiltre = new System.Windows.Forms.ComboBox();
            this.tabGrafik = new System.Windows.Forms.TabPage();
            this.lblGrafikIstatistik = new System.Windows.Forms.Label();
            this.pnlGrafik = new System.Windows.Forms.Panel();
            this.tabRekursif = new System.Windows.Forms.TabPage();
            this.txtRekursifSonuc = new System.Windows.Forms.TextBox();
            this.btnRekursifHesapla = new System.Windows.Forms.Button();
            this.numProjeksiyonYil = new System.Windows.Forms.NumericUpDown();
            this.tabMetin = new System.Windows.Forms.TabPage();
            this.txtMetinSonuc = new System.Windows.Forms.TextBox();
            this.btnMetinAnaliz = new System.Windows.Forms.Button();
            this.txtArananKelime = new System.Windows.Forms.TextBox();
            this.txtVatandasMesaji = new System.Windows.Forms.TextBox();
            this.tabEkip = new System.Windows.Forms.TabPage();
            this.txtEkipYolHaritasi = new System.Windows.Forms.TextBox();
            this.tabAnaliz.SuspendLayout();
            this.tabSorgu.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvYapilar)).BeginInit();
            this.tabGrafik.SuspendLayout();
            this.tabRekursif.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numProjeksiyonYil)).BeginInit();
            this.tabMetin.SuspendLayout();
            this.tabEkip.SuspendLayout();
            this.SuspendLayout();
            // 
            // tabAnaliz
            // 
            this.tabAnaliz.Controls.Add(this.tabSorgu);
            this.tabAnaliz.Controls.Add(this.tabGrafik);
            this.tabAnaliz.Controls.Add(this.tabRekursif);
            this.tabAnaliz.Controls.Add(this.tabMetin);
            this.tabAnaliz.Controls.Add(this.tabEkip);
            this.tabAnaliz.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabAnaliz.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.tabAnaliz.Location = new System.Drawing.Point(0, 0);
            this.tabAnaliz.Name = "tabAnaliz";
            this.tabAnaliz.SelectedIndex = 0;
            this.tabAnaliz.Size = new System.Drawing.Size(880, 540);
            this.tabAnaliz.TabIndex = 0;
            // 
            // tabSorgu
            // 
            this.tabSorgu.Controls.Add(this.lblStaticOzet);
            this.tabSorgu.Controls.Add(this.dgvYapilar);
            this.tabSorgu.Controls.Add(this.btnRaporKaydet);
            this.tabSorgu.Controls.Add(this.btnFiltrele);
            this.tabSorgu.Controls.Add(this.txtArama);
            this.tabSorgu.Controls.Add(this.cmbSeviyeFiltre);
            this.tabSorgu.Controls.Add(this.cmbKategoriFiltre);
            this.tabSorgu.Location = new System.Drawing.Point(4, 26);
            this.tabSorgu.Name = "tabSorgu";
            this.tabSorgu.Size = new System.Drawing.Size(872, 510);
            this.tabSorgu.TabIndex = 0;
            this.tabSorgu.Text = "Bina Sorgulama";
            // 
            // cmbKategoriFiltre
            // 
            this.cmbKategoriFiltre.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbKategoriFiltre.Location = new System.Drawing.Point(14, 14);
            this.cmbKategoriFiltre.Name = "cmbKategoriFiltre";
            this.cmbKategoriFiltre.Size = new System.Drawing.Size(160, 24);
            this.cmbKategoriFiltre.TabIndex = 0;
            // 
            // cmbSeviyeFiltre
            // 
            this.cmbSeviyeFiltre.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbSeviyeFiltre.Location = new System.Drawing.Point(184, 14);
            this.cmbSeviyeFiltre.Name = "cmbSeviyeFiltre";
            this.cmbSeviyeFiltre.Size = new System.Drawing.Size(120, 24);
            this.cmbSeviyeFiltre.TabIndex = 1;
            // 
            // txtArama
            // 
            this.txtArama.Location = new System.Drawing.Point(314, 14);
            this.txtArama.Name = "txtArama";
            this.txtArama.Size = new System.Drawing.Size(210, 24);
            this.txtArama.TabIndex = 2;
            // 
            // btnFiltrele
            // 
            this.btnFiltrele.BackColor = System.Drawing.Color.FromArgb(41, 128, 185);
            this.btnFiltrele.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnFiltrele.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnFiltrele.ForeColor = System.Drawing.Color.White;
            this.btnFiltrele.Location = new System.Drawing.Point(536, 12);
            this.btnFiltrele.Name = "btnFiltrele";
            this.btnFiltrele.Size = new System.Drawing.Size(140, 28);
            this.btnFiltrele.TabIndex = 3;
            this.btnFiltrele.Text = "Sorgula / Filtrele";
            this.btnFiltrele.UseVisualStyleBackColor = false;
            this.btnFiltrele.Click += new System.EventHandler(this.btnFiltrele_Click);
            // 
            // btnRaporKaydet
            // 
            this.btnRaporKaydet.BackColor = System.Drawing.Color.FromArgb(39, 174, 96);
            this.btnRaporKaydet.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRaporKaydet.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnRaporKaydet.ForeColor = System.Drawing.Color.White;
            this.btnRaporKaydet.Location = new System.Drawing.Point(688, 12);
            this.btnRaporKaydet.Name = "btnRaporKaydet";
            this.btnRaporKaydet.Size = new System.Drawing.Size(170, 28);
            this.btnRaporKaydet.TabIndex = 4;
            this.btnRaporKaydet.Text = "Raporu .TXT Dışa Aktar";
            this.btnRaporKaydet.UseVisualStyleBackColor = false;
            this.btnRaporKaydet.Click += new System.EventHandler(this.btnRaporKaydet_Click);
            // 
            // dgvYapilar
            // 
            this.dgvYapilar.AllowUserToAddRows = false;
            this.dgvYapilar.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvYapilar.BackgroundColor = System.Drawing.Color.White;
            this.dgvYapilar.Location = new System.Drawing.Point(14, 50);
            this.dgvYapilar.Name = "dgvYapilar";
            this.dgvYapilar.ReadOnly = true;
            this.dgvYapilar.RowHeadersVisible = false;
            this.dgvYapilar.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvYapilar.Size = new System.Drawing.Size(844, 404);
            this.dgvYapilar.TabIndex = 5;
            // 
            // lblStaticOzet
            // 
            this.lblStaticOzet.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblStaticOzet.ForeColor = System.Drawing.Color.FromArgb(15, 39, 46);
            this.lblStaticOzet.Location = new System.Drawing.Point(14, 466);
            this.lblStaticOzet.Name = "lblStaticOzet";
            this.lblStaticOzet.Size = new System.Drawing.Size(844, 30);
            this.lblStaticOzet.TabIndex = 6;
            this.lblStaticOzet.Text = "Static İstatistik Özeti";
            // 
            // tabGrafik
            // 
            this.tabGrafik.Controls.Add(this.lblGrafikIstatistik);
            this.tabGrafik.Controls.Add(this.pnlGrafik);
            this.tabGrafik.Location = new System.Drawing.Point(4, 26);
            this.tabGrafik.Name = "tabGrafik";
            this.tabGrafik.Size = new System.Drawing.Size(872, 510);
            this.tabGrafik.TabIndex = 1;
            this.tabGrafik.Text = "Canlı Trend Grafiği (GDI+)";
            // 
            // pnlGrafik
            // 
            this.pnlGrafik.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.pnlGrafik.Location = new System.Drawing.Point(14, 14);
            this.pnlGrafik.Name = "pnlGrafik";
            this.pnlGrafik.Size = new System.Drawing.Size(844, 410);
            this.pnlGrafik.TabIndex = 0;
            this.pnlGrafik.Paint += new System.Windows.Forms.PaintEventHandler(this.pnlGrafik_Paint);
            // 
            // lblGrafikIstatistik
            // 
            this.lblGrafikIstatistik.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblGrafikIstatistik.Location = new System.Drawing.Point(14, 434);
            this.lblGrafikIstatistik.Name = "lblGrafikIstatistik";
            this.lblGrafikIstatistik.Size = new System.Drawing.Size(844, 62);
            this.lblGrafikIstatistik.TabIndex = 1;
            this.lblGrafikIstatistik.Text = "Dizi Analizi (FindMax)";
            // 
            // tabRekursif
            // 
            this.tabRekursif.Controls.Add(this.txtRekursifSonuc);
            this.tabRekursif.Controls.Add(this.btnRekursifHesapla);
            this.tabRekursif.Controls.Add(this.numProjeksiyonYil);
            this.tabRekursif.Location = new System.Drawing.Point(4, 26);
            this.tabRekursif.Name = "tabRekursif";
            this.tabRekursif.Size = new System.Drawing.Size(872, 510);
            this.tabRekursif.TabIndex = 2;
            this.tabRekursif.Text = "Rekürsif Analiz & Eko-Karne";
            // 
            // numProjeksiyonYil
            // 
            this.numProjeksiyonYil.Location = new System.Drawing.Point(16, 18);
            this.numProjeksiyonYil.Maximum = new decimal(new int[] { 20, 0, 0, 0 });
            this.numProjeksiyonYil.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.numProjeksiyonYil.Name = "numProjeksiyonYil";
            this.numProjeksiyonYil.Size = new System.Drawing.Size(90, 24);
            this.numProjeksiyonYil.TabIndex = 0;
            this.numProjeksiyonYil.Value = new decimal(new int[] { 5, 0, 0, 0 });
            // 
            // btnRekursifHesapla
            // 
            this.btnRekursifHesapla.BackColor = System.Drawing.Color.FromArgb(39, 174, 96);
            this.btnRekursifHesapla.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRekursifHesapla.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnRekursifHesapla.ForeColor = System.Drawing.Color.White;
            this.btnRekursifHesapla.Location = new System.Drawing.Point(118, 14);
            this.btnRekursifHesapla.Name = "btnRekursifHesapla";
            this.btnRekursifHesapla.Size = new System.Drawing.Size(340, 32);
            this.btnRekursifHesapla.TabIndex = 1;
            this.btnRekursifHesapla.Text = "Rekürsif Yeşil Koridor & N Yıllık Projeksiyon Hesapla";
            this.btnRekursifHesapla.UseVisualStyleBackColor = false;
            this.btnRekursifHesapla.Click += new System.EventHandler(this.btnRekursifHesapla_Click);
            // 
            // txtRekursifSonuc
            // 
            this.txtRekursifSonuc.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.txtRekursifSonuc.Font = new System.Drawing.Font("Consolas", 10F);
            this.txtRekursifSonuc.ForeColor = System.Drawing.Color.FromArgb(209, 250, 229);
            this.txtRekursifSonuc.Location = new System.Drawing.Point(16, 58);
            this.txtRekursifSonuc.Multiline = true;
            this.txtRekursifSonuc.Name = "txtRekursifSonuc";
            this.txtRekursifSonuc.ReadOnly = true;
            this.txtRekursifSonuc.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtRekursifSonuc.Size = new System.Drawing.Size(840, 434);
            this.txtRekursifSonuc.TabIndex = 2;
            // 
            // tabMetin
            // 
            this.tabMetin.Controls.Add(this.txtMetinSonuc);
            this.tabMetin.Controls.Add(this.btnMetinAnaliz);
            this.tabMetin.Controls.Add(this.txtArananKelime);
            this.tabMetin.Controls.Add(this.txtVatandasMesaji);
            this.tabMetin.Location = new System.Drawing.Point(4, 26);
            this.tabMetin.Name = "tabMetin";
            this.tabMetin.Size = new System.Drawing.Size(872, 510);
            this.tabMetin.TabIndex = 3;
            this.tabMetin.Text = "Vatandaş Mesajı String Analizi";
            // 
            // txtVatandasMesaji
            // 
            this.txtVatandasMesaji.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.txtVatandasMesaji.Location = new System.Drawing.Point(16, 16);
            this.txtVatandasMesaji.Multiline = true;
            this.txtVatandasMesaji.Name = "txtVatandasMesaji";
            this.txtVatandasMesaji.Size = new System.Drawing.Size(840, 74);
            this.txtVatandasMesaji.TabIndex = 0;
            this.txtVatandasMesaji.Text = "Mahallemizde daha fazla park ve polis devriyesi istiyoruz, hava kirliliği azalsın.";
            // 
            // txtArananKelime
            // 
            this.txtArananKelime.Location = new System.Drawing.Point(16, 102);
            this.txtArananKelime.Name = "txtArananKelime";
            this.txtArananKelime.Size = new System.Drawing.Size(220, 24);
            this.txtArananKelime.TabIndex = 1;
            this.txtArananKelime.Text = "park";
            // 
            // btnMetinAnaliz
            // 
            this.btnMetinAnaliz.BackColor = System.Drawing.Color.FromArgb(41, 128, 185);
            this.btnMetinAnaliz.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnMetinAnaliz.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnMetinAnaliz.ForeColor = System.Drawing.Color.White;
            this.btnMetinAnaliz.Location = new System.Drawing.Point(248, 99);
            this.btnMetinAnaliz.Name = "btnMetinAnaliz";
            this.btnMetinAnaliz.Size = new System.Drawing.Size(240, 30);
            this.btnMetinAnaliz.TabIndex = 2;
            this.btnMetinAnaliz.Text = "Vatandaş Mesajını Analiz Et";
            this.btnMetinAnaliz.UseVisualStyleBackColor = false;
            this.btnMetinAnaliz.Click += new System.EventHandler(this.btnMetinAnaliz_Click);
            // 
            // txtMetinSonuc
            // 
            this.txtMetinSonuc.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.txtMetinSonuc.Font = new System.Drawing.Font("Consolas", 10F);
            this.txtMetinSonuc.Location = new System.Drawing.Point(16, 142);
            this.txtMetinSonuc.Multiline = true;
            this.txtMetinSonuc.Name = "txtMetinSonuc";
            this.txtMetinSonuc.ReadOnly = true;
            this.txtMetinSonuc.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtMetinSonuc.Size = new System.Drawing.Size(840, 350);
            this.txtMetinSonuc.TabIndex = 3;
            // 
            // tabEkip
            // 
            this.tabEkip.Controls.Add(this.txtEkipYolHaritasi);
            this.tabEkip.Location = new System.Drawing.Point(4, 26);
            this.tabEkip.Name = "tabEkip";
            this.tabEkip.Size = new System.Drawing.Size(872, 510);
            this.tabEkip.TabIndex = 4;
            this.tabEkip.Text = "3 Kişilik Ekip Yol Haritası";
            // 
            // txtEkipYolHaritasi
            // 
            this.txtEkipYolHaritasi.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.txtEkipYolHaritasi.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtEkipYolHaritasi.Font = new System.Drawing.Font("Consolas", 10F);
            this.txtEkipYolHaritasi.ForeColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.txtEkipYolHaritasi.Location = new System.Drawing.Point(0, 0);
            this.txtEkipYolHaritasi.Multiline = true;
            this.txtEkipYolHaritasi.Name = "txtEkipYolHaritasi";
            this.txtEkipYolHaritasi.ReadOnly = true;
            this.txtEkipYolHaritasi.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtEkipYolHaritasi.Size = new System.Drawing.Size(872, 510);
            this.txtEkipYolHaritasi.TabIndex = 0;
            // 
            // FormSorguVeAnaliz
            // 
            this.ClientSize = new System.Drawing.Size(880, 540);
            this.Controls.Add(this.tabAnaliz);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.Name = "FormSorguVeAnaliz";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "METROPOLY — Sorgu, Canlı Grafik, Rekürsif Analiz & Ekip Haritası";
            this.Load += new System.EventHandler(this.FormSorguVeAnaliz_Load);
            this.tabAnaliz.ResumeLayout(false);
            this.tabSorgu.ResumeLayout(false);
            this.tabSorgu.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvYapilar)).EndInit();
            this.tabGrafik.ResumeLayout(false);
            this.tabRekursif.ResumeLayout(false);
            this.tabRekursif.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numProjeksiyonYil)).EndInit();
            this.tabMetin.ResumeLayout(false);
            this.tabMetin.PerformLayout();
            this.tabEkip.ResumeLayout(false);
            this.tabEkip.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
