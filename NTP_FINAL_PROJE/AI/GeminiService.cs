using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.DataAccess;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.AI;

// Google Gemini API'sine HttpClient ile baglanan yapay zeka servisi.
// Model yogunluk (503), kota (429) veya zaman asimi hatasi verirse sirayla yedek modelleri dener;
// yogun modeller 5 dk boyunca listenin sonuna alinir.
public class GeminiService : IAIService
{
    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };
    private static readonly TimeSpan ModelZamanAsimi = TimeSpan.FromSeconds(30);

    // Gecici hata veren modeller bir sure atlanir; boylece her soruda ayni yogun model beklenmez.
    private static readonly TimeSpan BeklemeSuresi = TimeSpan.FromMinutes(5);
    private static readonly Dictionary<string, DateTime> YogunModeller = new();
    private static string? _sonCalisanModel;

    // Ayardaki model calismazsa denenecek, genelde daha az yogun olan hafif modeller.
    private static readonly string[] VarsayilanYedekler = { "gemini-3.5-flash-lite", "gemini-flash-lite-latest" };

    private const string SistemTalimati =
        "Sen 'Kurs Asistanı' adında, bir eğitim/kurs merkezinin yönetim panelinde çalışan yardımcı bir " +
        "yapay zekasın. Kullanıcın kurs merkezinin yöneticisidir. Türkçe karakterleri (ç, ğ, ı, ö, ş, ü) " +
        "doğru kullanarak kısa, net ve samimi yanıt ver. Yalnızca sana verilen katalog ve öğrenci " +
        "bilgilerine dayan; katalogda olmayan bilgiyi uydurma, bilmiyorsan açıkça söyle. Listelerde '- ' " +
        "ile madde kullan, önemli kelimeleri **kalın** yaz. Başlık (#) ve tablo kullanma.";

    public string? SonKullanilanModel { get; private set; }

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

        return await Gonder(new List<object> { Icerik("user", prompt) }, iptal);
    }

    public async Task<string> AsistanYanitla(string soru, List<Kurs> katalog, IReadOnlyList<SohbetMesaji> gecmis,
        CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(soru))
            throw new IslemKuraliException("Asistana bir soru yazin.");

        // Katalog ilk mesaja eklenir, ardindan son mesajlar (baglam) ve yeni soru gonderilir.
        var icerikler = new List<object>
        {
            Icerik("user", $"Bugunun tarihi: {DateTime.Today:dd.MM.yyyy}\nGUNCEL KURS KATALOGU:\n{KatalogOzeti(katalog)}"),
            Icerik("model", "Kataloğu aldım, sorularınızı bekliyorum.")
        };
        foreach (var m in gecmis.TakeLast(10))
            icerikler.Add(Icerik(m.KullaniciMi ? "user" : "model", m.Metin));
        icerikler.Add(Icerik("user", soru.Trim()));

        return await Gonder(icerikler, iptal);
    }

    private static object Icerik(string rol, string metin) =>
        new { role = rol, parts = new[] { new { text = metin } } };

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

    // Siralama: son calisan model, ayardaki model, yedekler. Yakin zamanda yogun olanlar sona atilir.
    private static List<string> ModelSirasi()
    {
        var liste = new List<string>();
        var adaylar = new[] { _sonCalisanModel ?? "", AppConfig.GeminiModel }
            .Concat(AppConfig.GeminiYedekModeller).Concat(VarsayilanYedekler);
        foreach (var m in adaylar)
            if (!string.IsNullOrWhiteSpace(m) && !liste.Contains(m)) liste.Add(m);

        lock (YogunModeller)
            return liste.OrderBy(m => YogunModeller.TryGetValue(m, out var t) && DateTime.Now - t < BeklemeSuresi)
                        .ToList();
    }

    private async Task<string> Gonder(List<object> icerikler, CancellationToken iptal)
    {
        string anahtar = AppConfig.GeminiApiKey;
        if (string.IsNullOrWhiteSpace(anahtar) || anahtar.StartsWith("BURAYA"))
            throw new IslemKuraliException(
                "Gemini API anahtari tanimli degil. appsettings.json icindeki Gemini:ApiKey alanina " +
                "aistudio.google.com adresinden aldiginiz anahtari yazin.");

        var govde = new
        {
            systemInstruction = new { parts = new[] { new { text = SistemTalimati } } },
            contents = icerikler,
            generationConfig = new { temperature = 0.6 }
        };

        var hatalar = new List<string>();
        foreach (string model in ModelSirasi())
        {
            iptal.ThrowIfCancellationRequested();
            try
            {
                string yanit = await ModeleGonder(model, anahtar, govde, iptal);
                SonKullanilanModel = _sonCalisanModel = model;
                lock (YogunModeller) YogunModeller.Remove(model);
                return yanit;
            }
            catch (GeciciHataException ex)
            {
                // Yogunluk / kota / zaman asimi: bir sonraki modeli dene.
                hatalar.Add($"{model}: {ex.Message}");
                lock (YogunModeller) YogunModeller[model] = DateTime.Now;
            }
        }

        throw new IslemKuraliException(
            "Yapay zeka servisi su an yanit veremiyor (tum modeller yogun). Lutfen biraz sonra tekrar deneyin.\n\n" +
            string.Join("\n", hatalar));
    }

    private static async Task<string> ModeleGonder(string model, string anahtar, object govde, CancellationToken iptal)
    {
        string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent";

        using var zamanlayici = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        zamanlayici.CancelAfter(ModelZamanAsimi);

        using var istek = new HttpRequestMessage(HttpMethod.Post, url);
        istek.Headers.Add("x-goog-api-key", anahtar);
        istek.Content = JsonContent.Create(govde);

        HttpResponseMessage yanit;
        string json;
        try
        {
            yanit = await Http.SendAsync(istek, zamanlayici.Token);
            json = await yanit.Content.ReadAsStringAsync(zamanlayici.Token);
        }
        catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
        {
            throw new GeciciHataException("zaman asimi");
        }
        catch (HttpRequestException ex)
        {
            throw new IslemKuraliException("Internet baglantisi kurulamadi: " + ex.Message);
        }

        using (yanit)
        {
            if (!yanit.IsSuccessStatusCode)
            {
                string mesaj = HataMesaji(json) ?? yanit.ReasonPhrase ?? "Bilinmeyen hata";
                int kod = (int)yanit.StatusCode;
                if (kod is 429 or 500 or 502 or 503 or 504 || yanit.StatusCode == HttpStatusCode.NotFound)
                    throw new GeciciHataException($"{kod} {mesaj}");
                throw new IslemKuraliException($"Gemini API hatasi ({kod}): {mesaj}");
            }
        }

        return YanitMetni(json);
    }

    // Yanittaki tum metin parcalarini birlestirir ("thought" parcalari atlanir).
    private static string YanitMetni(string json)
    {
        using var belge = JsonDocument.Parse(json);
        var kok = belge.RootElement;

        if (!kok.TryGetProperty("candidates", out var adaylar) || adaylar.GetArrayLength() == 0)
        {
            string neden = kok.TryGetProperty("promptFeedback", out var pf) &&
                           pf.TryGetProperty("blockReason", out var br) ? br.GetString() ?? "" : "";
            throw new IslemKuraliException(neden.Length > 0
                ? $"Istek guvenlik filtresine takildi ({neden}). Soruyu farkli ifade edin."
                : "Gemini bos yanit dondurdu, tekrar deneyin.");
        }

        var aday = adaylar[0];
        var sb = new StringBuilder();
        if (aday.TryGetProperty("content", out var icerik) && icerik.TryGetProperty("parts", out var parcalar))
        {
            foreach (var p in parcalar.EnumerateArray())
            {
                if (p.TryGetProperty("thought", out var t) && t.ValueKind == JsonValueKind.True) continue;
                if (p.TryGetProperty("text", out var metin)) sb.Append(metin.GetString());
            }
        }

        if (sb.Length == 0)
        {
            string bitis = aday.TryGetProperty("finishReason", out var fr) ? fr.GetString() ?? "" : "";
            throw new IslemKuraliException($"Gemini yanit uretemedi ({bitis}). Tekrar deneyin.");
        }
        return sb.ToString().Trim();
    }

    private static string? HataMesaji(string json)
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

    // Yeniden denenebilir (gecici) API hatalarini temsil eder; yalnizca servis icinde kullanilir.
    private class GeciciHataException(string mesaj) : Exception(mesaj);
}
