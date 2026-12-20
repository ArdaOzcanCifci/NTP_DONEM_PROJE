# Eğitim / Kurs Yönetim Sistemi

Nesne Tabanlı Programlama (2. sınıf) dönem projesi. Bir eğitim/kurs merkezinin
kurs, eğitmen, öğrenci ve kayıt işlemlerini yöneten; yapay zeka (OpenRouter) destekli
kurs önerisi ve asistan özelliği bulunan masaüstü uygulaması.

**Proje raporu:** [KursPro_Proje_Raporu.pdf](rapor/KursPro_Proje_Raporu.pdf)

## Teknolojiler

| Katman | Teknoloji |
|---|---|
| Dil / Platform | C#, .NET 10, Windows Forms |
| Arayüz | DevExpress 26.1 (GridControl, XtraEditors, AccordionControl, NavigationFrame, WXI skin) |
| Veritabanı | PostgreSQL + Entity Framework Core (Npgsql) |
| Yapay Zeka | OpenRouter API (`HttpClient` ile, ana model: `nvidia/nemotron-3.5-super-vl:free`, yedek: `nvidia/nemotron-3.5-lightning:free`) |
| Geliştirme Ortamı | Visual Studio 2026 |

## Özellikler

- **Kurslar / Eğitmenler / Öğrenciler / Kayıtlar** için ekle–listele–güncelle–sil (CRUD)
- Kontenjan kontrolü, mükerrer kayıt engeli, ilişkili kayıt varken silme koruması
- Girdi doğrulama ve anlamlı Türkçe hata/uyarı mesajları
- **Özet paneli**: istatistik kartları, kategori bazlı doluluk/satış özeti ve aktif eğitimler listesi
- **Kurs takibi**: doluluk oranı ilerleme çubuğu, Aktif / Dolu / Pasif durum rozetleri
- **AI Asistan**: sohbet balonlu arayüz; seçilen öğrencinin geçmişine göre kurs önerisi,
  katalog hakkında serbest soru-cevap, sohbet geçmişini hatırlayan takip soruları ve hızlı soru butonları
- Sabit ana model, hata verirse aynı istekte tek yedek modele geçiş; ikisi de yanıt veremezse yoğunluk, günlük kota veya 20 sn zaman aşımında anlaşılır Türkçe hata mesajı
- Sol menülü (AccordionControl) modern arayüz, grid üzerinde yerleşik arama (DevExpress Find Panel)

## Setup ile Kurulum

`KursProSetup.exe` .NET dahil her şeyi içerir; bilgisayarda yalnızca **PostgreSQL** kurulu olmalıdır.
Sihirbaz PostgreSQL bağlantı bilgilerini ve isteğe bağlı OpenRouter anahtarını sorar. Veritabanı, tablolar ve
örnek veriler ilk açılışta otomatik oluşturulur; tablolar zaten varsa verilere dokunulmaz.
Adımların ekran görüntüleri `kurulum/ekran/` klasöründedir.

Setup dosyasını yeniden üretmek için [Inno Setup 7](https://jrsoftware.org/isdl.php) kurup çalıştırın
(çıktı: `kurulum/cikti/KursProSetup.exe`):

```powershell
powershell -ExecutionPolicy Bypass -File kurulum/derle.ps1
```

## Kaynak Koddan Çalıştırma

1. **PostgreSQL**: `kurs_yonetim` veritabanı ilk açılışta otomatik oluşturulur. Elle kurmak isterseniz:

   ```sql
   CREATE DATABASE kurs_yonetim;
   ```

   ```bash
   psql -U postgres -d kurs_yonetim -f database/kurs_yonetim.sql
   ```

   > **Dikkat:** Bu script mevcut tabloları silip örnek verilerle yeniden oluşturur. Kullanımdaki bir
   > veritabanında çalıştırırsanız tüm kayıtlar silinir.

2. **Ayarlar**: `NTP_FINAL_PROJE/appsettings.example.json` dosyasını
   `appsettings.json` olarak kopyalayın ve doldurun:
   - `ConnectionStrings:PostgreSQL` → kendi PostgreSQL parolanız
   - `OpenRouter:ApiKey` → [openrouter.ai/keys](https://openrouter.ai/keys) adresinden alınan ücretsiz API anahtarı
     (ücretsiz modellerde sınır: dakikada 20, günde 50 istek)
   - `OpenRouter:Model` (isteğe bağlı) → kullanılacak ana model
   - `OpenRouter:YedekModel` (isteğe bağlı) → ana model hata verirse geçilecek model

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
UI/          → DevExpress formları, sayfalar, Tema (renk/ikon) ve sohbet bileşenleri (sunum)
Business/    → İş kuralları ve doğrulama (KursService, KayitService, ...)
DataAccess/  → EF Core DbContext + generic Repository (veri erişimi)
Models/      → Varlık sınıfları (Kisi, Egitmen, Ogrenci, Kurs, Kayit)
AI/          → IAIService + KursAsistaniTabani (soyut) → OpenRouterService
```

### Kullanılan OOP Kavramları

- **Kalıtım + çok biçimlilik**: soyut `Kisi` sınıfından `Egitmen` ve `Ogrenci` türer; `RolBilgisi()` her alt sınıfta farklı davranır. Soyut `KursAsistaniTabani` istemleri hazırlar; `OpenRouterService` `Gonder` metodunu OpenRouter API'sine göre ezer.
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
gereği beyan). Uygulamanın AI Asistan sayfası, kurs kataloğunu ve öğrenci
geçmişini bağlam olarak OpenRouter API'sine göndererek öneri/yanıt üretir.