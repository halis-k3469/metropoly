namespace EcoGuard.Models.Tasitlar
{
    /// <summary>
    /// Şehir ulaşım ve güvenlik taşıtlarının üst sınıfı.
    /// (Müfredat: Tasitlar Polimorfizm örneği — virtual/override + alt sınıfa özel metotlar)
    /// Üye 2 sorumluluk alanı.
    /// </summary>
    public class SehirTasiti
    {
        public string Marka { get; set; }
        public string TurAdi { get; protected set; }
        public double AlimMaliyeti { get; protected set; }
        public double KarbonAzaltimi { get; protected set; }
        public double MutlulukKatkisi { get; protected set; }
        public int GuvenlikKatkisi { get; protected set; }

        public SehirTasiti(string marka, string turAdi, double alimMaliyeti,
            double karbonAzaltimi, double mutlulukKatkisi, int guvenlikKatkisi)
        {
            this.Marka = marka;
            this.TurAdi = turAdi;
            this.AlimMaliyeti = alimMaliyeti;
            this.KarbonAzaltimi = karbonAzaltimi;
            this.MutlulukKatkisi = mutlulukKatkisi;
            this.GuvenlikKatkisi = guvenlikKatkisi;
        }

        // Polimorfik metot (virtual)
        public virtual string HareketEt()
        {
            return Marka + " şehir hatlarında standart sürüş yapıyor.";
        }

        // Ortak (virtual olmayan) metot
        public string Dur()
        {
            return Marka + " merkez istasyonda durdu.";
        }
    }

    public class ElektrikliOtobus : SehirTasiti
    {
        public ElektrikliOtobus(string marka)
            : base(marka, "Elektrikli Otobüs", 450, 6.0, 3.5, 0)
        {
        }

        public override string HareketEt()
        {
            return Marka + " sessiz ve sıfır emisyonla ana bulvarda yolcu taşıyor.";
        }

        public string HizliSarjEt()
        {
            return Marka + " güneş enerjili hızlı şarj istasyonunda %100 doldu!";
        }
    }

    public class BisikletPaylasim : SehirTasiti
    {
        public BisikletPaylasim(string marka)
            : base(marka, "Bisiklet Paylaşım Filosu", 250, 4.5, 4.0, 0)
        {
        }

        public override string HareketEt()
        {
            return Marka + " yeşil bisiklet yollarında vatandaşlara sağlıklı ulaşım sunuyor.";
        }

        public string IstasyonGenislet()
        {
            return Marka + " park çevresine 10 yeni bisiklet kilidi ekledi!";
        }
    }

    public class HidrojenTramvay : SehirTasiti
    {
        public HidrojenTramvay(string marka)
            : base(marka, "Hidrojen Tramvay", 900, 12.0, 6.0, 0)
        {
        }

        public override string HareketEt()
        {
            return Marka + " raylı hatta yalnızca su buharı salarak hızlı taşımacılık yapıyor.";
        }

        public string HatOptimizeEt()
        {
            return Marka + " sinyalizasyon optimizasyonu ile sefer süresini %20 kısalttı!";
        }
    }

    public class OtonomGuvenlikDronu : SehirTasiti
    {
        public OtonomGuvenlikDronu(string marka)
            : base(marka, "Otonom Güvenlik Dronu", 650, 2.0, 2.5, 14)
        {
        }

        public override string HareketEt()
        {
            return Marka + " sıfır emisyonla şehir semalarında güvenlik devriyesi uçuyor.";
        }

        public string TermalTaramaBaslat()
        {
            return Marka + " kritik enerji ve su tesislerinde termal güvenlik taramasını tamamladı!";
        }
    }
}
