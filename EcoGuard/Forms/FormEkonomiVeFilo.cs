using System;
using System.Text;
using System.Windows.Forms;
using EcoGuard.Engine;
using EcoGuard.Models;
using EcoGuard.Models.Tasitlar;
using EcoGuard.Structs;

namespace EcoGuard.Forms
{
    /// <summary>
    /// Hazine, Altyapı Faturaları, Eko-Pazar ve Polimorfik Ulaşım/Güvenlik Filosu yönetim formu.
    /// Üye 3 (Ekonomi/Pazar) ve Üye 2 (Filo) sorumluluk alanları.
    /// </summary>
    public partial class FormEkonomiVeFilo : Form
    {
        private SehirMotoru motor;
        private EkoPazarUrunu[] pazarUrunleri;
        private double sepetHamToplam;

        public FormEkonomiVeFilo(SehirMotoru motor)
        {
            InitializeComponent();
            this.motor = motor;
            this.sepetHamToplam = 0;
        }

        private void FormEkonomiVeFilo_Load(object sender, EventArgs e)
        {
            cmbFaturaTur.Items.Add("elektrik");
            cmbFaturaTur.Items.Add("su");
            cmbFaturaTur.SelectedIndex = 0;

            pazarUrunleri = new EkoPazarUrunu[4];
            pazarUrunleri[0] = new EkoPazarUrunu("FID-01", "Toplu Fidan Paketi", 180, "+4 Mutluluk, Karbon azaltır");
            pazarUrunleri[1] = new EkoPazarUrunu("GUN-02", "Yedek Güneş Hücresi", 260, "Enerji altyapı desteği (+3 Mutluluk)");
            pazarUrunleri[2] = new EkoPazarUrunu("FIL-03", "Biyolojik Su Filtresi", 220, "Su kalitesi & onarım (+3 Mutluluk)");
            pazarUrunleri[3] = new EkoPazarUrunu("GUV-04", "Akıllı Güvenlik Sensörü", 300, "Asayiş ve moral desteği (+5 Mutluluk)");

            for (int i = 0; i < pazarUrunleri.Length; i++)
            {
                lstPazarUrunler.Items.Add(pazarUrunleri[i].BilgiSatiri(i + 1));
            }
            if (lstPazarUrunler.Items.Count > 0) lstPazarUrunler.SelectedIndex = 0;

            cmbAracTuru.Items.Add("Elektrikli Otobüs (450 EcoTL)");
            cmbAracTuru.Items.Add("Bisiklet Paylaşım Filosu (250 EcoTL)");
            cmbAracTuru.Items.Add("Hidrojen Tramvay (900 EcoTL)");
            cmbAracTuru.Items.Add("Otonom Güvenlik Dronu (650 EcoTL)");
            cmbAracTuru.SelectedIndex = 0;

            EkranlariYenile();
        }

        private void EkranlariYenile()
        {
            lblHazineOzeti.Text = string.Format("Güncel Bütçe: {0:N0} EcoTL  |  Toplam Gelir: {1:N0}  |  Toplam Gider: {2:N0}",
                motor.Butce, motor.Hazine.GetToplamGelir(), motor.Hazine.GetToplamGider());

            lblFaturaOzeti.Text = string.Format("Elektrik Borcu: {0:N0} EcoTL  |  Su Borcu: {1:N0} EcoTL  |  Toplam Ödenen: {2:N0} EcoTL",
                motor.Faturalar.ElektrikBorcu, motor.Faturalar.SuBorcu, motor.Faturalar.ToplamOdenen);

            SepetBilgisiniGuncelle();

            lstFilo.Items.Clear();
            foreach (SehirTasiti arac in motor.Filo)
            {
                lstFilo.Items.Add(string.Format("{0} [{1}] — Karbon:-{2:F1} | Mutluluk:+{3:F1} | Güvenlik:+{4}",
                    arac.Marka, arac.TurAdi, arac.KarbonAzaltimi, arac.MutlulukKatkisi, arac.GuvenlikKatkisi));
            }
        }

