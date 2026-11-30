using NTP_FINAL_PROJE.DataAccess;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.Business;

public class OgrenciService
{
    public List<Ogrenci> Listele()
    {
        using var db = DbContextFactory.Create();
        return new Repository<Ogrenci>(db).Listele(nameof(Ogrenci.Kayitlar));
    }

    public void Ekle(Ogrenci ogrenci)
    {
        Dogrula(ogrenci);
        using var db = DbContextFactory.Create();
        new Repository<Ogrenci>(db).Ekle(ogrenci);
    }

    public void Guncelle(Ogrenci ogrenci)
    {
        Dogrula(ogrenci);
        using var db = DbContextFactory.Create();
        new Repository<Ogrenci>(db).Guncelle(ogrenci);
    }

    public void Sil(int id)
    {
        using var db = DbContextFactory.Create();
        if (db.Kayitlar.Any(k => k.OgrenciId == id))
            throw new IslemKuraliException(
                "Bu ogrencinin kurs kayitlari var. Once kayitlari silin.");
        var ogrenci = new Repository<Ogrenci>(db).Bul(id)
            ?? throw new IslemKuraliException("Silinecek ogrenci bulunamadi.");
        new Repository<Ogrenci>(db).Sil(ogrenci);
    }

    private static void Dogrula(Ogrenci ogrenci)
    {
        KisiDogrulama.Dogrula(ogrenci);
        if (ogrenci.DogumTarihi.Date >= DateTime.Today)
            throw new IslemKuraliException("Dogum tarihi bugunden once olmalidir.");
    }
}