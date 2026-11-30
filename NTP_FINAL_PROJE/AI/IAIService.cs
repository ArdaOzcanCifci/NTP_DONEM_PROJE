using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.AI;

public interface IAIService
{
    Task<string> KursOnerisiAl(Ogrenci ogrenci, List<Kayit> gecmisKayitlar, List<Kurs> katalog);
    Task<string> AsistanYanitla(string soru, List<Kurs> katalog);
}