namespace EcoGuard.Models
{
    // Şehirde her tur değişebilen hava durumu tipleri
    public enum HavaDurumu
    {
        Gunesli,
        Ruzgarli,
        Yagmurlu,
        Sisli,
        Firtinali
    }

    // Dört mevsim döngüsü
    public enum Mevsim
    {
        Ilkbahar,
        Yaz,
        Sonbahar,
        Kis
    }

    // Harita karelerine yerleştirilebilen gerçek bina kategorileri
    public enum BinaKategorisi
    {
        Konut,
        Hizmet,
        YesilAlan,
        Sanayi,
        Guvenlik
    }

    // Parsel zemin durumu: Doğal yeşil alan, Tek Şeritli Yol, Çift Şeritli Bulvar veya Yıkılmış Bina Toprağı
    public enum AraziTipi
    {
        DogalYesilAlan,
        TekSeritliYol,
        CiftSeritliYol,
        YikilmisBinaTopragi
    }

    // Oyun zorluk derecesi
    public enum OyunZorlugu
    {
        Kolay,
        Normal,
        Zor
    }

    // Şehir sürdürülebilirlik karnesi
    public enum SehirNotu
    {
        A,
        B,
        C,
        F
    }

    // Gece / Gündüz döngüsü
    public enum GunZamani
    {
        Gunduz,
        Aksam,
        Gece
    }
}