        private void btnParaYatir_Click(object sender, EventArgs e)
        {
            double tutar;
            if (!double.TryParse(txtHazineTutar.Text, out tutar) || tutar <= 0)
            {
                lblEkonomiMesaj.Text = "Lütfen pozitif bir tutar giriniz.";
                return;
            }

            motor.HazineyeYatir(tutar);
            motor.GunlugeYaz(string.Format("Hazineye {0:N0} EcoTL belediye hibesi yatırıldı.", tutar));
            lblEkonomiMesaj.Text = string.Format("+{0:N0} EcoTL hazineye eklendi.", tutar);
            EkranlariYenile();
        }

        private void btnParaCek_Click(object sender, EventArgs e)
        {
            double tutar;
            if (!double.TryParse(txtHazineTutar.Text, out tutar) || tutar <= 0)
            {
                lblEkonomiMesaj.Text = "Lütfen geçerli bir tutar giriniz.";
                return;
            }

            if (motor.HazinedenCek(tutar))
            {
                motor.GunlugeYaz(string.Format("Hazineden {0:N0} EcoTL acil fon çekildi.", tutar));
                lblEkonomiMesaj.Text = string.Format("-{0:N0} EcoTL hazineden çekildi.", tutar);
            }
            else
            {
                lblEkonomiMesaj.Text = "Yetersiz bakiye! Çekim gerçekleştirilemedi.";
            }
            EkranlariYenile();
        }

        private void btnFaturaEkle_Click(object sender, EventArgs e)
        {
            double tutar;
            if (!double.TryParse(txtFaturaTutar.Text, out tutar))
            {
                lblEkonomiMesaj.Text = "Geçersiz sayı formatı!";
                return;
            }
            string sonuc = motor.Faturalar.FaturaEkle(cmbFaturaTur.SelectedItem.ToString(), tutar);
            lblEkonomiMesaj.Text = sonuc;
            EkranlariYenile();
        }

        private void btnFaturaOde_Click(object sender, EventArgs e)
        {
            double tutar;
            if (!double.TryParse(txtFaturaTutar.Text, out tutar))
            {
                lblEkonomiMesaj.Text = "Geçersiz sayı formatı!";
                return;
            }
            string sonuc = motor.Faturalar.FaturaOde(cmbFaturaTur.SelectedItem.ToString(), tutar, motor);
            lblEkonomiMesaj.Text = sonuc;
            motor.GunlugeYaz("[FATURA] " + sonuc);
            EkranlariYenile();
        }

        private void btnSepeteEkle_Click(object sender, EventArgs e)
        {
            if (lstPazarUrunler.SelectedIndex < 0) return;
            EkoPazarUrunu u = pazarUrunleri[lstPazarUrunler.SelectedIndex];
            int adet = (int)numAdet.Value;
            double araToplam = u.Fiyat * adet;
            sepetHamToplam += araToplam;

            lstSepet.Items.Add(string.Format("{0} x {1} = {2:N0} EcoTL", adet, u.Ad, araToplam));
            SepetBilgisiniGuncelle();
        }

        private void SepetBilgisiniGuncelle()
        {
            bool yesilIndirimVar = (motor.MevcutNot == SehirNotu.A || motor.MevcutNot == SehirNotu.B);
            double indirim = yesilIndirimVar ? sepetHamToplam * Sabitler.YESIL_SEHIR_INDIRIM_ORANI : 0;
            double odenecek = sepetHamToplam - indirim;

            lblSepetToplam.Text = string.Format("Ara Toplam: {0:N0} EcoTL | Yeşil Şehir İndirimi (%10, Not A/B): -{1:N0} EcoTL | Ödenecek: {2:N0} EcoTL",
                sepetHamToplam, indirim, odenecek);
        }

