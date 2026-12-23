using System;
using System.Windows.Forms;
using EcoGuard.Engine;
using EcoGuard.Models;

namespace EcoGuard.Forms
{
    /// <summary>
    /// Belediye Başkanı giriş ve doğrulama formu.
    /// (Müfredat: Kullanıcı adı >= 5 karakter, şifrede Char.IsDigit ve Char.IsUpper doğrulaması)
    /// Üye 3 sorumluluk alanı.
    /// </summary>
    public partial class FormGiris : Form
    {
        public FormGiris()
        {
            InitializeComponent();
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

            FormAnaSehir anaForm = new FormAnaSehir(motor);
            this.Hide();
            anaForm.FormClosed += new FormClosedEventHandler(AnaForm_FormClosed);
            anaForm.Show();
        }

        private void AnaForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            this.Show();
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
