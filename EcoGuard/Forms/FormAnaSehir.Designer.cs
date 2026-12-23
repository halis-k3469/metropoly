namespace EcoGuard.Forms
{
    partial class FormAnaSehir
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.Panel pnlUstHud;
        private System.Windows.Forms.Label lblSehirBaslik;
        private System.Windows.Forms.Label lblTurHava;
        private System.Windows.Forms.Label lblButce;
        private System.Windows.Forms.Label lblNufusKarbon;
        private System.Windows.Forms.Label lblMutlulukGuvenlik;
        private System.Windows.Forms.Label lblEkoNotu;

        private System.Windows.Forms.Panel pnlKaynakCubugu;
        private System.Windows.Forms.Button btnSebekeYukselt;

        private System.Windows.Forms.Panel pnlSolInsa;
        private System.Windows.Forms.Label lblInsaBaslik;
        private System.Windows.Forms.Button btnModIncele;
        private System.Windows.Forms.Button btnInsaMustakilEv;
        private System.Windows.Forms.Button btnInsaApartman;
        private System.Windows.Forms.Button btnInsaOkulSaglik;
        private System.Windows.Forms.Button btnInsaPark;
        private System.Windows.Forms.Button btnInsaDonusum;
        private System.Windows.Forms.Button btnInsaSanayi;
        private System.Windows.Forms.Button btnInsaPolis;
        private System.Windows.Forms.Button btnInsaAskeri;
        private System.Windows.Forms.Button btnInsaTekYol;
        private System.Windows.Forms.Button btnInsaCiftYol;
        private System.Windows.Forms.Label lblModullerBaslik;
        private System.Windows.Forms.Button btnEkonomiForm;
        private System.Windows.Forms.Button btnSanalOdemeForm;
        private System.Windows.Forms.Button btnSorguForm;
        private System.Windows.Forms.Button btnEkipYolHaritasi;

        private System.Windows.Forms.Panel pnlOrtaKapsayici;
        private System.Windows.Forms.Label lblHaritaModBilgi;
        private System.Windows.Forms.Panel pnlHarita;

        private System.Windows.Forms.Panel pnlSagKontrol;
        private System.Windows.Forms.GroupBox grpTur;
        private System.Windows.Forms.Button btnSonrakiTur;
        private System.Windows.Forms.Button btnOtoSim;
        private System.Windows.Forms.Button btnGuvenlikTest;

        private System.Windows.Forms.GroupBox grpSeciliBina;
        private System.Windows.Forms.Label lblSeciliBilgi;
        private System.Windows.Forms.Button btnYukselt;
        private System.Windows.Forms.Button btnOnar;
        private System.Windows.Forms.Button btnOzelEylem;
        private System.Windows.Forms.Button btnYik;

        private System.Windows.Forms.GroupBox grpMisyonlar;
        private System.Windows.Forms.ListBox lstMisyonlar;

        private System.Windows.Forms.GroupBox grpGunluk;
        private System.Windows.Forms.ListBox lstGunluk;

        private System.Windows.Forms.Timer tmrOtoSim;
        private System.Windows.Forms.Timer tmrAnimasyon;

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
            this.pnlUstHud = new System.Windows.Forms.Panel();
            this.lblEkoNotu = new System.Windows.Forms.Label();
            this.lblMutlulukGuvenlik = new System.Windows.Forms.Label();
            this.lblNufusKarbon = new System.Windows.Forms.Label();
            this.lblButce = new System.Windows.Forms.Label();
            this.lblTurHava = new System.Windows.Forms.Label();
            this.lblSehirBaslik = new System.Windows.Forms.Label();
            this.pnlKaynakCubugu = new System.Windows.Forms.Panel();
            this.btnSebekeYukselt = new System.Windows.Forms.Button();
            this.pnlSolInsa = new System.Windows.Forms.Panel();
            this.btnEkipYolHaritasi = new System.Windows.Forms.Button();
            this.btnSorguForm = new System.Windows.Forms.Button();
            this.btnSanalOdemeForm = new System.Windows.Forms.Button();
            this.btnEkonomiForm = new System.Windows.Forms.Button();
            this.lblModullerBaslik = new System.Windows.Forms.Label();
            this.btnInsaCiftYol = new System.Windows.Forms.Button();
            this.btnInsaTekYol = new System.Windows.Forms.Button();
            this.btnInsaAskeri = new System.Windows.Forms.Button();
            this.btnInsaPolis = new System.Windows.Forms.Button();
            this.btnInsaSanayi = new System.Windows.Forms.Button();
            this.btnInsaDonusum = new System.Windows.Forms.Button();
            this.btnInsaPark = new System.Windows.Forms.Button();
            this.btnInsaOkulSaglik = new System.Windows.Forms.Button();
            this.btnInsaApartman = new System.Windows.Forms.Button();
            this.btnInsaMustakilEv = new System.Windows.Forms.Button();
            this.btnModIncele = new System.Windows.Forms.Button();
            this.lblInsaBaslik = new System.Windows.Forms.Label();
            this.pnlSagKontrol = new System.Windows.Forms.Panel();
            this.grpGunluk = new System.Windows.Forms.GroupBox();
            this.lstGunluk = new System.Windows.Forms.ListBox();
            this.grpMisyonlar = new System.Windows.Forms.GroupBox();
            this.lstMisyonlar = new System.Windows.Forms.ListBox();
            this.grpSeciliBina = new System.Windows.Forms.GroupBox();
            this.btnYik = new System.Windows.Forms.Button();
            this.btnOzelEylem = new System.Windows.Forms.Button();
            this.btnOnar = new System.Windows.Forms.Button();
            this.btnYukselt = new System.Windows.Forms.Button();
            this.lblSeciliBilgi = new System.Windows.Forms.Label();
            this.grpTur = new System.Windows.Forms.GroupBox();
            this.btnGuvenlikTest = new System.Windows.Forms.Button();
            this.btnOtoSim = new System.Windows.Forms.Button();
            this.btnSonrakiTur = new System.Windows.Forms.Button();
            this.pnlOrtaKapsayici = new System.Windows.Forms.Panel();
            this.pnlHarita = new System.Windows.Forms.Panel();
            this.lblHaritaModBilgi = new System.Windows.Forms.Label();
            this.tmrOtoSim = new System.Windows.Forms.Timer(this.components);
            this.tmrAnimasyon = new System.Windows.Forms.Timer(this.components);
            this.pnlUstHud.SuspendLayout();
            this.pnlKaynakCubugu.SuspendLayout();
            this.pnlSolInsa.SuspendLayout();
            this.pnlSagKontrol.SuspendLayout();
            this.grpGunluk.SuspendLayout();
            this.grpMisyonlar.SuspendLayout();
            this.grpSeciliBina.SuspendLayout();
            this.grpTur.SuspendLayout();
            this.pnlOrtaKapsayici.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlUstHud
            // 
            this.pnlUstHud.BackColor = System.Drawing.Color.FromArgb(15, 39, 46);
            this.pnlUstHud.Controls.Add(this.lblEkoNotu);
            this.pnlUstHud.Controls.Add(this.lblMutlulukGuvenlik);
            this.pnlUstHud.Controls.Add(this.lblNufusKarbon);
            this.pnlUstHud.Controls.Add(this.lblButce);
            this.pnlUstHud.Controls.Add(this.lblTurHava);
            this.pnlUstHud.Controls.Add(this.lblSehirBaslik);
            this.pnlUstHud.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlUstHud.Location = new System.Drawing.Point(0, 0);
            this.pnlUstHud.Name = "pnlUstHud";
            this.pnlUstHud.Size = new System.Drawing.Size(1280, 62);
            this.pnlUstHud.TabIndex = 0;
            // 
            // lblSehirBaslik
            // 
            this.lblSehirBaslik.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
            this.lblSehirBaslik.ForeColor = System.Drawing.Color.FromArgb(46, 204, 113);
            this.lblSehirBaslik.Location = new System.Drawing.Point(14, 6);
            this.lblSehirBaslik.Name = "lblSehirBaslik";
            this.lblSehirBaslik.Size = new System.Drawing.Size(340, 25);
            this.lblSehirBaslik.TabIndex = 0;
            this.lblSehirBaslik.Text = "METROPOLY 3D ŞEHİR";
            // 
            // lblTurHava
            // 
            this.lblTurHava.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular);
            this.lblTurHava.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225);
            this.lblTurHava.Location = new System.Drawing.Point(16, 33);
            this.lblTurHava.Name = "lblTurHava";
            this.lblTurHava.Size = new System.Drawing.Size(340, 20);
            this.lblTurHava.TabIndex = 1;
            this.lblTurHava.Text = "Tur 1 | İlkbahar | Güneşli";
            // 
            // lblButce
            // 
            this.lblButce.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblButce.BackColor = System.Drawing.Color.FromArgb(23, 56, 66);
            this.lblButce.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.lblButce.ForeColor = System.Drawing.Color.FromArgb(250, 204, 21);
            this.lblButce.Location = new System.Drawing.Point(400, 10);
            this.lblButce.Name = "lblButce";
            this.lblButce.Size = new System.Drawing.Size(210, 42);
            this.lblButce.TabIndex = 2;
            this.lblButce.Text = "Bütçe: 8.000 EcoTL";
            this.lblButce.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // lblNufusKarbon
            // 
            this.lblNufusKarbon.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblNufusKarbon.BackColor = System.Drawing.Color.FromArgb(23, 56, 66);
            this.lblNufusKarbon.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblNufusKarbon.ForeColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.lblNufusKarbon.Location = new System.Drawing.Point(624, 10);
            this.lblNufusKarbon.Name = "lblNufusKarbon";
            this.lblNufusKarbon.Size = new System.Drawing.Size(245, 42);
            this.lblNufusKarbon.TabIndex = 3;
            this.lblNufusKarbon.Text = "Nüfus: 0 | Karbon: 14";
            this.lblNufusKarbon.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // lblMutlulukGuvenlik
            // 
            this.lblMutlulukGuvenlik.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblMutlulukGuvenlik.BackColor = System.Drawing.Color.FromArgb(23, 56, 66);
            this.lblMutlulukGuvenlik.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblMutlulukGuvenlik.ForeColor = System.Drawing.Color.FromArgb(134, 239, 172);
            this.lblMutlulukGuvenlik.Location = new System.Drawing.Point(883, 10);
            this.lblMutlulukGuvenlik.Name = "lblMutlulukGuvenlik";
            this.lblMutlulukGuvenlik.Size = new System.Drawing.Size(262, 42);
            this.lblMutlulukGuvenlik.TabIndex = 4;
            this.lblMutlulukGuvenlik.Text = "Mutluluk: %74 | Güvenlik: %45";
            this.lblMutlulukGuvenlik.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // lblEkoNotu
            // 
            this.lblEkoNotu.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblEkoNotu.BackColor = System.Drawing.Color.FromArgb(39, 174, 96);
            this.lblEkoNotu.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
            this.lblEkoNotu.ForeColor = System.Drawing.Color.White;
            this.lblEkoNotu.Location = new System.Drawing.Point(1159, 10);
            this.lblEkoNotu.Name = "lblEkoNotu";
            this.lblEkoNotu.Size = new System.Drawing.Size(107, 42);
            this.lblEkoNotu.TabIndex = 5;
            this.lblEkoNotu.Text = "NOT: B";
            this.lblEkoNotu.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // pnlKaynakCubugu
            // 
            this.pnlKaynakCubugu.BackColor = System.Drawing.Color.FromArgb(19, 28, 42);
            this.pnlKaynakCubugu.Controls.Add(this.btnSebekeYukselt);
            this.pnlKaynakCubugu.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlKaynakCubugu.Location = new System.Drawing.Point(0, 62);
            this.pnlKaynakCubugu.Name = "pnlKaynakCubugu";
            this.pnlKaynakCubugu.Size = new System.Drawing.Size(1280, 52);
            this.pnlKaynakCubugu.TabIndex = 1;
            this.pnlKaynakCubugu.Paint += new System.Windows.Forms.PaintEventHandler(this.pnlKaynakCubugu_Paint);
            // 
            // btnSebekeYukselt
            // 
            this.btnSebekeYukselt.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnSebekeYukselt.BackColor = System.Drawing.Color.FromArgb(14, 116, 144);
            this.btnSebekeYukselt.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSebekeYukselt.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnSebekeYukselt.ForeColor = System.Drawing.Color.White;
            this.btnSebekeYukselt.Location = new System.Drawing.Point(1082, 9);
            this.btnSebekeYukselt.Name = "btnSebekeYukselt";
            this.btnSebekeYukselt.Size = new System.Drawing.Size(184, 34);
            this.btnSebekeYukselt.TabIndex = 0;
            this.btnSebekeYukselt.Text = "Şebeke Güçlendir (Sv.1)";
            this.btnSebekeYukselt.UseVisualStyleBackColor = false;
            this.btnSebekeYukselt.Click += new System.EventHandler(this.btnSebekeYukselt_Click);
            // 
            // pnlSolInsa
            // 
            this.pnlSolInsa.BackColor = System.Drawing.Color.FromArgb(16, 36, 46);
            this.pnlSolInsa.Controls.Add(this.btnEkipYolHaritasi);
            this.pnlSolInsa.Controls.Add(this.btnSorguForm);
            this.pnlSolInsa.Controls.Add(this.btnSanalOdemeForm);
            this.pnlSolInsa.Controls.Add(this.btnEkonomiForm);
            this.pnlSolInsa.Controls.Add(this.lblModullerBaslik);
            this.pnlSolInsa.Controls.Add(this.btnInsaCiftYol);
            this.pnlSolInsa.Controls.Add(this.btnInsaTekYol);
            this.pnlSolInsa.Controls.Add(this.btnInsaAskeri);
            this.pnlSolInsa.Controls.Add(this.btnInsaPolis);
            this.pnlSolInsa.Controls.Add(this.btnInsaSanayi);
            this.pnlSolInsa.Controls.Add(this.btnInsaDonusum);
            this.pnlSolInsa.Controls.Add(this.btnInsaPark);
            this.pnlSolInsa.Controls.Add(this.btnInsaOkulSaglik);
            this.pnlSolInsa.Controls.Add(this.btnInsaApartman);
            this.pnlSolInsa.Controls.Add(this.btnInsaMustakilEv);
            this.pnlSolInsa.Controls.Add(this.btnModIncele);
            this.pnlSolInsa.Controls.Add(this.lblInsaBaslik);
            this.pnlSolInsa.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlSolInsa.Location = new System.Drawing.Point(0, 114);
            this.pnlSolInsa.Name = "pnlSolInsa";
            this.pnlSolInsa.Size = new System.Drawing.Size(224, 646);
            this.pnlSolInsa.TabIndex = 2;
            // 
            // lblInsaBaslik
            // 
            this.lblInsaBaslik.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.lblInsaBaslik.ForeColor = System.Drawing.Color.FromArgb(148, 163, 184);
            this.lblInsaBaslik.Location = new System.Drawing.Point(12, 6);
            this.lblInsaBaslik.Name = "lblInsaBaslik";
            this.lblInsaBaslik.Size = new System.Drawing.Size(200, 16);
            this.lblInsaBaslik.TabIndex = 0;
            this.lblInsaBaslik.Text = "BİNA & YOL İNŞA ARAÇLARI";
            // 
            // btnModIncele
            // 
            this.btnModIncele.BackColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.btnModIncele.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnModIncele.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnModIncele.ForeColor = System.Drawing.Color.White;
            this.btnModIncele.Location = new System.Drawing.Point(12, 26);
            this.btnModIncele.Name = "btnModIncele";
            this.btnModIncele.Size = new System.Drawing.Size(200, 28);
            this.btnModIncele.TabIndex = 1;
            this.btnModIncele.Text = "Gezin / Bina Seç";
            this.btnModIncele.UseVisualStyleBackColor = false;
            this.btnModIncele.Click += new System.EventHandler(this.btnModIncele_Click);
            // 
            // btnInsaMustakilEv
            // 
            this.btnInsaMustakilEv.BackColor = System.Drawing.Color.FromArgb(46, 134, 193);
            this.btnInsaMustakilEv.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnInsaMustakilEv.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnInsaMustakilEv.ForeColor = System.Drawing.Color.White;
            this.btnInsaMustakilEv.Location = new System.Drawing.Point(12, 58);
            this.btnInsaMustakilEv.Name = "btnInsaMustakilEv";
            this.btnInsaMustakilEv.Size = new System.Drawing.Size(200, 29);
            this.btnInsaMustakilEv.TabIndex = 2;
            this.btnInsaMustakilEv.Text = "Müstakil Ev (550)";
            this.btnInsaMustakilEv.UseVisualStyleBackColor = false;
            this.btnInsaMustakilEv.Click += new System.EventHandler(this.btnInsaSecim_Click);
            // 
            // btnInsaApartman
            // 
            this.btnInsaApartman.BackColor = System.Drawing.Color.FromArgb(31, 97, 141);
            this.btnInsaApartman.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnInsaApartman.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnInsaApartman.ForeColor = System.Drawing.Color.White;
            this.btnInsaApartman.Location = new System.Drawing.Point(12, 91);
            this.btnInsaApartman.Name = "btnInsaApartman";
            this.btnInsaApartman.Size = new System.Drawing.Size(200, 29);
            this.btnInsaApartman.TabIndex = 3;
            this.btnInsaApartman.Text = "Yeşil Apartman Kulesi (950)";
            this.btnInsaApartman.UseVisualStyleBackColor = false;
            this.btnInsaApartman.Click += new System.EventHandler(this.btnInsaSecim_Click);
            // 
            // btnInsaOkulSaglik
            // 
            this.btnInsaOkulSaglik.BackColor = System.Drawing.Color.FromArgb(14, 116, 144);
            this.btnInsaOkulSaglik.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnInsaOkulSaglik.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnInsaOkulSaglik.ForeColor = System.Drawing.Color.White;
            this.btnInsaOkulSaglik.Location = new System.Drawing.Point(12, 124);
            this.btnInsaOkulSaglik.Name = "btnInsaOkulSaglik";
            this.btnInsaOkulSaglik.Size = new System.Drawing.Size(200, 29);
            this.btnInsaOkulSaglik.TabIndex = 4;
            this.btnInsaOkulSaglik.Text = "Okul & Sağlık Mrk. (850)";
            this.btnInsaOkulSaglik.UseVisualStyleBackColor = false;
            this.btnInsaOkulSaglik.Click += new System.EventHandler(this.btnInsaSecim_Click);
            // 
            // btnInsaPark
            // 
            this.btnInsaPark.BackColor = System.Drawing.Color.FromArgb(39, 174, 96);
            this.btnInsaPark.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnInsaPark.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnInsaPark.ForeColor = System.Drawing.Color.White;
            this.btnInsaPark.Location = new System.Drawing.Point(12, 157);
            this.btnInsaPark.Name = "btnInsaPark";
            this.btnInsaPark.Size = new System.Drawing.Size(200, 29);
            this.btnInsaPark.TabIndex = 5;
            this.btnInsaPark.Text = "Sosyal Yaşam Parkı (450)";
            this.btnInsaPark.UseVisualStyleBackColor = false;
            this.btnInsaPark.Click += new System.EventHandler(this.btnInsaSecim_Click);
            // 
            // btnInsaDonusum
            // 
            this.btnInsaDonusum.BackColor = System.Drawing.Color.FromArgb(20, 143, 119);
            this.btnInsaDonusum.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnInsaDonusum.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnInsaDonusum.ForeColor = System.Drawing.Color.White;
            this.btnInsaDonusum.Location = new System.Drawing.Point(12, 190);
            this.btnInsaDonusum.Name = "btnInsaDonusum";
            this.btnInsaDonusum.Size = new System.Drawing.Size(200, 29);
            this.btnInsaDonusum.TabIndex = 6;
            this.btnInsaDonusum.Text = "Geri Dönüşüm Tesisi (800)";
            this.btnInsaDonusum.UseVisualStyleBackColor = false;
            this.btnInsaDonusum.Click += new System.EventHandler(this.btnInsaSecim_Click);
            // 
            // btnInsaSanayi
            // 
            this.btnInsaSanayi.BackColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.btnInsaSanayi.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnInsaSanayi.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnInsaSanayi.ForeColor = System.Drawing.Color.White;
            this.btnInsaSanayi.Location = new System.Drawing.Point(12, 223);
            this.btnInsaSanayi.Name = "btnInsaSanayi";
            this.btnInsaSanayi.Size = new System.Drawing.Size(200, 29);
            this.btnInsaSanayi.TabIndex = 7;
            this.btnInsaSanayi.Text = "Üretim Fabrikası (1100)";
            this.btnInsaSanayi.UseVisualStyleBackColor = false;
            this.btnInsaSanayi.Click += new System.EventHandler(this.btnInsaSecim_Click);
            // 
            // btnInsaPolis
            // 
            this.btnInsaPolis.BackColor = System.Drawing.Color.FromArgb(52, 73, 194);
            this.btnInsaPolis.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnInsaPolis.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnInsaPolis.ForeColor = System.Drawing.Color.White;
            this.btnInsaPolis.Location = new System.Drawing.Point(12, 256);
            this.btnInsaPolis.Name = "btnInsaPolis";
            this.btnInsaPolis.Size = new System.Drawing.Size(200, 29);
            this.btnInsaPolis.TabIndex = 8;
            this.btnInsaPolis.Text = "Polis Merkezi (950)";
            this.btnInsaPolis.UseVisualStyleBackColor = false;
            this.btnInsaPolis.Click += new System.EventHandler(this.btnInsaSecim_Click);
            // 
            // btnInsaAskeri
            // 
            this.btnInsaAskeri.BackColor = System.Drawing.Color.FromArgb(44, 62, 80);
            this.btnInsaAskeri.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnInsaAskeri.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnInsaAskeri.ForeColor = System.Drawing.Color.FromArgb(250, 204, 21);
            this.btnInsaAskeri.Location = new System.Drawing.Point(12, 289);
            this.btnInsaAskeri.Name = "btnInsaAskeri";
            this.btnInsaAskeri.Size = new System.Drawing.Size(200, 29);
            this.btnInsaAskeri.TabIndex = 9;
            this.btnInsaAskeri.Text = "Askeri Komutanlık (1600)";
            this.btnInsaAskeri.UseVisualStyleBackColor = false;
            this.btnInsaAskeri.Click += new System.EventHandler(this.btnInsaSecim_Click);
            // 
            // btnInsaTekYol
            // 
            this.btnInsaTekYol.BackColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.btnInsaTekYol.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnInsaTekYol.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnInsaTekYol.ForeColor = System.Drawing.Color.White;
            this.btnInsaTekYol.Location = new System.Drawing.Point(12, 326);
            this.btnInsaTekYol.Name = "btnInsaTekYol";
            this.btnInsaTekYol.Size = new System.Drawing.Size(200, 30);
            this.btnInsaTekYol.TabIndex = 10;
            this.btnInsaTekYol.Text = "Tek Şeritli Yol Döşe (80)";
            this.btnInsaTekYol.UseVisualStyleBackColor = false;
            this.btnInsaTekYol.Click += new System.EventHandler(this.btnInsaSecim_Click);
            // 
            // btnInsaCiftYol
            // 
            this.btnInsaCiftYol.BackColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.btnInsaCiftYol.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnInsaCiftYol.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnInsaCiftYol.ForeColor = System.Drawing.Color.FromArgb(250, 204, 21);
            this.btnInsaCiftYol.Location = new System.Drawing.Point(12, 360);
            this.btnInsaCiftYol.Name = "btnInsaCiftYol";
            this.btnInsaCiftYol.Size = new System.Drawing.Size(200, 31);
            this.btnInsaCiftYol.TabIndex = 11;
            this.btnInsaCiftYol.Text = "Çift Şeritli Bulvar Döşe (160)";
            this.btnInsaCiftYol.UseVisualStyleBackColor = false;
            this.btnInsaCiftYol.Click += new System.EventHandler(this.btnInsaSecim_Click);
            // 
            // lblModullerBaslik
            // 
            this.lblModullerBaslik.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.lblModullerBaslik.ForeColor = System.Drawing.Color.FromArgb(148, 163, 184);
            this.lblModullerBaslik.Location = new System.Drawing.Point(12, 404);
            this.lblModullerBaslik.Name = "lblModullerBaslik";
            this.lblModullerBaslik.Size = new System.Drawing.Size(200, 18);
            this.lblModullerBaslik.TabIndex = 12;
            this.lblModullerBaslik.Text = "MODÜL EKRANLARI";
            // 
            // btnEkonomiForm
            // 
            this.btnEkonomiForm.BackColor = System.Drawing.Color.FromArgb(30, 64, 175);
            this.btnEkonomiForm.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnEkonomiForm.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnEkonomiForm.ForeColor = System.Drawing.Color.White;
            this.btnEkonomiForm.Location = new System.Drawing.Point(12, 426);
            this.btnEkonomiForm.Name = "btnEkonomiForm";
            this.btnEkonomiForm.Size = new System.Drawing.Size(200, 35);
            this.btnEkonomiForm.TabIndex = 13;
            this.btnEkonomiForm.Text = "Ekonomi, Pazar & Filo";
            this.btnEkonomiForm.UseVisualStyleBackColor = false;
            this.btnEkonomiForm.Click += new System.EventHandler(this.btnEkonomiForm_Click);
            // 
            // btnSanalOdemeForm
            // 
            this.btnSanalOdemeForm.BackColor = System.Drawing.Color.FromArgb(20, 88, 214);
            this.btnSanalOdemeForm.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSanalOdemeForm.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnSanalOdemeForm.ForeColor = System.Drawing.Color.White;
            this.btnSanalOdemeForm.Location = new System.Drawing.Point(12, 466);
            this.btnSanalOdemeForm.Name = "btnSanalOdemeForm";
            this.btnSanalOdemeForm.Size = new System.Drawing.Size(200, 35);
            this.btnSanalOdemeForm.TabIndex = 14;
            this.btnSanalOdemeForm.Text = "+ Bütçe Al (EcoPay 3D)";
            this.btnSanalOdemeForm.UseVisualStyleBackColor = false;
            this.btnSanalOdemeForm.Click += new System.EventHandler(this.btnSanalOdemeForm_Click);
            // 
            // btnSorguForm
            // 
            this.btnSorguForm.BackColor = System.Drawing.Color.FromArgb(15, 118, 110);
            this.btnSorguForm.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSorguForm.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnSorguForm.ForeColor = System.Drawing.Color.White;
            this.btnSorguForm.Location = new System.Drawing.Point(12, 506);
            this.btnSorguForm.Name = "btnSorguForm";
            this.btnSorguForm.Size = new System.Drawing.Size(200, 35);
            this.btnSorguForm.TabIndex = 15;
            this.btnSorguForm.Text = "Sorgu, Grafik & Analiz";
            this.btnSorguForm.UseVisualStyleBackColor = false;
            this.btnSorguForm.Click += new System.EventHandler(this.btnSorguForm_Click);
            // 
            // btnEkipYolHaritasi
            // 
            this.btnEkipYolHaritasi.BackColor = System.Drawing.Color.FromArgb(109, 40, 217);
            this.btnEkipYolHaritasi.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnEkipYolHaritasi.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnEkipYolHaritasi.ForeColor = System.Drawing.Color.White;
            this.btnEkipYolHaritasi.Location = new System.Drawing.Point(12, 546);
            this.btnEkipYolHaritasi.Name = "btnEkipYolHaritasi";
            this.btnEkipYolHaritasi.Size = new System.Drawing.Size(200, 35);
            this.btnEkipYolHaritasi.TabIndex = 16;
            this.btnEkipYolHaritasi.Text = "3 Kişilik Ekip Yol Haritası";
            this.btnEkipYolHaritasi.UseVisualStyleBackColor = false;
            this.btnEkipYolHaritasi.Click += new System.EventHandler(this.btnEkipYolHaritasi_Click);
            // 
            // pnlSagKontrol
            // 
            this.pnlSagKontrol.BackColor = System.Drawing.Color.FromArgb(241, 245, 249);
            this.pnlSagKontrol.Controls.Add(this.grpGunluk);
            this.pnlSagKontrol.Controls.Add(this.grpMisyonlar);
            this.pnlSagKontrol.Controls.Add(this.grpSeciliBina);
            this.pnlSagKontrol.Controls.Add(this.grpTur);
            this.pnlSagKontrol.Dock = System.Windows.Forms.DockStyle.Right;
            this.pnlSagKontrol.Location = new System.Drawing.Point(944, 114);
            this.pnlSagKontrol.Name = "pnlSagKontrol";
            this.pnlSagKontrol.Size = new System.Drawing.Size(336, 646);
            this.pnlSagKontrol.TabIndex = 3;
            // 
            // grpTur
            // 
            this.grpTur.Controls.Add(this.btnGuvenlikTest);
            this.grpTur.Controls.Add(this.btnOtoSim);
            this.grpTur.Controls.Add(this.btnSonrakiTur);
            this.grpTur.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.grpTur.Location = new System.Drawing.Point(10, 8);
            this.grpTur.Name = "grpTur";
            this.grpTur.Size = new System.Drawing.Size(316, 110);
            this.grpTur.TabIndex = 0;
            this.grpTur.TabStop = false;
            this.grpTur.Text = "Simülasyon ve Olay Kontrolü";
            // 
            // btnSonrakiTur
            // 
            this.btnSonrakiTur.BackColor = System.Drawing.Color.FromArgb(39, 174, 96);
            this.btnSonrakiTur.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSonrakiTur.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnSonrakiTur.ForeColor = System.Drawing.Color.White;
            this.btnSonrakiTur.Location = new System.Drawing.Point(10, 22);
            this.btnSonrakiTur.Name = "btnSonrakiTur";
            this.btnSonrakiTur.Size = new System.Drawing.Size(144, 35);
            this.btnSonrakiTur.TabIndex = 0;
            this.btnSonrakiTur.Text = "Sonraki Tur (+1)";
            this.btnSonrakiTur.UseVisualStyleBackColor = false;
            this.btnSonrakiTur.Click += new System.EventHandler(this.btnSonrakiTur_Click);
            // 
            // btnOtoSim
            // 
            this.btnOtoSim.BackColor = System.Drawing.Color.FromArgb(41, 128, 185);
            this.btnOtoSim.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnOtoSim.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnOtoSim.ForeColor = System.Drawing.Color.White;
            this.btnOtoSim.Location = new System.Drawing.Point(162, 22);
            this.btnOtoSim.Name = "btnOtoSim";
            this.btnOtoSim.Size = new System.Drawing.Size(144, 35);
            this.btnOtoSim.TabIndex = 1;
            this.btnOtoSim.Text = "Oto Sim: BAŞLAT";
            this.btnOtoSim.UseVisualStyleBackColor = false;
            this.btnOtoSim.Click += new System.EventHandler(this.btnOtoSim_Click);
            // 
            // btnGuvenlikTest
            // 
            this.btnGuvenlikTest.BackColor = System.Drawing.Color.FromArgb(192, 57, 43);
            this.btnGuvenlikTest.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnGuvenlikTest.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnGuvenlikTest.ForeColor = System.Drawing.Color.White;
            this.btnGuvenlikTest.Location = new System.Drawing.Point(10, 65);
            this.btnGuvenlikTest.Name = "btnGuvenlikTest";
            this.btnGuvenlikTest.Size = new System.Drawing.Size(296, 34);
            this.btnGuvenlikTest.TabIndex = 2;
            this.btnGuvenlikTest.Text = "Güvenlik Olayı Tetikle (Hırsızlık / Sabotaj)";
            this.btnGuvenlikTest.UseVisualStyleBackColor = false;
            this.btnGuvenlikTest.Click += new System.EventHandler(this.btnGuvenlikTest_Click);
            // 
            // grpSeciliBina
            // 
            this.grpSeciliBina.Controls.Add(this.btnYik);
            this.grpSeciliBina.Controls.Add(this.btnOzelEylem);
            this.grpSeciliBina.Controls.Add(this.btnOnar);
            this.grpSeciliBina.Controls.Add(this.btnYukselt);
            this.grpSeciliBina.Controls.Add(this.lblSeciliBilgi);
            this.grpSeciliBina.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.grpSeciliBina.Location = new System.Drawing.Point(10, 124);
            this.grpSeciliBina.Name = "grpSeciliBina";
            this.grpSeciliBina.Size = new System.Drawing.Size(316, 174);
            this.grpSeciliBina.TabIndex = 1;
            this.grpSeciliBina.TabStop = false;
            this.grpSeciliBina.Text = "Seçili Parsel / 3D Bina Denetçisi";
            // 
            // lblSeciliBilgi
            // 
            this.lblSeciliBilgi.BackColor = System.Drawing.Color.White;
            this.lblSeciliBilgi.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lblSeciliBilgi.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblSeciliBilgi.Location = new System.Drawing.Point(10, 20);
            this.lblSeciliBilgi.Name = "lblSeciliBilgi";
            this.lblSeciliBilgi.Padding = new System.Windows.Forms.Padding(5);
            this.lblSeciliBilgi.Size = new System.Drawing.Size(296, 72);
            this.lblSeciliBilgi.TabIndex = 0;
            this.lblSeciliBilgi.Text = "3D haritadan bir binaya tıklayın veya soldan yapı/yol seçip boş parsele yerleştirin.";
            // 
            // btnYukselt
            // 
            this.btnYukselt.BackColor = System.Drawing.Color.FromArgb(41, 128, 185);
            this.btnYukselt.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnYukselt.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnYukselt.ForeColor = System.Drawing.Color.White;
            this.btnYukselt.Location = new System.Drawing.Point(10, 100);
            this.btnYukselt.Name = "btnYukselt";
            this.btnYukselt.Size = new System.Drawing.Size(144, 30);
            this.btnYukselt.TabIndex = 1;
            this.btnYukselt.Text = "Kat Yükselt";
            this.btnYukselt.UseVisualStyleBackColor = false;
            this.btnYukselt.Click += new System.EventHandler(this.btnYukselt_Click);
            // 
            // btnOnar
            // 
            this.btnOnar.BackColor = System.Drawing.Color.FromArgb(39, 174, 96);
            this.btnOnar.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnOnar.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnOnar.ForeColor = System.Drawing.Color.White;
            this.btnOnar.Location = new System.Drawing.Point(162, 100);
            this.btnOnar.Name = "btnOnar";
            this.btnOnar.Size = new System.Drawing.Size(144, 30);
            this.btnOnar.TabIndex = 2;
            this.btnOnar.Text = "Onar (%100)";
            this.btnOnar.UseVisualStyleBackColor = false;
            this.btnOnar.Click += new System.EventHandler(this.btnOnar_Click);
            // 
            // btnOzelEylem
            // 
            this.btnOzelEylem.BackColor = System.Drawing.Color.FromArgb(142, 68, 173);
            this.btnOzelEylem.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnOzelEylem.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnOzelEylem.ForeColor = System.Drawing.Color.White;
            this.btnOzelEylem.Location = new System.Drawing.Point(10, 136);
            this.btnOzelEylem.Name = "btnOzelEylem";
            this.btnOzelEylem.Size = new System.Drawing.Size(182, 30);
            this.btnOzelEylem.TabIndex = 3;
            this.btnOzelEylem.Text = "Türe Özel Eylem (120)";
            this.btnOzelEylem.UseVisualStyleBackColor = false;
            this.btnOzelEylem.Click += new System.EventHandler(this.btnOzelEylem_Click);
            // 
            // btnYik
            // 
            this.btnYik.BackColor = System.Drawing.Color.FromArgb(192, 57, 43);
            this.btnYik.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnYik.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnYik.ForeColor = System.Drawing.Color.White;
            this.btnYik.Location = new System.Drawing.Point(200, 136);
            this.btnYik.Name = "btnYik";
            this.btnYik.Size = new System.Drawing.Size(106, 30);
            this.btnYik.TabIndex = 4;
            this.btnYik.Text = "Yık / Kaldır";
            this.btnYik.UseVisualStyleBackColor = false;
            this.btnYik.Click += new System.EventHandler(this.btnYik_Click);
            // 
            // grpMisyonlar
            // 
            this.grpMisyonlar.Controls.Add(this.lstMisyonlar);
            this.grpMisyonlar.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.grpMisyonlar.Location = new System.Drawing.Point(10, 304);
            this.grpMisyonlar.Name = "grpMisyonlar";
            this.grpMisyonlar.Size = new System.Drawing.Size(316, 118);
            this.grpMisyonlar.TabIndex = 2;
            this.grpMisyonlar.TabStop = false;
            this.grpMisyonlar.Text = "Görevler & Başarımlar (Üye 1)";
            // 
            // lstMisyonlar
            // 
            this.lstMisyonlar.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lstMisyonlar.Location = new System.Drawing.Point(10, 20);
            this.lstMisyonlar.Name = "lstMisyonlar";
            this.lstMisyonlar.Size = new System.Drawing.Size(296, 88);
            this.lstMisyonlar.TabIndex = 0;
            // 
            // grpGunluk
            // 
            this.grpGunluk.Controls.Add(this.lstGunluk);
            this.grpGunluk.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.grpGunluk.Location = new System.Drawing.Point(10, 428);
            this.grpGunluk.Name = "grpGunluk";
            this.grpGunluk.Size = new System.Drawing.Size(316, 206);
            this.grpGunluk.TabIndex = 3;
            this.grpGunluk.TabStop = false;
            this.grpGunluk.Text = "Canlı Şehir Olay Günlüğü";
            // 
            // lstGunluk
            // 
            this.lstGunluk.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lstGunluk.Font = new System.Drawing.Font("Consolas", 8.5F);
            this.lstGunluk.ForeColor = System.Drawing.Color.FromArgb(209, 250, 229);
            this.lstGunluk.HorizontalScrollbar = true;
            this.lstGunluk.Location = new System.Drawing.Point(10, 20);
            this.lstGunluk.Name = "lstGunluk";
            this.lstGunluk.Size = new System.Drawing.Size(296, 176);
            this.lstGunluk.TabIndex = 0;
            // 
            // pnlOrtaKapsayici
            // 
            this.pnlOrtaKapsayici.BackColor = System.Drawing.Color.FromArgb(15, 39, 46);
            this.pnlOrtaKapsayici.Controls.Add(this.pnlHarita);
            this.pnlOrtaKapsayici.Controls.Add(this.lblHaritaModBilgi);
            this.pnlOrtaKapsayici.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlOrtaKapsayici.Location = new System.Drawing.Point(224, 114);
            this.pnlOrtaKapsayici.Name = "pnlOrtaKapsayici";
            this.pnlOrtaKapsayici.Padding = new System.Windows.Forms.Padding(0);
            this.pnlOrtaKapsayici.Size = new System.Drawing.Size(720, 646);
            this.pnlOrtaKapsayici.TabIndex = 4;
            // 
            // lblHaritaModBilgi
            // 
            this.lblHaritaModBilgi.BackColor = System.Drawing.Color.FromArgb(15, 32, 42);
            this.lblHaritaModBilgi.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblHaritaModBilgi.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblHaritaModBilgi.ForeColor = System.Drawing.Color.FromArgb(165, 243, 252);
            this.lblHaritaModBilgi.Location = new System.Drawing.Point(0, 0);
            this.lblHaritaModBilgi.Name = "lblHaritaModBilgi";
            this.lblHaritaModBilgi.Padding = new System.Windows.Forms.Padding(10, 4, 0, 0);
            this.lblHaritaModBilgi.Size = new System.Drawing.Size(720, 26);
            this.lblHaritaModBilgi.TabIndex = 0;
            this.lblHaritaModBilgi.Text = "3D Kamera: Sol Tık Basılı Tutup Sürükleyerek Gezinin | Fare Tekerleği ile Yakınlaşın";
            // 
            // pnlHarita
            // 
            this.pnlHarita.BackColor = System.Drawing.Color.FromArgb(94, 194, 214);
            this.pnlHarita.Cursor = System.Windows.Forms.Cursors.Hand;
            this.pnlHarita.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlHarita.Location = new System.Drawing.Point(0, 26);
            this.pnlHarita.Name = "pnlHarita";
            this.pnlHarita.Size = new System.Drawing.Size(720, 620);
            this.pnlHarita.TabIndex = 1;
            this.pnlHarita.Paint += new System.Windows.Forms.PaintEventHandler(this.pnlHarita_Paint);
            this.pnlHarita.MouseDown += new System.Windows.Forms.MouseEventHandler(this.pnlHarita_MouseDown);
            this.pnlHarita.MouseMove += new System.Windows.Forms.MouseEventHandler(this.pnlHarita_MouseMove);
            this.pnlHarita.MouseUp += new System.Windows.Forms.MouseEventHandler(this.pnlHarita_MouseUp);
            // 
            // tmrOtoSim
            // 
            this.tmrOtoSim.Interval = 3500;
            this.tmrOtoSim.Tick += new System.EventHandler(this.tmrOtoSim_Tick);
            // 
            // tmrAnimasyon (~30 FPS; hareketler Stopwatch deltaTime ile ölçeklenir)
            // 
            this.tmrAnimasyon.Enabled = true;
            this.tmrAnimasyon.Interval = 33;
            this.tmrAnimasyon.Tick += new System.EventHandler(this.tmrAnimasyon_Tick);
            // 
            // FormAnaSehir
            // 
            this.ClientSize = new System.Drawing.Size(1280, 760);
            this.Controls.Add(this.pnlOrtaKapsayici);
            this.Controls.Add(this.pnlSagKontrol);
            this.Controls.Add(this.pnlSolInsa);
            this.Controls.Add(this.pnlKaynakCubugu);
            this.Controls.Add(this.pnlUstHud);
            this.MinimumSize = new System.Drawing.Size(1200, 720);
            this.Name = "FormAnaSehir";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "METROPOLY — 3D İzometrik Eko-Şehir ve Güvenlik Simülasyonu";
            this.Load += new System.EventHandler(this.FormAnaSehir_Load);
            this.pnlUstHud.ResumeLayout(false);
            this.pnlKaynakCubugu.ResumeLayout(false);
            this.pnlSolInsa.ResumeLayout(false);
            this.pnlSagKontrol.ResumeLayout(false);
            this.grpGunluk.ResumeLayout(false);
            this.grpMisyonlar.ResumeLayout(false);
            this.grpSeciliBina.ResumeLayout(false);
            this.grpTur.ResumeLayout(false);
            this.pnlOrtaKapsayici.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
