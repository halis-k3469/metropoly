using System;
using System.Drawing;
using System.Windows.Forms;
using EcoGuard.Engine;
using EcoGuard.Structs;

namespace EcoGuard.Forms
{
    /// <summary>
    /// Yerel, tamamen test amaçlı Sanal Ödeme Simülatörü (iyzico Sandbox tarzı).
    /// (Müfredat: struct[], String doğrulama & maskeleme, Random 6 haneli kod, HazineHesabi.ParaYatir)
    /// Üye 3 sorumluluk alanı.
    /// </summary>
    public partial class FormSanalOdeme : Form
    {
        private SehirMotoru motor;
        private ButcePaketi[] paketler;
        private string uretilenSmsKodu;
        private string maskeliKart;
        private Random rnd;

        public FormSanalOdeme(SehirMotoru motor)
        {
            InitializeComponent();
            this.motor = motor;
            this.rnd = new Random();
            this.uretilenSmsKodu = "";
            this.maskeliKart = "";
        }

        private void FormSanalOdeme_Load(object sender, EventArgs e)
        {
            paketler = new ButcePaketi[3];
            paketler[0] = new ButcePaketi("PKT-01", "Başlangıç Yeşil Hibe", 5000, 49.90, "Temel altyapı ve park yatırımları için hızlı destek.");
            paketler[1] = new ButcePaketi("PKT-02", "Şehir Kalkınma Fonu", 15000, 119.90, "Güneş/rüzgar santrali ve polis merkezleri için ideal.");
            paketler[2] = new ButcePaketi("PKT-03", "Mega Sürdürülebilirlik Fonu", 40000, 249.90, "Askeri komutanlık ve tam yeşil dönüşüm paketi.");

            for (int i = 0; i < paketler.Length; i++)
            {
                lstPaketler.Items.Add(paketler[i].ToString());
            }

            if (lstPaketler.Items.Count > 0)
            {
                lstPaketler.SelectedIndex = 0;
            }
        }

