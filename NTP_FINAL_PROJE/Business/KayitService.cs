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
            ?? throw new IslemKuraliException("Öğrenci seçin.");
        var kurs = db.Kurslar.Find(kursId)
            ?? throw new IslemKuraliException("Kurs seçin.");

        if (!kurs.Aktif)
            throw new IslemKuraliException($"'{kurs.Ad}' kursu aktif değil, yeni kayıt alınamaz.");
        if (db.Kayitlar.Any(k => k.OgrenciId == ogrenciId && k.KursId == kursId))
            throw new IslemKuraliException(
                $"{ogrenci.TamAd} bu kursa zaten kayıtlı. Mevcut kaydı güncelleyin.");

        int aktifKayit = db.Kayitlar.Count(k => k.KursId == kursId && k.Durum != KayitDurumu.Iptal);
        if (aktifKayit >= kurs.Kontenjan)
            throw new IslemKuraliException($"'{kurs.Ad}' kursunun kontenjanı dolu ({kurs.Kontenjan}).");

        new Repository<Kayit>(db).Ekle(new Kayit { OgrenciId = ogrenciId, KursId = kursId });
    }

    // Kaydin yalnizca durumu ve notu degisir; ogrenci, kurs ve kayit tarihi sabittir.
    public void Guncelle(int id, KayitDurumu durum, int? not)
    {
        using var db = DbContextFactory.Create();
        var mevcut = db.Kayitlar.Find(id)
            ?? throw new IslemKuraliException("Güncellenecek kayıt bulunamadı.");
        var kurs = db.Kurslar.Find(mevcut.KursId)
            ?? throw new IslemKuraliException("Kaydın kursu bulunamadı.");

        if (durum == KayitDurumu.Aktif && mevcut.Durum != KayitDurumu.Aktif && !kurs.Aktif)
            throw new IslemKuraliException($"'{kurs.Ad}' kursu aktif değil, kayıt yeniden aktif yapılamaz.");
        if (durum != KayitDurumu.Iptal)
        {
            int digerAktif = db.Kayitlar.Count(k =>
                k.KursId == mevcut.KursId && k.Id != id && k.Durum != KayitDurumu.Iptal);
            if (digerAktif >= kurs.Kontenjan)
                throw new IslemKuraliException("Kurs kontenjanı dolu, kayıt yeniden açılamaz.");
        }

        mevcut.Durum = durum;
        mevcut.Not = not;
        db.SaveChanges();
    }

    public void Sil(int id)
    {
        using var db = DbContextFactory.Create();
        var kayit = new Repository<Kayit>(db).Bul(id)
            ?? throw new IslemKuraliException("Silinecek kayıt bulunamadı.");
        new Repository<Kayit>(db).Sil(kayit);
    }
}