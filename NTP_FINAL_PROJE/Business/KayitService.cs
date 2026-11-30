using NTP_FINAL_PROJE.DataAccess;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.Business;

public class KayitService
{
    public List<Kayit> Listele()
    {
        using var db = DbContextFactory.Create();
        return new Repository<Kayit>(db).Listele(nameof(Kayit.Ogrenci), nameof(Kayit.Kurs));
    }

    public void Ekle(int ogrenciId, int kursId)
    {
        using var db = DbContextFactory.Create();
        var ogrenci = db.Ogrenciler.Find(ogrenciId)
            ?? throw new IslemKuraliException("Ogrenci secin.");
        var kurs = db.Kurslar.Find(kursId)
            ?? throw new IslemKuraliException("Kurs secin.");

        if (!kurs.Aktif)
            throw new IslemKuraliException($"'{kurs.Ad}' kursu aktif degil, yeni kayit alinamaz.");
        if (db.Kayitlar.Any(k => k.OgrenciId == ogrenciId && k.KursId == kursId))
            throw new IslemKuraliException(
                $"{ogrenci.TamAd} bu kursa zaten kayitli. Mevcut kaydi guncelleyin.");

        int aktifKayit = db.Kayitlar.Count(k => k.KursId == kursId && k.Durum != KayitDurumu.Iptal);
        if (aktifKayit >= kurs.Kontenjan)
            throw new IslemKuraliException($"'{kurs.Ad}' kursunun kontenjani dolu ({kurs.Kontenjan}).");

        new Repository<Kayit>(db).Ekle(new Kayit { OgrenciId = ogrenciId, KursId = kursId });
    }

    public void Guncelle(Kayit kayit)
    {
        using var db = DbContextFactory.Create();
        var kurs = db.Kurslar.Find(kayit.KursId)
            ?? throw new IslemKuraliException("Kaydin kursu bulunamadi.");
        if (kayit.Durum != KayitDurumu.Iptal)
        {
            int digerAktif = db.Kayitlar.Count(k =>
                k.KursId == kayit.KursId && k.Id != kayit.Id && k.Durum != KayitDurumu.Iptal);
            if (digerAktif >= kurs.Kontenjan)
                throw new IslemKuraliException("Kurs kontenjani dolu, kayit aktif duruma alinamaz.");
        }
        new Repository<Kayit>(db).Guncelle(kayit);
    }

    public void Sil(int id)
    {
        using var db = DbContextFactory.Create();
        var kayit = new Repository<Kayit>(db).Bul(id)
            ?? throw new IslemKuraliException("Silinecek kayit bulunamadi.");
        new Repository<Kayit>(db).Sil(kayit);
    }
}