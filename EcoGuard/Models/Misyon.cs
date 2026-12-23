namespace EcoGuard.Models
{
    /// <summary>
    /// Oyuncuya hedef ve ödül sunan Görev / Başarım sınıfı.
    /// Üye 1 sorumluluk alanı.
    /// </summary>
    public class Misyon
    {
        public string Kod { get; private set; }
        public string Baslik { get; private set; }
        public string Aciklama { get; private set; }
        public double OdulEcoTL { get; private set; }
        public bool Tamamlandi { get; private set; }

        public Misyon(string kod, string baslik, string aciklama, double odulEcoTL)
        {
            this.Kod = kod;
            this.Baslik = baslik;
            this.Aciklama = aciklama;
            this.OdulEcoTL = odulEcoTL;
            this.Tamamlandi = false;
        }

        public bool Tamamla()
        {
            if (Tamamlandi) return false;
            Tamamlandi = true;
            return true;
        }

        public override string ToString()
        {
            string durum = Tamamlandi ? "[TAMAM]" : "[AKTİF]";
            return string.Format("{0} {1} (+{2:F0} EcoTL)", durum, Baslik, OdulEcoTL);
        }
    }
}
