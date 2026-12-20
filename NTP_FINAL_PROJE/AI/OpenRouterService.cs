using System.Net.Http.Json;
using System.Text.Json;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.DataAccess;

namespace NTP_FINAL_PROJE.AI;

// OpenRouter API'sine HttpClient ile baglanan yapay zeka servisi.
// Sabit ana modeli kullanir. Ana model hata verirse OpenRouter ayni istek icinde yedek modele gecer;
// ikisi de yanit veremezse hata kullaniciya bildirilir.
public class OpenRouterService : KursAsistaniTabani
{
    private const string Url = "https://openrouter.ai/api/v1/chat/completions";
    private static readonly TimeSpan ZamanAsimi = TimeSpan.FromSeconds(20);

    protected override async Task<string> Gonder(IReadOnlyList<SohbetMesaji> mesajlar, CancellationToken iptal)
    {
        string anahtar = AppConfig.OpenRouterApiKey;
        if (string.IsNullOrWhiteSpace(anahtar) || anahtar.StartsWith("BURAYA"))
            throw new IslemKuraliException(
                "OpenRouter API anahtarı tanımlı değil. openrouter.ai/keys adresinden ücretsiz bir anahtar alıp " +
                "appsettings.json içindeki OpenRouter:ApiKey alanına yazın ve uygulamayı yeniden başlatın.");

        // Sira onemlidir: once ana model, sonra yedek.
        string[] modeller = new[] { AppConfig.OpenRouterModel, AppConfig.OpenRouterYedekModel }.Distinct().ToArray();
        var icerikler = new List<object> { new { role = "system", content = SistemTalimati } };
        icerikler.AddRange(mesajlar.Select(m =>
            (object)new { role = m.KullaniciMi ? "user" : "assistant", content = m.Metin }));

        using var istek = new HttpRequestMessage(HttpMethod.Post, Url);
        istek.Headers.TryAddWithoutValidation("Authorization", "Bearer " + anahtar);
        istek.Content = JsonContent.Create(new
        {
            models = modeller,
            messages = icerikler,
            temperature = 0.6,
            max_tokens = 1500,
            reasoning = new { enabled = false } // dusunme adimi kapali: daha hizli yanit
        });

        using var zamanlayici = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        zamanlayici.CancelAfter(ZamanAsimi);
        try
        {
            using var yanit = await Http.SendAsync(istek, zamanlayici.Token);
            string json = await yanit.Content.ReadAsStringAsync(zamanlayici.Token);
            if (!yanit.IsSuccessStatusCode)
                throw HataOlustur((int)yanit.StatusCode, HataMesaji(json) ?? yanit.ReasonPhrase ?? "");

            string metin = YanitMetni(json, out string? model);
            SonKullanilanModel = model ?? modeller[0];
            return metin;
        }
        catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
        {
            throw new IslemKuraliException(
                $"Model {ZamanAsimi.TotalSeconds:0} saniye içinde yanıt vermedi. Lütfen tekrar deneyin.");
        }
        catch (HttpRequestException ex)
        {
            throw new IslemKuraliException("OpenRouter'a bağlanılamadı, internet bağlantınızı kontrol edin: " + ex.Message);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException) // bozuk JSON veya beklenmeyen alan turu
        {
            throw new IslemKuraliException("OpenRouter'dan beklenmeyen bir yanıt geldi. Lütfen tekrar deneyin.");
        }
    }

    // Yanit metnini ve yaniti gercekten ureten modelin adini okur.
    private static string YanitMetni(string json, out string? model)
    {
        using var belge = JsonDocument.Parse(json);
        var kok = belge.RootElement;
        model = kok.TryGetProperty("model", out var md) ? md.GetString() : null;

        // OpenRouter, saglayici hatalarini bazen 200 koduyla ve "error" alaniyla dondurur.
        if (kok.TryGetProperty("error", out var hata) && hata.ValueKind == JsonValueKind.Object)
            throw HataOlustur(
                hata.TryGetProperty("code", out var k) && k.ValueKind == JsonValueKind.Number ? k.GetInt32() : 0,
                HataMesaji(json) ?? "");

        if (kok.TryGetProperty("choices", out var secenekler) &&
            secenekler.ValueKind == JsonValueKind.Array && secenekler.GetArrayLength() > 0 &&
            secenekler[0].TryGetProperty("message", out var mesaj) &&
            mesaj.TryGetProperty("content", out var icerik) && icerik.ValueKind == JsonValueKind.String &&
            icerik.GetString()!.Trim() is { Length: > 0 } metin)
            return metin;

        throw new IslemKuraliException("Model boş yanıt döndürdü. Lütfen tekrar deneyin.");
    }

    // HTTP kodunu kullanicinin anlayacagi bir mesaja cevirir.
    private static IslemKuraliException HataOlustur(int kod, string ayrinti) => new(kod switch
    {
        401 => "OpenRouter API anahtarı geçersiz. appsettings.json içindeki OpenRouter:ApiKey alanını kontrol edin.",
        402 => "OpenRouter hesabınızın bakiyesi yetersiz görünüyor (402).",
        404 => "Model şu an kullanılamıyor. OpenRouter:Model ayarını ve openrouter.ai/settings/privacy " +
               "sayfasında ücretsiz modellere izin verildiğini kontrol edin.",
        429 when ayrinti.Contains("per-day", StringComparison.OrdinalIgnoreCase) =>
            "Günlük ücretsiz istek hakkınız doldu. Hak her gün 03:00'te (Türkiye saati) yenilenir.",
        429 when ayrinti.Contains("per-min", StringComparison.OrdinalIgnoreCase) => "Dakikalık istek sınırına ulaşıldı. Bir dakika sonra tekrar deneyin.",
        429 or 500 or 502 or 503 or 504 => "Yapay zeka modelleri şu an yoğun. Lütfen biraz sonra tekrar deneyin.",
        _ => "Yapay zeka servisi hata verdi."
    } + $"\nAyrıntı: {kod} {ayrinti}");
}
