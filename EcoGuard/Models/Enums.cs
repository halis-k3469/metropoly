namespace EcoGuard.Models
{
    // Şehirde mevsime bağlı olarak değişebilen hava durumu tipleri
    public enum HavaDurumu
    {
        Gunesli,
        Ruzgarli,
        Yagmurlu,
        Sisli,
        Firtinali,
        Karli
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

    // Yol hücresi trafik akış yönü (çift yönlü veya tek yönlü)
    public enum YolYonu
    {
        CiftYonlu = 0,
        Kuzey = 1,   // dr = -1, dc = 0
        Guney = 2,   // dr = +1, dc = 0
        Dogu = 3,    // dr = 0, dc = +1
        Bati = 4     // dr = 0, dc = -1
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
