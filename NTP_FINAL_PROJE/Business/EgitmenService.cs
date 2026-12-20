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
        Dogrula(egitmen);
        using var db = DbContextFactory.Create();
        new Repository<Egitmen>(db).Ekle(egitmen);
    }

    public void Guncelle(Egitmen egitmen)
    {
        Dogrula(egitmen);
        using var db = DbContextFactory.Create();
        var depo = new Repository<Egitmen>(db);
        var mevcut = depo.Bul(egitmen.Id)
            ?? throw new IslemKuraliException("Güncellenecek eğitmen bulunamadı.");
        egitmen.KayitTarihi = mevcut.KayitTarihi; // ilk kayit tarihi korunur
        depo.Guncelle(mevcut, egitmen);
    }

    public void Sil(int id)
    {
        using var db = DbContextFactory.Create();
        if (db.Kurslar.Any(k => k.EgitmenId == id))
            throw new IslemKuraliException(
                "Bu eğitmene ait kurslar var. Önce kursları başka eğitmene taşıyın veya silin.");
        var egitmen = new Repository<Egitmen>(db).Bul(id)
            ?? throw new IslemKuraliException("Silinecek eğitmen bulunamadı.");
        new Repository<Egitmen>(db).Sil(egitmen);
    }

    private static void Dogrula(Egitmen egitmen)
    {
        KisiDogrulama.Dogrula(egitmen);
        KisiDogrulama.Uzunluk("Branş", egitmen.Brans, AlanSinirlari.Brans);
    }
}