using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.AI;

// Sohbet gecmisindeki tek bir mesaj (kullanici ya da asistan).
public record SohbetMesaji(bool KullaniciMi, string Metin);

public interface IAIService
{
    // En son basarili yaniti veren modelin adi (arayuzde gosterilir).
    string? SonKullanilanModel { get; }

    Task<string> KursOnerisiAl(Ogrenci ogrenci, List<Kayit> gecmisKayitlar, List<Kurs> katalog,
        CancellationToken iptal = default);

    Task<string> AsistanYanitla(string soru, List<Kurs> katalog, IReadOnlyList<SohbetMesaji> gecmis,
        CancellationToken iptal = default);
}
