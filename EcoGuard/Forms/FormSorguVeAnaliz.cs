using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;
using EcoGuard.Engine;
using EcoGuard.Models;
using EcoGuard.Models.Olaylar;
using EcoGuard.Models.Yapilar;
using EcoGuard.Structs;

namespace EcoGuard.Forms
{
    /// <summary>
    /// Dinamik bina sorgulama, GDI+ trend grafikleri, rekürsif analiz,
    /// vatandaş mesajı String analizi ve 3 kişilik ekip yol haritası merkezi.
    /// Üye 3 & Üye 2 sorumluluk alanı.
    /// </summary>
    public partial class FormSorguVeAnaliz : Form
    {
        private SehirMotoru motor;

        public FormSorguVeAnaliz(SehirMotoru motor, int baslangicSekmesi)
        {
            InitializeComponent();
            this.motor = motor;
            if (baslangicSekmesi >= 0 && baslangicSekmesi < tabAnaliz.TabCount)
            {
                tabAnaliz.SelectedIndex = baslangicSekmesi;
            }
        }

        private void FormSorguVeAnaliz_Load(object sender, EventArgs e)
        {
            cmbKategoriFiltre.Items.Add("Tümü");
            foreach (string kat in Enum.GetNames(typeof(BinaKategorisi)))
            {
                cmbKategoriFiltre.Items.Add(kat);
            }
            cmbKategoriFiltre.SelectedIndex = 0;

            cmbSeviyeFiltre.Items.Add("Tüm Seviyeler");
            cmbSeviyeFiltre.Items.Add("Seviye 1");
            cmbSeviyeFiltre.Items.Add("Seviye 2");
            cmbSeviyeFiltre.Items.Add("Seviye 3");
            cmbSeviyeFiltre.SelectedIndex = 0;

            TabloyuDoldur();
            RekursifAnaliziGuncelle();
            MetinAnaliziYap();
            GrafikIstatistikGuncelle();
            EkipYolHaritasiniYaz();
        }

        private void TabloyuDoldur()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("Kod");
            dt.Columns.Add("Yapı Adı");
            dt.Columns.Add("Kategori");
            dt.Columns.Add("Konum");
            dt.Columns.Add("Seviye");
            dt.Columns.Add("Dayanıklılık");
            dt.Columns.Add("Etki Alanı (PI*r²)");
            dt.Columns.Add("Enerji");
            dt.Columns.Add("Karbon");

            string seciliKat = cmbKategoriFiltre.SelectedItem != null ? cmbKategoriFiltre.SelectedItem.ToString() : "Tümü";
            int seciliSeviye = cmbSeviyeFiltre.SelectedIndex; // 0 = Tümü, 1..3
            string aranan = txtArama.Text.Trim().ToLower();

            List<Yapi> liste = motor.TumYapilariGetir();
            int eslesen = 0;
            foreach (Yapi y in liste)
            {
                if (seciliKat != "Tümü" && y.Kategori.ToString() != seciliKat) continue;
                if (seciliSeviye > 0 && y.Seviye != seciliSeviye) continue;
                if (!string.IsNullOrEmpty(aranan) &&
                    !y.Ad.ToLower().Contains(aranan) &&
                    !y.Kod.ToLower().Contains(aranan))
                {
                    continue;
                }

                dt.Rows.Add(
                    y.Kod,
                    y.Ad,
                    y.Kategori.ToString(),
                    string.Format("({0},{1})", y.Satir + 1, y.Sutun + 1),
                    "Sv." + y.Seviye,
                    "%" + y.Dayaniklilik,
                    string.Format("{0:F2}", y.EtkiAlaniHesapla()),
                    string.Format("{0:+0;-0;0}", y.EnerjiDengesiHesapla(motor.MevcutHava)),
                    string.Format("{0:+0.0;-0.0;0}", y.KarbonEtkisiHesapla(motor.MevcutHava)));
                eslesen++;
            }

            dgvYapilar.DataSource = dt;
            lblStaticOzet.Text = string.Format("{0}  |  Sorgu Sonucu: {1} yapı  |  Engellenen Saldırı: {2}  |  Gerçekleşen Saldırı: {3}",
                Yapi.GenelIstatistikOzeti(), eslesen, SehirOlayi.ToplamEngellenenSaldiri, SehirOlayi.ToplamGerceklesenSaldiri);
        }

        private void btnFiltrele_Click(object sender, EventArgs e)
        {
            TabloyuDoldur();
        }

