namespace EcoGuard.Models
{
    /// <summary>
    /// Uygulama genelinde kullanılan sabit (const) değerleri barındırır.
    /// </summary>
    public static class Sabitler
    {
        public const double PI = 3.14159;
        public const int HARITA_SATIR = 56;
        public const int HARITA_SUTUN = 56;
        public const int MAKS_SEVIYE = 3;
        public const int MAKS_DAYANIKLILIK = 100;
        public const int GECMIS_UZUNLUGU = 12;

        // Harf notu eşik değerleri
        public const double NOT_A_SINIRI = 85.0;
        public const double NOT_B_SINIRI = 70.0;
        public const double NOT_C_SINIRI = 50.0;

        // Eko-Pazar yeşil teşvik indirim oranı (%10)
        public const double YESIL_SEHIR_INDIRIM_ORANI = 0.10;

        // Yol döşeme maliyetleri (Oyuncu seçimine göre Tek Şeritli veya Çift Şeritli Bulvar)
        public const double TEK_SERIT_YOL_MALIYETI = 80.0;
        public const double CIFT_SERIT_YOL_MALIYETI = 160.0;
    }
}
