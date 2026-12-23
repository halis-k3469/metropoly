namespace EcoGuard.Engine
{
    /// <summary>
    /// Şehir altyapı elektrik ve su faturalarını kapsülleme ve erken return ilkeleriyle yönetir.
    /// (Müfredat: EvFaturaTakipSistemi örneğinin şehir ölçeğine uyarlanmış hali)
    /// Üye 3 sorumluluk alanı.
    /// </summary>
    public class FaturaSistemi
    {
        private double elektrikBorcu;
        private double suBorcu;
        private double toplamOdenen;

        public FaturaSistemi()
        {
            elektrikBorcu = 0;
            suBorcu = 0;
            toplamOdenen = 0;
        }

        public double ElektrikBorcu { get { return elektrikBorcu; } }
        public double SuBorcu { get { return suBorcu; } }
        public double ToplamOdenen { get { return toplamOdenen; } }

        public string FaturaEkle(string tur, double tutar)
        {
            if (tutar <= 0)
            {
                return "Geçersiz fatura tutarı!";
            }

            string kucukTur = tur.Trim().ToLower();
            if (kucukTur == "elektrik")
            {
                elektrikBorcu += tutar;
                return string.Format("Elektrik faturasına {0:F0} EcoTL eklendi.", tutar);
            }
            else if (kucukTur == "su")
            {
                suBorcu += tutar;
                return string.Format("Su faturasına {0:F0} EcoTL eklendi.", tutar);
            }
            else
            {
                return "Bilinmeyen fatura türü!";
            }
        }

        public string FaturaOde(string tur, double tutar, SehirMotoru motor)
        {
            // Erken return doğrulamaları (Müfredat örneği ile birebir)
            if (tutar <= 0)
            {
                return "Geçersiz ödeme tutarı!";
            }

            if (tutar > motor.Butce)
            {
                return "Yetersiz şehir hazinesi bakiyesi!";
            }

            string kucukTur = tur.Trim().ToLower();

            if (kucukTur == "elektrik" && tutar <= elektrikBorcu)
            {
                if (!motor.HazinedenCek(tutar)) return "Hazine işlemi başarısız!";
                elektrikBorcu -= tutar;
                toplamOdenen += tutar;
                return string.Format("Elektrik faturası için {0:F0} EcoTL ödendi.", tutar);
            }
            else if (kucukTur == "su" && tutar <= suBorcu)
            {
                if (!motor.HazinedenCek(tutar)) return "Hazine işlemi başarısız!";
                suBorcu -= tutar;
                toplamOdenen += tutar;
                return string.Format("Su faturası için {0:F0} EcoTL ödendi.", tutar);
            }
            else
            {
                return "Ödeme tutarı mevcut borçtan büyük veya fatura türü geçersiz!";
            }
        }
    }
}
