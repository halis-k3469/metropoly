namespace EcoGuard.Structs
{
    /// <summary>
    /// Kapsüllü Şehir Hazine Hesabı struct yapısı.
    /// (Müfredat: BankaHesabi struct örneği - private bakiye, ParaYatir, ParaCek, GetBakiye)
    /// Üye 3 sorumluluk alanı.
    /// </summary>
    public struct HazineHesabi
    {
        private double bakiye;
        private double toplamGelir;
        private double toplamGider;

        public HazineHesabi(double baslangicBakiyesi)
        {
            bakiye = baslangicBakiyesi >= 0 ? baslangicBakiyesi : 0;
            toplamGelir = bakiye;
            toplamGider = 0;
        }

        public bool ParaYatir(double miktar)
        {
            if (miktar <= 0)
            {
                return false;
            }

            bakiye += miktar;
            toplamGelir += miktar;
            return true;
        }

        public bool ParaCek(double miktar)
        {
            if (miktar <= 0 || miktar > bakiye)
            {
                return false;
            }

            bakiye -= miktar;
            toplamGider += miktar;
            return true;
        }

        /// <summary>
        /// Zorunlu gider veya hırsızlık olayında bakiyeyi sıfırın altına düşürmeden eksiltir.
        /// </summary>
        public double ZorunluKesintiUygula(double miktar)
        {
            if (miktar <= 0) return 0;
            double kesilen = miktar > bakiye ? bakiye : miktar;
            bakiye -= kesilen;
            toplamGider += kesilen;
            return kesilen;
        }

        public double GetBakiye()
        {
            return bakiye;
        }

        public double GetToplamGelir()
        {
            return toplamGelir;
        }

        public double GetToplamGider()
        {
            return toplamGider;
        }
    }
}
