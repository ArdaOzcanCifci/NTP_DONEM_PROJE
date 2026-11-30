using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.DataAccess;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.AI;

// Google Gemini API'sine HttpClient ile baglanan yapay zeka servisi.
public class GeminiService : IAIService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(60) };

    public async Task<string> KursOnerisiAl(Ogrenci ogrenci, List<Kayit> gecmisKayitlar, List<Kurs> katalog)
    {
        var gecmis = string.Join("\n", gecmisKayitlar.Select(k =>
            $"- {k.Kurs?.Ad} (Durum: {k.Durum}, Not: {(k.Not.HasValue ? k.Not.ToString() : "yok")})"));
        if (gecmis.Length == 0) gecmis = "(henuz kurs kaydi yok)";

        string prompt =
            "Bir egitim/kurs merkezinde danismanlik yapiyorsun. Asagidaki ogrenciye katalogdan " +
            "en uygun 3 kursu oner. Her oneri icin kurs adini ve 1-2 cumlelik gerekceyi yaz. " +
            "Ogrencinin gecmis kurslarina ve ilgi alanina dikkat et, kontenjani dolu kurslari onerme. " +
            "Turkce, kisa ve net yanitla.\n\n" +
            $"OGRENCI: {ogrenci.TamAd}, {ogrenci.Yas} yasinda, {ogrenci.Sehir}\n" +
            $"GECMIS KAYITLAR:\n{gecmis}\n\n" +
            $"KATALOG:\n{KatalogOzeti(katalog)}";

        return await Gonder(prompt);
    }

    public async Task<string> AsistanYanitla(string soru, List<Kurs> katalog)
    {
        if (string.IsNullOrWhiteSpace(soru))
            throw new IslemKuraliException("Asistana bir soru yazin.");

        string prompt =
            "Bir egitim/kurs merkezinin asistanisin. Asagidaki kurs kataloguna gore kullanicinin " +
            "sorularini Turkce, kisa ve dogru yanitla. Katalogda olmayan bilgi uydurma.\n\n" +
            $"KATALOG:\n{KatalogOzeti(katalog)}\n\n" +
            $"SORU: {soru}";

        return await Gonder(prompt);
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
        return sb.ToString();
    }

    private static async Task<string> Gonder(string prompt)
    {
        string anahtar = AppConfig.GeminiApiKey;
        if (string.IsNullOrWhiteSpace(anahtar) || anahtar.StartsWith("BURAYA"))
            throw new IslemKuraliException(
                "Gemini API anahtari tanimli degil. appsettings.json icindeki Gemini:ApiKey alanina " +
                "aistudio.google.com adresinden aldiginiz anahtari yazin.");

        string url =
            $"https://generativelanguage.googleapis.com/v1beta/models/{AppConfig.GeminiModel}:generateContent";

        var govde = new { contents = new[] { new { parts = new[] { new { text = prompt } } } } };

        using var istek = new HttpRequestMessage(HttpMethod.Post, url);
        istek.Headers.Add("x-goog-api-key", anahtar);
        istek.Content = JsonContent.Create(govde);

        using var yanit = await Http.SendAsync(istek);
        string json = await yanit.Content.ReadAsStringAsync();

        if (!yanit.IsSuccessStatusCode)
        {
            string mesaj;
            try
            {
                using var hata = JsonDocument.Parse(json);
                mesaj = hata.RootElement.GetProperty("error").GetProperty("message").GetString()
                        ?? yanit.ReasonPhrase ?? "Bilinmeyen hata";
            }
            catch (JsonException)
            {
                mesaj = yanit.ReasonPhrase ?? "Bilinmeyen hata";
            }
            throw new IslemKuraliException($"Gemini API hatasi ({(int)yanit.StatusCode}): {mesaj}");
        }

        using var belge = JsonDocument.Parse(json);
        var adaylar = belge.RootElement.GetProperty("candidates");
        if (adaylar.GetArrayLength() == 0)
            throw new IslemKuraliException("Gemini bos yanit dondurdu, tekrar deneyin.");

        return adaylar[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString()
               ?? string.Empty;
    }
}