        private void btnRaporKaydet_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Metin Dosyası (*.txt)|*.txt";
            sfd.FileName = "Metropoly_Rapor_Tur" + motor.Tur + ".txt";
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                motor.RaporuDosyayaYaz(sfd.FileName);
                OyunMesaj.Basari(this, "Şehir raporu başarıyla dışa aktarıldı:\r\n" + sfd.FileName, "Rapor Kaydedildi");
            }
        }

        private void GrafikIstatistikGuncelle()
        {
            double maxButce = SehirMotoru.EnYuksekBul(motor.ButceGecmisi, motor.GecmisSayisi);
            double maxMutluluk = SehirMotoru.EnYuksekBul(motor.MutlulukGecmisi, motor.GecmisSayisi);
            double maxKarbon = SehirMotoru.EnYuksekBul(motor.KarbonGecmisi, motor.GecmisSayisi);
            double maxGuvenlik = SehirMotoru.EnYuksekBul(motor.GuvenlikGecmisi, motor.GecmisSayisi);

            lblGrafikIstatistik.Text = string.Format(
                "Son {0} Turun Dizi Analizi (EnYuksekBul / FindMax):\r\n" +
                "En Yüksek Bütçe: {1:N0} EcoTL  |  En Yüksek Mutluluk: %{2:F1}  |  En Yüksek Güvenlik: %{3:F0}  |  En Yüksek Karbon: {4:F1}",
                motor.GecmisSayisi, maxButce, maxMutluluk, maxGuvenlik, maxKarbon);
            pnlGrafik.Invalidate();
        }

        private void pnlGrafik_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int w = pnlGrafik.Width;
            int h = pnlGrafik.Height;
            int sol = 50, sag = 24, ust = 40, alt = 36;
            int cizimW = w - sol - sag;
            int cizimH = h - ust - alt;

            // Izgara çizgileri
            using (Pen gridPen = new Pen(Color.FromArgb(45, 55, 72), 1))
            using (Font f = new Font("Segoe UI", 8.5F))
            using (Brush txtBrush = new SolidBrush(Color.LightGray))
            {
                for (int i = 0; i <= 4; i++)
                {
                    int y = ust + (cizimH * i / 4);
                    g.DrawLine(gridPen, sol, y, w - sag, y);
                    g.DrawString((100 - i * 25).ToString(), f, txtBrush, 14, y - 7);
                }

                // Gösterge (Legend)
                g.DrawString("Yeşil: Mutluluk (%)   |   Mavi: Güvenlik (%)   |   Kırmızı: Karbon Ayak İzi",
                    new Font("Segoe UI", 9.5F, FontStyle.Bold), Brushes.White, sol, 10);
            }

            int n = motor.GecmisSayisi;
            if (n < 2)
            {
                using (Font f = new Font("Segoe UI", 11F, FontStyle.Bold))
                {
                    g.DrawString("Grafik için en az 2 tur ilerleyiniz ('Sonraki Tur' butonuna basın).",
                        f, Brushes.LightSkyBlue, sol + 40, h / 2 - 12);
                }
                return;
            }

            SeriCiz(g, motor.MutlulukGecmisi, n, Color.FromArgb(46, 204, 113), sol, ust, cizimW, cizimH);
            SeriCiz(g, motor.GuvenlikGecmisi, n, Color.FromArgb(52, 152, 219), sol, ust, cizimW, cizimH);
            SeriCiz(g, motor.KarbonGecmisi, n, Color.FromArgb(231, 76, 60), sol, ust, cizimW, cizimH);
        }

        private void SeriCiz(Graphics g, double[] veriler, int n, Color renk, int sol, int ust, int w, int h)
        {
            PointF[] noktalar = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                float x = sol + (w * i / (float)(n - 1));
                double deger = veriler[i];
                if (deger < 0) deger = 0;
                if (deger > 100) deger = 100;
                float y = ust + h - (float)(deger / 100.0 * h);
                noktalar[i] = new PointF(x, y);
            }

            using (Pen p = new Pen(renk, 2.8f))
            using (Brush b = new SolidBrush(renk))
            {
                g.DrawLines(p, noktalar);
                for (int i = 0; i < n; i++)
                {
                    g.FillEllipse(b, noktalar[i].X - 4, noktalar[i].Y - 4, 8, 8);
                }
            }
        }

        private void btnRekursifHesapla_Click(object sender, EventArgs e)
        {
            RekursifAnaliziGuncelle();
        }

        private void RekursifAnaliziGuncelle()
        {
            int yil = (int)numProjeksiyonYil.Value;
            int yesilKoridor = motor.EnBuyukYesilKoridorBul();

            double yillikEmilim = 0;
            foreach (Yapi y in motor.TumYapilariGetir())
            {
                double k = y.KarbonEtkisiHesapla(motor.MevcutHava);
                if (k < 0) yillikEmilim += (-k);
            }
            if (yillikEmilim <= 0) yillikEmilim = 5.0;

            double projeksiyon = motor.KarbonEmilimProjeksiyonuRekursif(yil, yillikEmilim);
            BelediyeBaskani.SehirEkoEndeksi endeks = motor.EkoEndeksOlustur();

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== BELEDİYE BAŞKANI & İÇ İÇE STRUCT EKO-KARNESİ ===");
            sb.AppendLine(motor.Baskan.TamKarneOzetiGetir(endeks));
            sb.AppendLine("Şehir Harf Notu: " + motor.MevcutNot);
            sb.AppendLine();
            sb.AppendLine("=== REKÜRSİF (ÖZYİNELEMELİ) ALGORİTMA SONUÇLARI ===");
            sb.AppendLine(string.Format("1) En Büyük Bağlı Yeşil Koridor (Rekürsif DFS): {0} bitişik Şehir Parkı", yesilKoridor));
            sb.AppendLine(yesilKoridor >= 3
                ? "   -> Harika! Şehrinizde sağlıklı bir yeşil koridor ağı kurulmuş."
                : "   -> Öneri: Haritada yan yana en az 3 Şehir Parkı dikerek yeşil koridor görevini tamamlayın.");
            sb.AppendLine();
            sb.AppendLine(string.Format("2) {0} Yıllık Bileşik Karbon Emilim Projeksiyonu (Rekürsif):", yil));
            sb.AppendLine(string.Format("   Mevcut Yıllık Temiz Emilim: {0:F2} ton/yıl", yillikEmilim));
            sb.AppendLine(string.Format("   {0} Yıl Sonu Kümülatif Emilim (+%8 bileşik): {1:F2} ton CO2", yil, projeksiyon));
            sb.AppendLine();
            sb.AppendLine("=== GÜVENLİK & STATİK SAYAÇ ÖZETİ ===");
            sb.AppendLine(Yapi.GenelIstatistikOzeti());
            sb.AppendLine(string.Format("Engellenen Saldırı: {0} | Gerçekleşen Saldırı: {1}",
                SehirOlayi.ToplamEngellenenSaldiri, SehirOlayi.ToplamGerceklesenSaldiri));

            txtRekursifSonuc.Text = sb.ToString();
        }

        private void btnMetinAnaliz_Click(object sender, EventArgs e)
        {
            MetinAnaliziYap();
        }

        private void MetinAnaliziYap()
        {
            string cumle = txtVatandasMesaji.Text.Trim();
            string aranan = txtArananKelime.Text.Trim();

            if (string.IsNullOrWhiteSpace(cumle))
            {
                txtMetinSonuc.Text = "Lütfen analiz edilecek bir vatandaş mesajı giriniz.";
                return;
            }

            // Müfredat: CumleAnalizi, sesliHarfSayimi ve stringMethodsDemo örneklerinin tam entegrasyonu
            string[] kelimeler = cumle.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            char[] harfler = cumle.ToCharArray();
            Array.Reverse(harfler);
            string ters = new string(harfler);

            int sesli = 0;
            string kucuk = cumle.ToLower();
            for (int i = 0; i < kucuk.Length; i++)
            {
                if ("aeıioöuü".Contains(kucuk[i].ToString()))
                {
                    sesli++;
                }
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== VATANDAŞ GERİ BİLDİRİM METİN ANALİZİ ===");
            sb.AppendLine("Orijinal Mesaj : " + cumle);
            sb.AppendLine("Büyük Harf     : " + cumle.ToUpper());
            sb.AppendLine("Karakter Sayısı: " + cumle.Length);
            sb.AppendLine("Kelime Sayısı  : " + kelimeler.Length);
            sb.AppendLine("Sesli Harf     : " + sesli);
            sb.AppendLine("Ters Metin     : " + ters);

            if (!string.IsNullOrEmpty(aranan))
            {
                int idx = kucuk.IndexOf(aranan.ToLower());
                if (idx >= 0)
                    sb.AppendLine(string.Format("Kelime Arama   : '{0}' bulundu! (İlk İndeks: {1})", aranan, idx));
                else
                    sb.AppendLine(string.Format("Kelime Arama   : '{0}' mesajda geçmiyor.", aranan));
            }

            sb.AppendLine("\r\n=== AKILLI BELEDİYE KARAR ÖNERİSİ ===");
            if (kucuk.Contains("park") || kucuk.Contains("yeşil") || kucuk.Contains("kirlilik"))
                sb.AppendLine("• Çevre Talebi Algılandı: Haritaya yeni Şehir Parkı veya Geri Dönüşüm Merkezi ekleyin.");
            if (kucuk.Contains("polis") || kucuk.Contains("hırsız") || kucuk.Contains("güvenlik") || kucuk.Contains("saldırı"))
                sb.AppendLine("• Güvenlik Talebi Algılandı: Polis Merkezi / Askeri Komutanlık kurun ve Devriye/Yüksek Alarm başlatın.");
            if (kucuk.Contains("elektrik") || kucuk.Contains("enerji"))
                sb.AppendLine("• Enerji Talebi Algılandı: Üst çubuktan Şehir Şebekesini Güçlendirin veya evlerde Akıllı Sayaç açın.");
            if (kucuk.Contains("su"))
                sb.AppendLine("• Su Altyapısı Talebi Algılandı: Üst çubuktan Su/Elektrik Şebeke Kapasitesini artırın.");

            txtMetinSonuc.Text = sb.ToString();
        }

        private void EkipYolHaritasiniYaz()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=================================================================");
            sb.AppendLine("      METROPOLY — 3 KİŞİLİK ORTAK PROJE YOL HARİTASI (v1.0)      ");
            sb.AppendLine("=================================================================");
            sb.AppendLine();
            sb.AppendLine("[ÜYE 1 — OYUN DÜNYASI, CANLI HARİTA VE GÜVENLİK/OLAY AKSİYONU]");
            sb.AppendLine("  Dosyalar:");
            sb.AppendLine("   • Forms/FormAnaSehir.cs & FormAnaSehir.Designer.cs");
            sb.AppendLine("   • Models/Olaylar/SehirOlayi.cs (Hırsızlık, Terör/Sabotaj, Fırtına, Hibe)");
            sb.AppendLine("   • Models/Yapilar/GuvenlikYapilari.cs (PolisMerkezi, AskeriKomutanlik)");
            sb.AppendLine("   • Models/Misyon.cs (Görev & Başarım Sistemi)");
            sb.AppendLine("  Geliştirme Görevleri:");
            sb.AppendLine("   -> Harita görsellerini/efektlerini zenginleştir, yeni tehdit/afet");
            sb.AppendLine("      olayları ve yeni görevler (misyonlar) ekle.");
            sb.AppendLine();
            sb.AppendLine("[ÜYE 2 — ÇEKİRDEK OOP SINIFLARI VE SİMÜLASYON MOTORU]");
            sb.AppendLine("  Dosyalar:");
            sb.AppendLine("   • Models/Enums.cs, Models/Sabitler.cs, Models/Interfaces/IYapiArayuzleri.cs");
            sb.AppendLine("   • Models/Yapilar/Yapi.cs & EkoYapilar.cs (7 temel yapı)");
            sb.AppendLine("   • Models/Tasitlar/SehirTasiti.cs (4 polimorfik araç)");
            sb.AppendLine("   • Engine/SehirMotoru.cs (Tur dengesi, Rekürsif yeşil koridor, Rapor IO)");
            sb.AppendLine("  Geliştirme Görevleri:");
            sb.AppendLine("   -> Yeni eko binalar/araçlar ekle, oyun kaydet/yükle (JSON/TXT) geliştir,");
            sb.AppendLine("      mevsimsel enerji/su dengesini ince ayarla.");
            sb.AppendLine();
            sb.AppendLine("[ÜYE 3 — EKONOMİ, SANAL ÖDEME, GİRİŞ VE SORGU/ANALİZ MERKEZİ]");
            sb.AppendLine("  Dosyalar:");
            sb.AppendLine("   • Structs/BelediyeBaskani.cs, HazineHesabi.cs, PazarVePaketler.cs");
            sb.AppendLine("   • Engine/FaturaSistemi.cs");
            sb.AppendLine("   • Forms/FormGiris.cs, FormEkonomiVeFilo.cs, FormSanalOdeme.cs, FormSorguVeAnaliz.cs");
            sb.AppendLine("  Geliştirme Görevleri:");
            sb.AppendLine("   -> Sanal ödeme geçmişi/dekont listesi, gelişmiş filtre/grafik seçenekleri");
            sb.AppendLine("      ve vatandaş bildirim havuzu ekle.");
            sb.AppendLine();
            sb.AppendLine("ORTAK KURAL: Herkes kendi dosyalarında (kendi Git branch'inde) çalışır,");
            sb.AppendLine("her hafta dersten önce 'main' dalında birleştirilir. Proje 1. günden beri çalışır!");

            txtEkipYolHaritasi.Text = sb.ToString();
        }
    }
}
