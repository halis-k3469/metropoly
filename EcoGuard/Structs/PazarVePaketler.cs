namespace EcoGuard.Structs
{
    /// <summary>
    /// Eko-Pazar ürünlerini temsil eden struct (Müfredat: MarketKasa Urun[] örneği).
    /// Üye 3 sorumluluk alanı.
    /// </summary>
    public struct EkoPazarUrunu
    {
        public string Kod;
        public string Ad;
        public double Fiyat;
        public string EtkiAciklamasi;

        public EkoPazarUrunu(string kod, string ad, double fiyat, string etkiAciklamasi)
        {
            Kod = kod;
            Ad = ad;
            Fiyat = fiyat;
            EtkiAciklamasi = etkiAciklamasi;
        }

        public string BilgiSatiri(int sira)
        {
            return string.Format("{0}. [{1}] {2} — {3:F0} EcoTL ({4})", sira, Kod, Ad, Fiyat, EtkiAciklamasi);
        }
    }

    /// <summary>
    /// Sanal ödeme simülatöründe sunulan oyun içi bütçe paketleri (struct).
    /// Üye 3 sorumluluk alanı.
    /// </summary>
    public struct ButcePaketi
    {
        public string PaketKodu;
        public string PaketAdi;
        public double OyunBakiyesiEcoTL;
        public double SanalFiyatTL;
        public string Aciklama;

        public ButcePaketi(string paketKodu, string paketAdi, double oyunBakiyesiEcoTL, double sanalFiyatTL, string aciklama)
        {
            PaketKodu = paketKodu;
            PaketAdi = paketAdi;
            OyunBakiyesiEcoTL = oyunBakiyesiEcoTL;
            SanalFiyatTL = sanalFiyatTL;
            Aciklama = aciklama;
        }

        public override string ToString()
        {
            return string.Format("{0} (+{1:N0} EcoTL) — {2:F2} TL [Sanal Test]", PaketAdi, OyunBakiyesiEcoTL, SanalFiyatTL);
        }
    }
}
