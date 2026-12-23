using System;
using System.Drawing;

namespace EcoGuard.Models.Yapilar
{
    /// <summary>
    /// JSON eklenti (plugin) dosyalarından okunan tek bir özel binanın veri şeması.
    /// Kod derlemeden yeni bina eklemeyi sağlar (TheoTown benzeri veri güdümlü yapı).
    /// </summary>
    public sealed class PluginBinaTanimi
    {
        public string Id { get; set; }
        public string Ad { get; set; }
        public string KisaKod { get; set; }
        public string Kategori { get; set; }
        public int BoyutSatir { get; set; }
        public int BoyutSutun { get; set; }
        public double Maliyet { get; set; }
        public double Bakim { get; set; }
        public int EtkiYaricapi { get; set; }
        public double Enerji { get; set; }
        public double Su { get; set; }
        public double Karbon { get; set; }
        public double Gelir { get; set; }
        public int Nufus { get; set; }
        public double Mutluluk { get; set; }
        public string RenkHex { get; set; }

        public BinaKategorisi KategoriEnum()
        {
            if (string.IsNullOrEmpty(Kategori)) return BinaKategorisi.Hizmet;
            BinaKategorisi kat;
            if (Enum.TryParse<BinaKategorisi>(Kategori, true, out kat)) return kat;
            return BinaKategorisi.Hizmet;
        }

        public Color RenkGetir()
        {
            try
            {
                if (!string.IsNullOrEmpty(RenkHex))
                    return ColorTranslator.FromHtml(RenkHex);
            }
            catch { }
            return Color.FromArgb(14, 165, 233);
        }
    }

    /// <summary>
    /// JSON eklenti tanımından dinamik olarak üretilen oyun içi bina sınıfı.
    /// </summary>
    public sealed class PluginYapi : Yapi
    {
        private readonly PluginBinaTanimi tanim;
        public PluginBinaTanimi Tanim { get { return tanim; } }

        public PluginYapi(PluginBinaTanimi tanim, int satir, int sutun)
            : base(
                string.IsNullOrEmpty(tanim.Ad) ? "Özel Yapı" : tanim.Ad,
                string.IsNullOrEmpty(tanim.KisaKod) ? "MOD" : tanim.KisaKod.ToUpperInvariant(),
                tanim.KategoriEnum(),
                satir, sutun,
                tanim.Maliyet <= 0 ? 500 : tanim.Maliyet,
                tanim.Bakim < 0 ? 0 : tanim.Bakim,
                tanim.EtkiYaricapi < 1 ? 2 : tanim.EtkiYaricapi,
                tanim.RenkGetir())
        {
            this.tanim = tanim;
            BoyutSatir = Math.Max(1, Math.Min(4, tanim.BoyutSatir));
            BoyutSutun = Math.Max(1, Math.Min(4, tanim.BoyutSutun));
        }

        public override double EnerjiDengesiHesapla(HavaDurumu hava)
        {
            return tanim.Enerji * Seviye * VerimCarpani();
        }

        public override double SuDengesiHesapla(HavaDurumu hava)
        {
            return tanim.Su * Seviye * VerimCarpani();
        }

        public override double KarbonEtkisiHesapla(HavaDurumu hava)
        {
            return tanim.Karbon * Seviye * VerimCarpani();
        }

        public override double GelirHesapla()
        {
            return tanim.Gelir * Seviye * VerimCarpani();
        }

        public override int NufusKapasitesiHesapla()
        {
            return DevreDisiMi ? 0 : tanim.Nufus * Seviye;
        }

        public override double MutlulukEtkisiHesapla()
        {
            return (DevreDisiMi ? -2.0 : tanim.Mutluluk * Seviye) + SuMutlulukCezasi();
        }

        public override string OzelEylemCalistir()
        {
            Onar(15);
            return string.Format("{0}: Eklenti bina bakımı tamamlandı (+15 Dayanıklılık).", Kod);
        }
    }
}