        private void lstPaketler_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lstPaketler.SelectedIndex < 0) return;
            ButcePaketi p = paketler[lstPaketler.SelectedIndex];
            lblPaketOzeti.Text = string.Format("Paket Kodu: {0}\r\nKazanılacak: +{1:N0} EcoTL\r\nSanal Tutar: {2:F2} TL (Gerçek ücret yok)\r\n{3}",
                p.PaketKodu, p.OyunBakiyesiEcoTL, p.SanalFiyatTL, p.Aciklama);
        }

        private void btnTestKartDoldur_Click(object sender, EventArgs e)
        {
            txtKartSahibi.Text = "TEST KULLANICI";
            txtKartNo.Text = "4543 6000 0000 0006";
            txtSkt.Text = "12/29";
            txtCvv.Text = "123";
            lblDurum.ForeColor = Color.FromArgb(30, 64, 175);
            lblDurum.Text = "Sandbox örnek test kartı dolduruldu.";
        }

        private bool KartBilgileriniDogrula()
        {
            string sahip = txtKartSahibi.Text.Trim();
            string kartNoTemiz = txtKartNo.Text.Trim().Replace(" ", "");
            string skt = txtSkt.Text.Trim();
            string cvv = txtCvv.Text.Trim();

            if (sahip.Length < 4)
            {
                lblDurum.ForeColor = Color.Firebrick;
                lblDurum.Text = "Hata: Kart üzerindeki isim en az 4 karakter olmalıdır.";
                return false;
            }

            if (kartNoTemiz.Length != 16)
            {
                lblDurum.ForeColor = Color.Firebrick;
                lblDurum.Text = "Hata: Test kart numarası 16 rakam olmalıdır.";
                return false;
            }

            foreach (char c in kartNoTemiz)
            {
                if (!Char.IsDigit(c))
                {
                    lblDurum.ForeColor = Color.Firebrick;
                    lblDurum.Text = "Hata: Kart numarası yalnızca rakamlardan oluşmalıdır.";
                    return false;
                }
            }

            string[] sktParca = skt.Split('/');
            if (sktParca.Length != 2 || sktParca[0].Length != 2 || sktParca[1].Length != 2)
            {
                lblDurum.ForeColor = Color.Firebrick;
                lblDurum.Text = "Hata: SKT formatı AA/YY şeklinde olmalıdır (örn: 12/29).";
                return false;
            }

            if (cvv.Length != 3 || !Char.IsDigit(cvv[0]) || !Char.IsDigit(cvv[1]) || !Char.IsDigit(cvv[2]))
            {
                lblDurum.ForeColor = Color.Firebrick;
                lblDurum.Text = "Hata: CVV 3 haneli rakam olmalıdır.";
                return false;
            }

            // Kart numarasını maskele (Substring örneği)
            maskeliKart = "**** **** **** " + kartNoTemiz.Substring(12, 4);
            return true;
        }

        private void btnOdemeyiBaslat_Click(object sender, EventArgs e)
        {
            if (lstPaketler.SelectedIndex < 0) return;
            if (!KartBilgileriniDogrula()) return;

            btnOdemeyiBaslat.Enabled = false;
            grp3DSecure.Enabled = false;
            prgIslem.Value = 0;
            lblDurum.ForeColor = Color.FromArgb(30, 64, 175);
            lblDurum.Text = "Sanal ödeme geçidine bağlanılıyor (EcoPay Sandbox)...";
            tmrOdeme.Start();
        }

        private void tmrOdeme_Tick(object sender, EventArgs e)
        {
            if (prgIslem.Value < 100)
            {
                prgIslem.Value += 10;
            }
            else
            {
                tmrOdeme.Stop();
                uretilenSmsKodu = rnd.Next(100000, 999999).ToString();
                grp3DSecure.Enabled = true;
                lblSmsBilgi.Text = string.Format("Sanal 3D Secure Bildirimi — Tek Kullanımlık Test Kodunuz: [ {0} ]", uretilenSmsKodu);
                txtSmsKodu.Text = "";
                txtSmsKodu.Focus();
                lblDurum.ForeColor = Color.DarkGreen;
                lblDurum.Text = "Lütfen yukarıdaki 6 haneli sanal doğrulama kodunu girip onaylayın.";
            }
        }

        private void btnSmsOnayla_Click(object sender, EventArgs e)
        {
            string girilen = txtSmsKodu.Text.Trim();
            if (girilen != uretilenSmsKodu)
            {
                lblDurum.ForeColor = Color.Firebrick;
                lblDurum.Text = "Doğrulama kodu eşleşmedi! Lütfen ekrandaki 6 haneli test kodunu girin.";
                return;
            }

            ButcePaketi secilen = paketler[lstPaketler.SelectedIndex];
            string dekontNo = "ECOPAY-" + rnd.Next(10000, 99999).ToString();

            motor.HazineyeYatir(secilen.OyunBakiyesiEcoTL);
            motor.GunlugeYaz(string.Format("[SANAL ÖDEME ONAYLANDI] {0} (+{1:N0} EcoTL) | Kart: {2} | Dekont: {3}",
                secilen.PaketAdi, secilen.OyunBakiyesiEcoTL, maskeliKart, dekontNo));

            MessageBox.Show(
                string.Format("Sanal Test Ödemesi Onaylandı!\r\n\r\nDekont No: {0}\r\nKart: {1}\r\nPaket: {2}\r\nEklenen Oyun Bakiyesi: +{3:N0} EcoTL\r\nYeni Şehir Bütçesi: {4:N0} EcoTL",
                    dekontNo, maskeliKart, secilen.PaketAdi, secilen.OyunBakiyesiEcoTL, motor.Butce),
                "EcoPay Sandbox — Onay Dekontu",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
