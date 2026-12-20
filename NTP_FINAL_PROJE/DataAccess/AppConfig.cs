using System.Text.Json;

namespace NTP_FINAL_PROJE.DataAccess;

// Baglanti dizesi ve API anahtari repoya yuklenmeyen appsettings.json'dan okunur.
public static class AppConfig
{
    private static readonly Lazy<JsonDocument> Belge = new(() =>
    {
        string yol = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(yol))
            throw new FileNotFoundException(
                "appsettings.json bulunamadı. appsettings.example.json dosyasını kopyalayıp " +
                "appsettings.json adını verin ve bağlantı dizesi ile API anahtarını doldurun.", yol);
        return JsonDocument.Parse(File.ReadAllText(yol));
    });

    public static string ConnectionString =>
        Belge.Value.RootElement.GetProperty("ConnectionStrings").GetProperty("PostgreSQL").GetString()
        ?? throw new InvalidOperationException("ConnectionStrings:PostgreSQL boş olamaz.");

    // Asistanin kullandigi servis: OpenRouter (sabit ana model + tek yedek).
    public static string OpenRouterApiKey => Ayar("OpenRouter", "ApiKey", "");
    public static string OpenRouterModel => Ayar("OpenRouter", "Model", "nvidia/nemotron-3.5-super-vl:free");
    public static string OpenRouterYedekModel => Ayar("OpenRouter", "YedekModel", "nvidia/nemotron-3.5-lightning:free");

    // Bolum veya alan yoksa ya da bossa varsayilani dondurur.
    private static string Ayar(string bolum, string alan, string varsayilan) =>
        Belge.Value.RootElement.TryGetProperty(bolum, out var b) && b.TryGetProperty(alan, out var d) &&
        d.GetString() is { Length: > 0 } deger ? deger : varsayilan;
}