        private void btnPazarSatinAl_Click(object sender, EventArgs e)
        {
            if (sepetHamToplam <= 0)
            {
                MessageBox.Show("Sepetiniz boş.", "Eko-Pazar");
                return;
            }

            bool yesilIndirimVar = (motor.MevcutNot == SehirNotu.A || motor.MevcutNot == SehirNotu.B);
            double odenecek = yesilIndirimVar ? sepetHamToplam * (1.0 - Sabitler.YESIL_SEHIR_INDIRIM_ORANI) : sepetHamToplam;

            if (!motor.HazinedenCek(odenecek))
            {
                MessageBox.Show("Yetersiz şehir bütçesi!", "Eko-Pazar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            motor.MutlulukDegistir(lstSepet.Items.Count * 3.0);
            motor.GunlugeYaz(string.Format("[EKO-PAZAR] {0} kalem eko ekipman alındı (-{1:N0} EcoTL). Mutluluk arttı!",
                lstSepet.Items.Count, odenecek));

            lstSepet.Items.Clear();
            sepetHamToplam = 0;
            EkranlariYenile();
            MessageBox.Show("Eko-Pazar alışverişi şehre başarıyla uygulandı!", "Eko-Pazar");
        }

        private void btnSepetTemizle_Click(object sender, EventArgs e)
        {
            lstSepet.Items.Clear();
            sepetHamToplam = 0;
            SepetBilgisiniGuncelle();
        }

        private void btnAracEkle_Click(object sender, EventArgs e)
        {
            string marka = txtAracMarka.Text.Trim();
            if (string.IsNullOrWhiteSpace(marka)) marka = "EcoArac-" + (motor.Filo.Count + 1);

            SehirTasiti yeniArac = null;
            switch (cmbAracTuru.SelectedIndex)
            {
                case 0: yeniArac = new ElektrikliOtobus(marka); break;
                case 1: yeniArac = new BisikletPaylasim(marka); break;
                case 2: yeniArac = new HidrojenTramvay(marka); break;
                case 3: yeniArac = new OtonomGuvenlikDronu(marka); break;
            }

            string sonuc = motor.FiloAraciEkle(yeniArac);
            txtFiloCikti.AppendText(sonuc + "\r\n");
            EkranlariYenile();
        }

        private void btnPolimorfikCalistir_Click(object sender, EventArgs e)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== POLİMORFİK FİLO HAREKETİ (foreach SehirTasiti) ===");
            if (motor.Filo.Count == 0)
            {
                sb.AppendLine("Filoda henüz araç yok. Yukarıdan yeni bir araç satın alın.");
            }
            else
            {
                foreach (SehirTasiti t in motor.Filo)
                {
                    sb.AppendLine("-> " + t.HareketEt());
                }
            }
            txtFiloCikti.Text = sb.ToString();
        }

        private void btnOzelMetotCalistir_Click(object sender, EventArgs e)
        {
            if (lstFilo.SelectedIndex < 0 || lstFilo.SelectedIndex >= motor.Filo.Count)
            {
                MessageBox.Show("Lütfen listeden bir araç seçiniz.", "Filo");
                return;
            }

            SehirTasiti secili = motor.Filo[lstFilo.SelectedIndex];
            string ozelCikti = "";

            // Müfredat: Tasitlar örneğindeki gibi alt sınıfa cast edip özel metodu çağırma
            if (secili is ElektrikliOtobus)
            {
                ElektrikliOtobus otobus = (ElektrikliOtobus)secili;
                ozelCikti = otobus.HizliSarjEt();
            }
            else if (secili is BisikletPaylasim)
            {
                BisikletPaylasim bisiklet = (BisikletPaylasim)secili;
                ozelCikti = bisiklet.IstasyonGenislet();
            }
            else if (secili is HidrojenTramvay)
            {
                HidrojenTramvay tramvay = (HidrojenTramvay)secili;
                ozelCikti = tramvay.HatOptimizeEt();
            }
            else if (secili is OtonomGuvenlikDronu)
            {
                OtonomGuvenlikDronu dron = (OtonomGuvenlikDronu)secili;
                ozelCikti = dron.TermalTaramaBaslat();
            }

            txtFiloCikti.AppendText("[ÖZEL METOT / CAST] " + ozelCikti + "\r\n");
            txtFiloCikti.AppendText("   " + secili.Dur() + "\r\n");
        }
    }
}
