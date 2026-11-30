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
                "appsettings.json bulunamadi. appsettings.example.json dosyasini kopyalayip " +
                "appsettings.json adini verin ve baglanti dizesi ile API anahtarini doldurun.", yol);
        return JsonDocument.Parse(File.ReadAllText(yol));
    });

    public static string ConnectionString =>
        Belge.Value.RootElement.GetProperty("ConnectionStrings").GetProperty("PostgreSQL").GetString()
        ?? throw new InvalidOperationException("ConnectionStrings:PostgreSQL bos olamaz.");

    public static string GeminiApiKey =>
        Belge.Value.RootElement.GetProperty("Gemini").GetProperty("ApiKey").GetString() ?? string.Empty;

    public static string GeminiModel =>
        Belge.Value.RootElement.GetProperty("Gemini").TryGetProperty("Model", out var m)
            ? m.GetString() ?? "gemini-2.5-flash"
            : "gemini-2.5-flash";
}