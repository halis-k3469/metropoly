using EcoGuard.Models;

namespace EcoGuard.Models.Interfaces
{
    /// <summary>
    /// Seviye yükseltilebilen ve onarılabilen yapılar için sözleşme (Soyutlama / Interface).
    /// </summary>
    public interface IYukseltilebilir
    {
        int Seviye { get; }
        double YukseltmeMaliyetiHesapla();
        bool SeviyeAtla();
        void Onar(int miktar);
    }

    /// <summary>
    /// Çevresel karbon, enerji ve etki alanı hesaplayan yapılar için sözleşme.
    /// </summary>
    public interface ICevreEtkili
    {
        double KarbonEtkisiHesapla(HavaDurumu hava);
        double EnerjiDengesiHesapla(HavaDurumu hava);
        double EtkiAlaniHesapla();
    }

    /// <summary>
    /// Hırsızlık ve sabotaj/terör tehditlerine karşı koruma sağlayan güvenlik kurumları arayüzü.
    /// (Üye 1 - Güvenlik Modülü)
    /// </summary>
    public interface IGuvenlikSaglayici
    {
        int GuvenlikGucu { get; }
        int KorumaYaricapi { get; }
        bool YuksekAlarmAktif { get; }
        double EngellemeOraniHesapla();
    }
}
