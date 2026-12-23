# EcoGuard — 3 Kişilik Ortak Proje Yol Haritası

## 1. Proje Bilgileri
- **Proje Adı:** EcoGuard — Sürdürülebilir Şehir ve Kritik Altyapı Güvenlik Simülasyonu
- **Teknoloji:** C# Windows Forms (.NET 8.0-windows, klasik C# 7.3 / Visual Studio Designer %100 uyumlu)
- **Çözüm Dosyası:** `EcoGuard.sln`

---

## 2. 3 Kişilik Görev ve Dosya Paylaşımı (Sıfır Çakışma Yapısı)

### Üye 1 — Oyun Dünyası, Canlı Harita & Güvenlik/Olay Aksiyonu
- `EcoGuard/Forms/FormAnaSehir.cs` ve `FormAnaSehir.Designer.cs`
- `EcoGuard/Models/Olaylar/SehirOlayi.cs` (`HirsizlikOlayi`, `TerorSabotajOlayi`, `FirtinaOlayi`, `EkoHibeOlayi`)
- `EcoGuard/Models/Yapilar/GuvenlikYapilari.cs` (`PolisMerkezi`, `AskeriKomutanlik`)
- `EcoGuard/Models/Misyon.cs`
- **Geliştirme Fikirleri:** Yeni afet/siber saldırı olayları, harita animasyonları/ses efektleri, yeni güvenlik binaları (İtfaiye/Afet Merkezi), genişletilmiş görev/başarım listesi.

### Üye 2 — Çekirdek OOP Sınıfları & Simülasyon Motoru
- `EcoGuard/Models/Enums.cs`, `Models/Sabitler.cs`, `Models/Interfaces/IYapiArayuzleri.cs`
- `EcoGuard/Models/Yapilar/Yapi.cs` ve `Models/Yapilar/EkoYapilar.cs` (7 temel bina)
- `EcoGuard/Models/Tasitlar/SehirTasiti.cs` (4 polimorfik ulaşım/güvenlik taşıtı)
- `EcoGuard/Engine/SehirMotoru.cs` (Tur motoru, rekürsif yeşil koridor & karbon projeksiyonu, rapor IO)
- **Geliştirme Fikirleri:** Oyunu dosyaya Kaydet / Yükle (JSON veya metin formatında), mevsimsel enerji/su dengeleri, komşu parsel kirlilik yayılımı.

### Üye 3 — Ekonomi, Sanal 3D Ödeme, Giriş & Sorgu/Analiz Merkezi
- `EcoGuard/Structs/BelediyeBaskani.cs`, `HazineHesabi.cs`, `PazarVePaketler.cs`
- `EcoGuard/Engine/FaturaSistemi.cs`
- `EcoGuard/Forms/FormGiris.cs` ve `.Designer.cs`
- `EcoGuard/Forms/FormEkonomiVeFilo.cs` ve `.Designer.cs`
- `EcoGuard/Forms/FormSanalOdeme.cs` ve `.Designer.cs`
- `EcoGuard/Forms/FormSorguVeAnaliz.cs` ve `.Designer.cs`
- **Geliştirme Fikirleri:** Sanal ödeme dekont geçmişi listesi, grafiklere Bütçe eğrisi veya CSV dışa aktarma, vatandaş geri bildirim havuzu.

---

## 3. GitHub Ekip Çalışma Düzeni
1. Ortak repo oluşturun ve bu iskeleti `main` dalına yükleyin.
2. Her üye kendi dalında çalışsın:
   - `git checkout -b uye1-harita-guvenlik`
   - `git checkout -b uye2-motor-oop`
   - `git checkout -b uye3-ekonomi-sorgu`
3. Herkes yalnızca kendi klasör/form dosyalarını düzenler ve kendi bilgisayarında `F5` ile anında test eder.
4. Haftada 1 kez (dersten önce) 3 dal `main` dalında birleştirilir ve haftalık ilerleme raporu sunulur.
