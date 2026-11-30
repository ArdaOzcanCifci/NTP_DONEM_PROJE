using NTP_FINAL_PROJE.DataAccess;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.Business;

public class KursService
{
    public List<Kurs> Listele()
    {
        using var db = DbContextFactory.Create();
        return new Repository<Kurs>(db).Listele(nameof(Kurs.Egitmen), nameof(Kurs.Kayitlar));
    }

    public void Ekle(Kurs kurs)
    {
        Dogrula(kurs);
        using var db = DbContextFactory.Create();
        if (!db.Egitmenler.Any(e => e.Id == kurs.EgitmenId))
            throw new IslemKuraliException("Secilen egitmen bulunamadi.");
        new Repository<Kurs>(db).Ekle(kurs);
    }

    public void Guncelle(Kurs kurs)
    {
        Dogrula(kurs);
        using var db = DbContextFactory.Create();
        int aktifKayit = db.Kayitlar.Count(k => k.KursId == kurs.Id && k.Durum != KayitDurumu.Iptal);
        if (kurs.Kontenjan < aktifKayit)
            throw new IslemKuraliException(
                $"Kontenjan, mevcut aktif kayit sayisinin ({aktifKayit}) altina dusurulemez.");
        new Repository<Kurs>(db).Guncelle(kurs);
    }

    public void Sil(int id)
    {
        using var db = DbContextFactory.Create();
        if (db.Kayitlar.Any(k => k.KursId == id))
            throw new IslemKuraliException(
                "Bu kursa ait ogrenci kayitlari var. Once kayitlari silin veya iptal edin.");
        var kurs = new Repository<Kurs>(db).Bul(id)
            ?? throw new IslemKuraliException("Silinecek kurs bulunamadi.");
        new Repository<Kurs>(db).Sil(kurs);
    }

    private static void Dogrula(Kurs kurs)
    {
        if (string.IsNullOrWhiteSpace(kurs.Ad))
            throw new IslemKuraliException("Kurs adi bos birakilamaz.");
        if (kurs.EgitmenId <= 0)
            throw new IslemKuraliException("Kurs icin bir egitmen secin.");
        if (kurs.Ucret < 0)
            throw new IslemKuraliException("Ucret negatif olamaz.");
        if (kurs.Kontenjan <= 0)
            throw new IslemKuraliException("Kontenjan en az 1 olmalidir.");
        if (kurs.BitisTarihi.Date <= kurs.BaslangicTarihi.Date)
            throw new IslemKuraliException("Bitis tarihi baslangic tarihinden sonra olmalidir.");
    }
}