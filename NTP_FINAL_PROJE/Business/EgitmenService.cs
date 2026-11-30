using NTP_FINAL_PROJE.DataAccess;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.Business;

public class EgitmenService
{
    public List<Egitmen> Listele()
    {
        using var db = DbContextFactory.Create();
        return new Repository<Egitmen>(db).Listele(nameof(Egitmen.Kurslar));
    }

    public void Ekle(Egitmen egitmen)
    {
        KisiDogrulama.Dogrula(egitmen);
        using var db = DbContextFactory.Create();
        new Repository<Egitmen>(db).Ekle(egitmen);
    }

    public void Guncelle(Egitmen egitmen)
    {
        KisiDogrulama.Dogrula(egitmen);
        using var db = DbContextFactory.Create();
        new Repository<Egitmen>(db).Guncelle(egitmen);
    }

    public void Sil(int id)
    {
        using var db = DbContextFactory.Create();
        if (db.Kurslar.Any(k => k.EgitmenId == id))
            throw new IslemKuraliException(
                "Bu egitmene ait kurslar var. Once kurslari baska egitmene tasiyin veya silin.");
        var egitmen = new Repository<Egitmen>(db).Bul(id)
            ?? throw new IslemKuraliException("Silinecek egitmen bulunamadi.");
        new Repository<Egitmen>(db).Sil(egitmen);
    }
}