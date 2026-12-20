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
        "bilgilerine dayan; katalogda olmayan bilgiyi uydurma, bilmiyorsan açıkça söyle. Aktif kurs sorulursa pasif kurslardan bahsetme. Listelerde '- ' " +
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
            "zaten kayıtlı olduğu, pasif veya kontenjanı dolu kursları önerme. Yanıtı yöneticiye yaz, " +
            "öğrenciden üçüncü kişi olarak bahset.\n\n" +
            $"ÖĞRENCİ: {ogrenci.TamAd}, {ogrenci.Yas} yaşında, {ogrenci.Sehir}\n" +
            $"GEÇMİŞ KAYITLAR:\n{gecmis}\n\n" +
            $"KATALOG:\n{KatalogOzeti(katalog)}";

        return await Gonder(new[] { new SohbetMesaji(true, prompt) }, iptal);
    }

    public async Task<string> AsistanYanitla(string soru, List<Kurs> katalog, IReadOnlyList<SohbetMesaji> gecmis,
        CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(soru))
            throw new IslemKuraliException("Asistana bir soru yazın.");

        // Katalog ilk mesaja eklenir, ardindan son mesajlar (baglam) ve yeni soru gonderilir.
        var mesajlar = new List<SohbetMesaji>
        {
            new SohbetMesaji(true, $"Bugünün tarihi: {DateTime.Today:dd.MM.yyyy}\nGÜNCEL KURS KATALOĞU:\n{KatalogOzeti(katalog)}"),
            new SohbetMesaji(false, "Kataloğu aldım, sorularınızı bekliyorum.")
        };
        mesajlar.AddRange(gecmis.TakeLast(10));
        mesajlar.Add(new SohbetMesaji(true, soru.Trim()));

        return await Gonder(mesajlar, iptal);
    }

    private static string KatalogOzeti(List<Kurs> katalog)
    {
        var sb = new StringBuilder();
        bool? oncekiAktif = null;
        // Aktif ve pasif kurslar ayri basliklarda, ucuzdan pahaliya sirali verilir;
        // model ikisini karistirmasin ve "en ucuz" sorularinda siraya bakabilsin.
        foreach (var k in katalog.OrderByDescending(k => k.Aktif).ThenBy(k => k.Ucret))
        {
            if (k.Aktif != oncekiAktif)
                sb.AppendLine(k.Aktif ? "AKTİF KURSLAR (satışta, en ucuzdan en pahalıya sıralı):" : "PASİF KURSLAR (satışta değil, önerilemez, en ucuzdan en pahalıya sıralı):");
            oncekiAktif = k.Aktif;
            sb.AppendLine(
                $"- {k.Ad} | Kategori: {k.Kategori} | Ücret: {k.Ucret:N0} TL | " +
                $"Eğitmen: {k.Egitmen?.TamAd} | Başlangıç: {k.BaslangicTarihi:dd.MM.yyyy} | Bitiş: {k.BitisTarihi:dd.MM.yyyy} | " +
                $"Kontenjan: {k.Kontenjan} kişi, {k.AktifKayitSayisi} kayıtlı, " +
                (k.KalanKontenjan > 0 ? $"{k.KalanKontenjan} boş yer var" : "DOLU") + " | " +
                $"Açıklama: {k.Aciklama}");
        }
        return sb.Length == 0 ? "(katalog boş)" : sb.ToString();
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
