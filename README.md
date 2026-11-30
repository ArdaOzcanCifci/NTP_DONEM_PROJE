# Eğitim / Kurs Yönetim Sistemi

Nesne Tabanlı Programlama (2. sınıf) dönem projesi. Bir eğitim/kurs merkezinin
kurs, eğitmen, öğrenci ve kayıt işlemlerini yöneten; Google Gemini destekli
kurs önerisi ve asistan özelliği bulunan masaüstü uygulaması.

## Teknolojiler

| Katman | Teknoloji |
|---|---|
| Dil / Platform | C#, .NET 10, Windows Forms |
| Arayüz | DevExpress 26.1 (GridControl, XtraEditors, XtraTab) |
| Veritabanı | PostgreSQL + Entity Framework Core (Npgsql) |
| Yapay Zeka | Google Gemini API (`HttpClient` ile `gemini-2.5-flash`) |
| Geliştirme Ortamı | Visual Studio 2026 |

## Özellikler

- **Kurslar / Eğitmenler / Öğrenciler / Kayıtlar** için ekle–listele–güncelle–sil (CRUD)
- Kontenjan kontrolü, mükerrer kayıt engeli, ilişkili kayıt varken silme koruması
- Girdi doğrulama ve anlamlı Türkçe hata/uyarı mesajları
- **Özet paneli**: toplamlar, kategori bazlı dağılım ve gelir özeti
- **AI Asistan**: seçilen öğrencinin geçmişine göre Gemini'den kurs önerisi + katalog hakkında serbest soru-cevap
- Grid üzerinde yerleşik arama (DevExpress Find Panel)

## Kurulum / Çalıştırma

1. **PostgreSQL**: `kurs_yonetim` veritabanını oluşturun ve şema scriptini çalıştırın:

   ```sql
   CREATE DATABASE kurs_yonetim;
   ```

   ```bash
   psql -U postgres -d kurs_yonetim -f database/kurs_yonetim.sql
   ```

2. **Ayarlar**: `NTP_FINAL_PROJE/appsettings.example.json` dosyasını
   `appsettings.json` olarak kopyalayın ve doldurun:
   - `ConnectionStrings:PostgreSQL` → kendi PostgreSQL parolanız
   - `Gemini:ApiKey` → [aistudio.google.com](https://aistudio.google.com) adresinden alınan ücretsiz API anahtarı

   > `appsettings.json` `.gitignore` ile repo dışında tutulur; parola ve anahtar paylaşılmaz.

3. **DevExpress**: NuGet paketleri DevExpress feed'inden gelir. Paketler geri
   yüklenemezse [DevExpress 30 günlük deneme](https://www.devexpress.com/products/try/)
   kurulumunu yapın (Unified Installer NuGet feed'ini otomatik ekler).

4. **Çalıştırma**: Visual Studio'da `NTP_FINAL_PROJE.slnx` açıp F5, veya:

   ```bash
   dotnet run --project NTP_FINAL_PROJE
   ```

## Mimari (Katmanlı Yapı)

```
UI/          → DevExpress formları ve sayfaları (sunum)
Business/    → İş kuralları ve doğrulama (KursService, KayitService, ...)
DataAccess/  → EF Core DbContext + generic Repository (veri erişimi)
Models/      → Varlık sınıfları (Kisi, Egitmen, Ogrenci, Kurs, Kayit)
AI/          → IAIService + GeminiService (yapay zeka entegrasyonu)
```

### Kullanılan OOP Kavramları

- **Kalıtım + çok biçimlilik**: soyut `Kisi` sınıfından `Egitmen` ve `Ogrenci` türer; `RolBilgisi()` her alt sınıfta farklı davranır.
- **Kapsülleme**: `Kayit.Not` property'si 0–100 aralığını setter içinde doğrular; `Kurs.KalanKontenjan` hesaplanan salt-okunur özelliktir.
- **Arayüzler**: `IRepository<T>` (generic veri erişim sözleşmesi), `IAIService`, `IYenilenebilir`.
- **Generic yapılar**: `Repository<T>`, `List<T>`, `Dictionary<KursKategorisi, List<Kurs>>`.
- **İstisna yönetimi**: iş kuralı ihlallerinde özel `IslemKuraliException`; arayüz katmanında merkezi try/catch ile kullanıcıya anlamlı mesaj.

## Veritabanı Tasarımı

- `egitmenler` 1 — N `kurslar` (bir eğitmenin çok kursu olur)
- `ogrenciler` N — N `kurslar`, ara tablo `kayitlar` üzerinden
  (kayıt tarihi, durum ve not bilgisi ara tabloda tutulur; `(ogrenci_id, kurs_id)` benzersizdir)
- İlişkili kayıt varken silme `ON DELETE RESTRICT` + iş katmanı kontrolüyle engellenir.

## Yapay Zeka Kullanımı Notu

Bu proje geliştirilirken yapay zeka kod yardımından yararlanılmıştır (ders föyü
gereği beyan). Uygulamanın AI Asistan sekmesi, kurs kataloğunu ve öğrenci
geçmişini bağlam olarak Google Gemini API'sine göndererek öneri/yanıt üretir.