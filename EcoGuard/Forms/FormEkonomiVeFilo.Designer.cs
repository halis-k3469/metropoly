namespace EcoGuard.Forms
{
    partial class FormEkonomiVeFilo
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.TabControl tabAna;
        private System.Windows.Forms.TabPage tabHazine;
        private System.Windows.Forms.TabPage tabPazar;
        private System.Windows.Forms.TabPage tabFilo;

        // Hazine & Faturalar kontrolleri
        private System.Windows.Forms.Label lblHazineOzeti;
        private System.Windows.Forms.GroupBox grpHazineIslem;
        private System.Windows.Forms.TextBox txtHazineTutar;
        private System.Windows.Forms.Button btnParaYatir;
        private System.Windows.Forms.Button btnParaCek;
        private System.Windows.Forms.GroupBox grpFaturalar;
        private System.Windows.Forms.Label lblFaturaOzeti;
        private System.Windows.Forms.ComboBox cmbFaturaTur;
        private System.Windows.Forms.TextBox txtFaturaTutar;
        private System.Windows.Forms.Button btnFaturaEkle;
        private System.Windows.Forms.Button btnFaturaOde;
        private System.Windows.Forms.Label lblEkonomiMesaj;

        // Eko-Pazar kontrolleri
        private System.Windows.Forms.ListBox lstPazarUrunler;
        private System.Windows.Forms.NumericUpDown numAdet;
        private System.Windows.Forms.Button btnSepeteEkle;
        private System.Windows.Forms.ListBox lstSepet;
        private System.Windows.Forms.Label lblSepetToplam;
        private System.Windows.Forms.Button btnPazarSatinAl;
        private System.Windows.Forms.Button btnSepetTemizle;

        // Filo kontrolleri
        private System.Windows.Forms.ComboBox cmbAracTuru;
        private System.Windows.Forms.TextBox txtAracMarka;
        private System.Windows.Forms.Button btnAracEkle;
        private System.Windows.Forms.ListBox lstFilo;
        private System.Windows.Forms.Button btnPolimorfikCalistir;
        private System.Windows.Forms.Button btnOzelMetotCalistir;
        private System.Windows.Forms.TextBox txtFiloCikti;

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
            this.tabAna = new System.Windows.Forms.TabControl();
            this.tabHazine = new System.Windows.Forms.TabPage();
            this.lblEkonomiMesaj = new System.Windows.Forms.Label();
            this.grpFaturalar = new System.Windows.Forms.GroupBox();
            this.btnFaturaOde = new System.Windows.Forms.Button();
            this.btnFaturaEkle = new System.Windows.Forms.Button();
            this.txtFaturaTutar = new System.Windows.Forms.TextBox();
            this.cmbFaturaTur = new System.Windows.Forms.ComboBox();
            this.lblFaturaOzeti = new System.Windows.Forms.Label();
            this.grpHazineIslem = new System.Windows.Forms.GroupBox();
            this.btnParaCek = new System.Windows.Forms.Button();
            this.btnParaYatir = new System.Windows.Forms.Button();
            this.txtHazineTutar = new System.Windows.Forms.TextBox();
            this.lblHazineOzeti = new System.Windows.Forms.Label();
            this.tabPazar = new System.Windows.Forms.TabPage();
            this.btnSepetTemizle = new System.Windows.Forms.Button();
            this.btnPazarSatinAl = new System.Windows.Forms.Button();
            this.lblSepetToplam = new System.Windows.Forms.Label();
            this.lstSepet = new System.Windows.Forms.ListBox();
            this.btnSepeteEkle = new System.Windows.Forms.Button();
            this.numAdet = new System.Windows.Forms.NumericUpDown();
            this.lstPazarUrunler = new System.Windows.Forms.ListBox();
            this.tabFilo = new System.Windows.Forms.TabPage();
            this.txtFiloCikti = new System.Windows.Forms.TextBox();
            this.btnOzelMetotCalistir = new System.Windows.Forms.Button();
            this.btnPolimorfikCalistir = new System.Windows.Forms.Button();
            this.lstFilo = new System.Windows.Forms.ListBox();
            this.btnAracEkle = new System.Windows.Forms.Button();
            this.txtAracMarka = new System.Windows.Forms.TextBox();
            this.cmbAracTuru = new System.Windows.Forms.ComboBox();
            this.tabAna.SuspendLayout();
            this.tabHazine.SuspendLayout();
            this.grpFaturalar.SuspendLayout();
            this.grpHazineIslem.SuspendLayout();
            this.tabPazar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numAdet)).BeginInit();
            this.tabFilo.SuspendLayout();
            this.SuspendLayout();
            // 
            // tabAna
            // 
            this.tabAna.Controls.Add(this.tabHazine);
            this.tabAna.Controls.Add(this.tabPazar);
            this.tabAna.Controls.Add(this.tabFilo);
            this.tabAna.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabAna.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.tabAna.Location = new System.Drawing.Point(0, 0);
            this.tabAna.Name = "tabAna";
            this.tabAna.SelectedIndex = 0;
            this.tabAna.Size = new System.Drawing.Size(780, 490);
            this.tabAna.TabIndex = 0;
            // 
            // tabHazine
            // 
            this.tabHazine.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.tabHazine.Controls.Add(this.lblEkonomiMesaj);
            this.tabHazine.Controls.Add(this.grpFaturalar);
            this.tabHazine.Controls.Add(this.grpHazineIslem);
            this.tabHazine.Controls.Add(this.lblHazineOzeti);
            this.tabHazine.Location = new System.Drawing.Point(4, 26);
            this.tabHazine.Name = "tabHazine";
            this.tabHazine.Padding = new System.Windows.Forms.Padding(12);
            this.tabHazine.Size = new System.Drawing.Size(772, 460);
            this.tabHazine.TabIndex = 0;
            this.tabHazine.Text = "Hazine ve Altyapı Faturaları (Üye 3)";
            // 
            // lblHazineOzeti
            // 
            this.lblHazineOzeti.BackColor = System.Drawing.Color.FromArgb(15, 39, 46);
            this.lblHazineOzeti.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.lblHazineOzeti.ForeColor = System.Drawing.Color.White;
            this.lblHazineOzeti.Location = new System.Drawing.Point(16, 16);
            this.lblHazineOzeti.Name = "lblHazineOzeti";
            this.lblHazineOzeti.Padding = new System.Windows.Forms.Padding(12);
            this.lblHazineOzeti.Size = new System.Drawing.Size(736, 56);
            this.lblHazineOzeti.TabIndex = 0;
            this.lblHazineOzeti.Text = "Hazine Özeti";
            // 
            // grpHazineIslem
            // 
            this.grpHazineIslem.Controls.Add(this.btnParaCek);
            this.grpHazineIslem.Controls.Add(this.btnParaYatir);
            this.grpHazineIslem.Controls.Add(this.txtHazineTutar);
            this.grpHazineIslem.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.grpHazineIslem.Location = new System.Drawing.Point(16, 88);
            this.grpHazineIslem.Name = "grpHazineIslem";
            this.grpHazineIslem.Size = new System.Drawing.Size(736, 95);
            this.grpHazineIslem.TabIndex = 1;
            this.grpHazineIslem.TabStop = false;
            this.grpHazineIslem.Text = "Hazine Hesabı İşlemleri (struct HazineHesabi — BankaHesabi Modeli)";
            // 
            // txtHazineTutar
            // 
            this.txtHazineTutar.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtHazineTutar.Location = new System.Drawing.Point(18, 38);
            this.txtHazineTutar.Name = "txtHazineTutar";
            this.txtHazineTutar.Size = new System.Drawing.Size(200, 26);
            this.txtHazineTutar.TabIndex = 0;
            this.txtHazineTutar.Text = "500";
            // 
            // btnParaYatir
            // 
            this.btnParaYatir.BackColor = System.Drawing.Color.FromArgb(39, 174, 96);
            this.btnParaYatir.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnParaYatir.ForeColor = System.Drawing.Color.White;
            this.btnParaYatir.Location = new System.Drawing.Point(234, 34);
            this.btnParaYatir.Name = "btnParaYatir";
            this.btnParaYatir.Size = new System.Drawing.Size(220, 34);
            this.btnParaYatir.TabIndex = 1;
            this.btnParaYatir.Text = "Belediye Hibesi Yatır (+EcoTL)";
            this.btnParaYatir.UseVisualStyleBackColor = false;
            this.btnParaYatir.Click += new System.EventHandler(this.btnParaYatir_Click);
            // 
            // btnParaCek
            // 
            this.btnParaCek.BackColor = System.Drawing.Color.FromArgb(192, 57, 43);
            this.btnParaCek.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnParaCek.ForeColor = System.Drawing.Color.White;
            this.btnParaCek.Location = new System.Drawing.Point(468, 34);
            this.btnParaCek.Name = "btnParaCek";
            this.btnParaCek.Size = new System.Drawing.Size(244, 34);
            this.btnParaCek.TabIndex = 2;
            this.btnParaCek.Text = "Acil Fon Çekimi (-EcoTL)";
            this.btnParaCek.UseVisualStyleBackColor = false;
            this.btnParaCek.Click += new System.EventHandler(this.btnParaCek_Click);
            // 
            // grpFaturalar
            // 
            this.grpFaturalar.Controls.Add(this.btnFaturaOde);
            this.grpFaturalar.Controls.Add(this.btnFaturaEkle);
            this.grpFaturalar.Controls.Add(this.txtFaturaTutar);
            this.grpFaturalar.Controls.Add(this.cmbFaturaTur);
            this.grpFaturalar.Controls.Add(this.lblFaturaOzeti);
            this.grpFaturalar.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.grpFaturalar.Location = new System.Drawing.Point(16, 198);
            this.grpFaturalar.Name = "grpFaturalar";
            this.grpFaturalar.Size = new System.Drawing.Size(736, 170);
            this.grpFaturalar.TabIndex = 2;
            this.grpFaturalar.TabStop = false;
            this.grpFaturalar.Text = "Elektrik ve Su Altyapı Faturaları (EvFaturaTakipSistemi Modeli)";
            // 
            // lblFaturaOzeti
            // 
            this.lblFaturaOzeti.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.lblFaturaOzeti.Location = new System.Drawing.Point(18, 32);
            this.lblFaturaOzeti.Name = "lblFaturaOzeti";
            this.lblFaturaOzeti.Size = new System.Drawing.Size(700, 44);
            this.lblFaturaOzeti.TabIndex = 0;
            this.lblFaturaOzeti.Text = "Elektrik Borcu: 0 EcoTL | Su Borcu: 0 EcoTL";
            // 
            // cmbFaturaTur
            // 
            this.cmbFaturaTur.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbFaturaTur.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.cmbFaturaTur.Location = new System.Drawing.Point(18, 96);
            this.cmbFaturaTur.Name = "cmbFaturaTur";
            this.cmbFaturaTur.Size = new System.Drawing.Size(160, 25);
            this.cmbFaturaTur.TabIndex = 1;
            // 
            // txtFaturaTutar
            // 
            this.txtFaturaTutar.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.txtFaturaTutar.Location = new System.Drawing.Point(192, 96);
            this.txtFaturaTutar.Name = "txtFaturaTutar";
            this.txtFaturaTutar.Size = new System.Drawing.Size(140, 25);
            this.txtFaturaTutar.TabIndex = 2;
            this.txtFaturaTutar.Text = "100";
            // 
            // btnFaturaEkle
            // 
            this.btnFaturaEkle.BackColor = System.Drawing.Color.FromArgb(243, 156, 18);
            this.btnFaturaEkle.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnFaturaEkle.ForeColor = System.Drawing.Color.White;
            this.btnFaturaEkle.Location = new System.Drawing.Point(348, 92);
            this.btnFaturaEkle.Name = "btnFaturaEkle";
            this.btnFaturaEkle.Size = new System.Drawing.Size(172, 34);
            this.btnFaturaEkle.TabIndex = 3;
            this.btnFaturaEkle.Text = "Yeni Fatura Ekle";
            this.btnFaturaEkle.UseVisualStyleBackColor = false;
            this.btnFaturaEkle.Click += new System.EventHandler(this.btnFaturaEkle_Click);
            // 
            // btnFaturaOde
            // 
            this.btnFaturaOde.BackColor = System.Drawing.Color.FromArgb(41, 128, 185);
            this.btnFaturaOde.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnFaturaOde.ForeColor = System.Drawing.Color.White;
            this.btnFaturaOde.Location = new System.Drawing.Point(534, 92);
            this.btnFaturaOde.Name = "btnFaturaOde";
            this.btnFaturaOde.Size = new System.Drawing.Size(180, 34);
            this.btnFaturaOde.TabIndex = 4;
            this.btnFaturaOde.Text = "Fatura Öde";
            this.btnFaturaOde.UseVisualStyleBackColor = false;
            this.btnFaturaOde.Click += new System.EventHandler(this.btnFaturaOde_Click);
            // 
            // lblEkonomiMesaj
            // 
            this.lblEkonomiMesaj.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblEkonomiMesaj.ForeColor = System.Drawing.Color.FromArgb(22, 101, 52);
            this.lblEkonomiMesaj.Location = new System.Drawing.Point(16, 384);
            this.lblEkonomiMesaj.Name = "lblEkonomiMesaj";
            this.lblEkonomiMesaj.Size = new System.Drawing.Size(736, 48);
            this.lblEkonomiMesaj.TabIndex = 3;
            this.lblEkonomiMesaj.Text = "İşlem sonucu burada görünür.";
            // 
            // tabPazar
            // 
            this.tabPazar.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.tabPazar.Controls.Add(this.btnSepetTemizle);
            this.tabPazar.Controls.Add(this.btnPazarSatinAl);
            this.tabPazar.Controls.Add(this.lblSepetToplam);
            this.tabPazar.Controls.Add(this.lstSepet);
            this.tabPazar.Controls.Add(this.btnSepeteEkle);
            this.tabPazar.Controls.Add(this.numAdet);
            this.tabPazar.Controls.Add(this.lstPazarUrunler);
            this.tabPazar.Location = new System.Drawing.Point(4, 26);
            this.tabPazar.Name = "tabPazar";
            this.tabPazar.Padding = new System.Windows.Forms.Padding(12);
            this.tabPazar.Size = new System.Drawing.Size(772, 460);
            this.tabPazar.TabIndex = 1;
            this.tabPazar.Text = "Eko-Pazar & Yeşil Teşvik (MarketKasa Modeli)";
            // 
            // lstPazarUrunler
            // 
            this.lstPazarUrunler.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lstPazarUrunler.ItemHeight = 20;
            this.lstPazarUrunler.Location = new System.Drawing.Point(16, 18);
            this.lstPazarUrunler.Name = "lstPazarUrunler";
            this.lstPazarUrunler.Size = new System.Drawing.Size(736, 130);
            this.lstPazarUrunler.TabIndex = 0;
            // 
            // numAdet
            // 
            this.numAdet.Location = new System.Drawing.Point(16, 162);
            this.numAdet.Maximum = new decimal(new int[] { 20, 0, 0, 0 });
            this.numAdet.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.numAdet.Name = "numAdet";
            this.numAdet.Size = new System.Drawing.Size(90, 24);
            this.numAdet.TabIndex = 1;
            this.numAdet.Value = new decimal(new int[] { 1, 0, 0, 0 });
            // 
            // btnSepeteEkle
            // 
            this.btnSepeteEkle.BackColor = System.Drawing.Color.FromArgb(39, 174, 96);
            this.btnSepeteEkle.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSepeteEkle.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnSepeteEkle.ForeColor = System.Drawing.Color.White;
            this.btnSepeteEkle.Location = new System.Drawing.Point(118, 158);
            this.btnSepeteEkle.Name = "btnSepeteEkle";
            this.btnSepeteEkle.Size = new System.Drawing.Size(190, 32);
            this.btnSepeteEkle.TabIndex = 2;
            this.btnSepeteEkle.Text = "Sepete Ekle";
            this.btnSepeteEkle.UseVisualStyleBackColor = false;
            this.btnSepeteEkle.Click += new System.EventHandler(this.btnSepeteEkle_Click);
            // 
            // lstSepet
            // 
            this.lstSepet.Font = new System.Drawing.Font("Consolas", 9.5F);
            this.lstSepet.Location = new System.Drawing.Point(16, 204);
            this.lstSepet.Name = "lstSepet";
            this.lstSepet.Size = new System.Drawing.Size(736, 134);
            this.lstSepet.TabIndex = 3;
            // 
            // lblSepetToplam
            // 
            this.lblSepetToplam.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.lblSepetToplam.Location = new System.Drawing.Point(16, 350);
            this.lblSepetToplam.Name = "lblSepetToplam";
            this.lblSepetToplam.Size = new System.Drawing.Size(736, 38);
            this.lblSepetToplam.TabIndex = 4;
            this.lblSepetToplam.Text = "Sepet Toplamı: 0 EcoTL";
            // 
            // btnPazarSatinAl
            // 
            this.btnPazarSatinAl.BackColor = System.Drawing.Color.FromArgb(41, 128, 185);
            this.btnPazarSatinAl.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPazarSatinAl.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnPazarSatinAl.ForeColor = System.Drawing.Color.White;
            this.btnPazarSatinAl.Location = new System.Drawing.Point(16, 398);
            this.btnPazarSatinAl.Name = "btnPazarSatinAl";
            this.btnPazarSatinAl.Size = new System.Drawing.Size(260, 38);
            this.btnPazarSatinAl.TabIndex = 5;
            this.btnPazarSatinAl.Text = "Sepeti Onayla ve Uygula";
            this.btnPazarSatinAl.UseVisualStyleBackColor = false;
            this.btnPazarSatinAl.Click += new System.EventHandler(this.btnPazarSatinAl_Click);
            // 
            // btnSepetTemizle
            // 
            this.btnSepetTemizle.BackColor = System.Drawing.Color.FromArgb(148, 163, 184);
            this.btnSepetTemizle.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSepetTemizle.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnSepetTemizle.ForeColor = System.Drawing.Color.White;
            this.btnSepetTemizle.Location = new System.Drawing.Point(290, 398);
            this.btnSepetTemizle.Name = "btnSepetTemizle";
            this.btnSepetTemizle.Size = new System.Drawing.Size(150, 38);
            this.btnSepetTemizle.TabIndex = 6;
            this.btnSepetTemizle.Text = "Sepeti Temizle";
            this.btnSepetTemizle.UseVisualStyleBackColor = false;
            this.btnSepetTemizle.Click += new System.EventHandler(this.btnSepetTemizle_Click);
            // 
            // tabFilo
            // 
            this.tabFilo.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.tabFilo.Controls.Add(this.txtFiloCikti);
            this.tabFilo.Controls.Add(this.btnOzelMetotCalistir);
            this.tabFilo.Controls.Add(this.btnPolimorfikCalistir);
            this.tabFilo.Controls.Add(this.lstFilo);
            this.tabFilo.Controls.Add(this.btnAracEkle);
            this.tabFilo.Controls.Add(this.txtAracMarka);
            this.tabFilo.Controls.Add(this.cmbAracTuru);
            this.tabFilo.Location = new System.Drawing.Point(4, 26);
            this.tabFilo.Name = "tabFilo";
            this.tabFilo.Padding = new System.Windows.Forms.Padding(12);
            this.tabFilo.Size = new System.Drawing.Size(772, 460);
            this.tabFilo.TabIndex = 2;
            this.tabFilo.Text = "Ulaşım & Güvenlik Filosu (Polimorfizm - Üye 2)";
            // 
            // cmbAracTuru
            // 
            this.cmbAracTuru.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbAracTuru.Location = new System.Drawing.Point(16, 18);
            this.cmbAracTuru.Name = "cmbAracTuru";
            this.cmbAracTuru.Size = new System.Drawing.Size(260, 24);
            this.cmbAracTuru.TabIndex = 0;
            // 
            // txtAracMarka
            // 
            this.txtAracMarka.Location = new System.Drawing.Point(290, 18);
            this.txtAracMarka.Name = "txtAracMarka";
            this.txtAracMarka.Size = new System.Drawing.Size(220, 24);
            this.txtAracMarka.TabIndex = 1;
            this.txtAracMarka.Text = "EcoLine-2026";
            // 
            // btnAracEkle
            // 
            this.btnAracEkle.BackColor = System.Drawing.Color.FromArgb(39, 174, 96);
            this.btnAracEkle.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAracEkle.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnAracEkle.ForeColor = System.Drawing.Color.White;
            this.btnAracEkle.Location = new System.Drawing.Point(524, 15);
            this.btnAracEkle.Name = "btnAracEkle";
            this.btnAracEkle.Size = new System.Drawing.Size(228, 30);
            this.btnAracEkle.TabIndex = 2;
            this.btnAracEkle.Text = "Filoya Araç Satın Al";
            this.btnAracEkle.UseVisualStyleBackColor = false;
            this.btnAracEkle.Click += new System.EventHandler(this.btnAracEkle_Click);
            // 
            // lstFilo
            // 
            this.lstFilo.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lstFilo.Location = new System.Drawing.Point(16, 58);
            this.lstFilo.Name = "lstFilo";
            this.lstFilo.Size = new System.Drawing.Size(736, 130);
            this.lstFilo.TabIndex = 3;
            // 
            // btnPolimorfikCalistir
            // 
            this.btnPolimorfikCalistir.BackColor = System.Drawing.Color.FromArgb(41, 128, 185);
            this.btnPolimorfikCalistir.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPolimorfikCalistir.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnPolimorfikCalistir.ForeColor = System.Drawing.Color.White;
            this.btnPolimorfikCalistir.Location = new System.Drawing.Point(16, 200);
            this.btnPolimorfikCalistir.Name = "btnPolimorfikCalistir";
            this.btnPolimorfikCalistir.Size = new System.Drawing.Size(360, 34);
            this.btnPolimorfikCalistir.TabIndex = 4;
            this.btnPolimorfikCalistir.Text = "Tüm Filoyu Polimorfik Çalıştır (HareketEt)";
            this.btnPolimorfikCalistir.UseVisualStyleBackColor = false;
            this.btnPolimorfikCalistir.Click += new System.EventHandler(this.btnPolimorfikCalistir_Click);
            // 
            // btnOzelMetotCalistir
            // 
            this.btnOzelMetotCalistir.BackColor = System.Drawing.Color.FromArgb(142, 68, 173);
            this.btnOzelMetotCalistir.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnOzelMetotCalistir.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnOzelMetotCalistir.ForeColor = System.Drawing.Color.White;
            this.btnOzelMetotCalistir.Location = new System.Drawing.Point(392, 200);
            this.btnOzelMetotCalistir.Name = "btnOzelMetotCalistir";
            this.btnOzelMetotCalistir.Size = new System.Drawing.Size(360, 34);
            this.btnOzelMetotCalistir.TabIndex = 5;
            this.btnOzelMetotCalistir.Text = "Seçili Aracın Özel Metodunu Çalıştır (Cast)";
            this.btnOzelMetotCalistir.UseVisualStyleBackColor = false;
            this.btnOzelMetotCalistir.Click += new System.EventHandler(this.btnOzelMetotCalistir_Click);
            // 
            // txtFiloCikti
            // 
            this.txtFiloCikti.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.txtFiloCikti.Font = new System.Drawing.Font("Consolas", 9.5F);
            this.txtFiloCikti.ForeColor = System.Drawing.Color.FromArgb(134, 239, 172);
            this.txtFiloCikti.Location = new System.Drawing.Point(16, 246);
            this.txtFiloCikti.Multiline = true;
            this.txtFiloCikti.Name = "txtFiloCikti";
            this.txtFiloCikti.ReadOnly = true;
            this.txtFiloCikti.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtFiloCikti.Size = new System.Drawing.Size(736, 194);
            this.txtFiloCikti.TabIndex = 6;
            // 
            // FormEkonomiVeFilo
            // 
            this.ClientSize = new System.Drawing.Size(780, 490);
            this.Controls.Add(this.tabAna);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.Name = "FormEkonomiVeFilo";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "METROPOLY — Ekonomi, Eko-Pazar ve Polimorfik Filo Yönetimi";
            this.Load += new System.EventHandler(this.FormEkonomiVeFilo_Load);
            this.tabAna.ResumeLayout(false);
            this.tabHazine.ResumeLayout(false);
            this.grpFaturalar.ResumeLayout(false);
            this.grpFaturalar.PerformLayout();
            this.grpHazineIslem.ResumeLayout(false);
            this.grpHazineIslem.PerformLayout();
            this.tabPazar.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.numAdet)).EndInit();
            this.tabFilo.ResumeLayout(false);
            this.tabFilo.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
