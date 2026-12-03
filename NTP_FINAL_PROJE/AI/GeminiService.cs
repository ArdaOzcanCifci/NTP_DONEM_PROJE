using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.DataAccess;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.AI;

// Google Gemini API'sine HttpClient ile baglanan yapay zeka servisi.
// Model yogunluk (503), kota (429) veya zaman asimi hatasi verirse sirayla yedek modelleri dener.
public class GeminiService : IAIService
{
    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };
    private static readonly TimeSpan ModelZamanAsimi = TimeSpan.FromSeconds(45);

    // Ayardaki model calismazsa denenecek, genelde daha az yogun olan hafif modeller.
    private static readonly string[] VarsayilanYedekler = { "gemini-3.5-flash-lite", "gemini-flash-lite-latest" };

    private const string SistemTalimati =
        "Sen 'Kurs Asistani' adinda, bir egitim/kurs merkezinin yonetim panelinde calisan yardimci bir " +
        "yapay zekasin. Kullanicin kurs merkezinin yoneticisidir. Turkce, kisa, net ve samimi yanit ver. " +
        "Yalnizca sana verilen katalog ve ogrenci bilgilerine dayan; katalogda olmayan bilgi uydurma, " +
        "bilmiyorsan acikca soyle. Listelerde '- ' ile madde kullan, onemli kelimeleri **kalin** yaz. " +
        "Basliklar (#) ve tablo kullanma.";

    public string? SonKullanilanModel { get; private set; }

    public async Task<string> KursOnerisiAl(Ogrenci ogrenci, List<Kayit> gecmisKayitlar, List<Kurs> katalog,
        CancellationToken iptal = default)
    {
        var gecmis = string.Join("\n", gecmisKayitlar.Select(k =>
            $"- {k.Kurs?.Ad} (Durum: {k.Durum}, Not: {(k.Not.HasValue ? k.Not.ToString() : "yok")})"));
        if (gecmis.Length == 0) gecmis = "(henuz kurs kaydi yok)";

        string prompt =
            "Asagidaki ogrenciye katalogdan en uygun 3 kursu oner. Her oneri icin kurs adini **kalin** yaz " +
            "ve 1-2 cumlelik gerekce ekle. Ogrencinin gecmis kurslarina ve ilgi alanina dikkat et; " +
            "zaten kayitli oldugu, pasif veya kontenjani dolu kurslari onerme.\n\n" +
            $"OGRENCI: {ogrenci.TamAd}, {ogrenci.Yas} yasinda, {ogrenci.Sehir}\n" +
            $"GECMIS KAYITLAR:\n{gecmis}\n\n" +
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
            Icerik("model", "Katalogu aldim, sorularinizi bekliyorum.")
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

    private static List<string> ModelSirasi()
    {
        var liste = new List<string>();
        foreach (var m in new[] { AppConfig.GeminiModel }.Concat(AppConfig.GeminiYedekModeller).Concat(VarsayilanYedekler))
            if (!string.IsNullOrWhiteSpace(m) && !liste.Contains(m)) liste.Add(m);
        return liste;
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
                SonKullanilanModel = model;
                return yanit;
            }
            catch (GeciciHataException ex)
            {
                // Yogunluk / kota / zaman asimi: bir sonraki modeli dene.
                hatalar.Add($"{model}: {ex.Message}");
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
