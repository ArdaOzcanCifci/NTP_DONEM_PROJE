using System.Text;
using System.Text.Json;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.AI;

// Yapay zeka servislerinin ortak tabani: istemleri (prompt) hazirlar, gonderme isini alt sinifa birakir.
// Cok bicimlilik: alt sinif (OpenRouterService) Gonder metodunu kendi API'sine gore ezer.
public abstract class KursAsistaniTabani : IAIService
{
    protected static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };

    protected const string SistemTalimati =
        "Sen 'Kurs Asistanı' adında, bir eğitim/kurs merkezinin yönetim panelinde çalışan yardımcı bir " +
        "yapay zekasın. Kullanıcın kurs merkezinin yöneticisidir. Türkçe karakterleri (ç, ğ, ı, ö, ş, ü) " +
        "doğru kullanarak kısa, net ve samimi yanıt ver. Yalnızca sana verilen katalog ve öğrenci " +
        "bilgilerine dayan; katalogda olmayan bilgiyi uydurma, bilmiyorsan açıkça söyle. Listelerde '- ' " +
        "ile madde kullan, önemli kelimeleri **kalın** yaz. Başlık (#) ve tablo kullanma.";

    public string? SonKullanilanModel { get; protected set; }

    // Mesajlari saglayicinin API'sine gonderir ve yanit metnini dondurur.
    protected abstract Task<string> Gonder(IReadOnlyList<SohbetMesaji> mesajlar, CancellationToken iptal);

    public async Task<string> KursOnerisiAl(Ogrenci ogrenci, List<Kayit> gecmisKayitlar, List<Kurs> katalog,
        CancellationToken iptal = default)
    {
        var gecmis = string.Join("\n", gecmisKayitlar.Select(k =>
            $"- {k.Kurs?.Ad} (Durum: {k.Durum}, Not: {(k.Not.HasValue ? k.Not.ToString() : "yok")})"));
        if (gecmis.Length == 0) gecmis = "(henüz kurs kaydı yok)";

        string prompt =
            "Aşağıdaki öğrenciye katalogdan en uygun 3 kursu öner. Her öneri için kurs adını **kalın** yaz " +
            "ve 1-2 cümlelik gerekçe ekle. Öğrencinin geçmiş kurslarına ve ilgi alanına dikkat et; " +
            "zaten kayıtlı olduğu, pasif veya kontenjanı dolu kursları önerme.\n\n" +
            $"ÖĞRENCİ: {ogrenci.TamAd}, {ogrenci.Yas} yaşında, {ogrenci.Sehir}\n" +
            $"GEÇMİŞ KAYITLAR:\n{gecmis}\n\n" +
            $"KATALOG:\n{KatalogOzeti(katalog)}";

        return await Gonder(new[] { new SohbetMesaji(true, prompt) }, iptal);
    }

    public async Task<string> AsistanYanitla(string soru, List<Kurs> katalog, IReadOnlyList<SohbetMesaji> gecmis,
        CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(soru))
            throw new IslemKuraliException("Asistana bir soru yazin.");

        // Katalog ilk mesaja eklenir, ardindan son mesajlar (baglam) ve yeni soru gonderilir.
        var mesajlar = new List<SohbetMesaji>
        {
            new SohbetMesaji(true, $"Bugunun tarihi: {DateTime.Today:dd.MM.yyyy}\nGUNCEL KURS KATALOGU:\n{KatalogOzeti(katalog)}"),
            new SohbetMesaji(false, "Kataloğu aldım, sorularınızı bekliyorum.")
        };
        mesajlar.AddRange(gecmis.TakeLast(10));
        mesajlar.Add(new SohbetMesaji(true, soru.Trim()));

        return await Gonder(mesajlar, iptal);
    }

    private static string KatalogOzeti(List<Kurs> katalog)
    {
        var sb = new StringBuilder();
        foreach (var k in katalog)
        {
            sb.AppendLine(
                $"- {k.Ad} | Kategori: {k.Kategori} | Ucret: {k.Ucret:N0} TL | " +
                $"Egitmen: {k.Egitmen?.TamAd} | Tarih: {k.BaslangicTarihi:dd.MM.yyyy}-{k.BitisTarihi:dd.MM.yyyy} | " +
                $"Kalan kontenjan: {k.KalanKontenjan}/{k.Kontenjan} | Aktif: {(k.Aktif ? "Evet" : "Hayir")} | " +
                $"Aciklama: {k.Aciklama}");
        }
        return sb.Length == 0 ? "(katalog bos)" : sb.ToString();
    }

    protected static string? HataMesaji(string json)
    {
        try
        {
            using var hata = JsonDocument.Parse(json);
            return hata.RootElement.GetProperty("error").GetProperty("message").GetString();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }
}
