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
        EgitmenKontrol(db, kurs);
        new Repository<Kurs>(db).Ekle(kurs);
    }

    public void Guncelle(Kurs kurs)
    {
        Dogrula(kurs);
        using var db = DbContextFactory.Create();
        var depo = new Repository<Kurs>(db);
        var mevcut = depo.Bul(kurs.Id)
            ?? throw new IslemKuraliException("Güncellenecek kurs bulunamadı.");
        EgitmenKontrol(db, kurs);
        int aktifKayit = db.Kayitlar.Count(k => k.KursId == kurs.Id && k.Durum != KayitDurumu.Iptal);
        if (kurs.Kontenjan < aktifKayit)
            throw new IslemKuraliException(
                $"Kontenjan, iptal edilmemiş kayıt sayısının ({aktifKayit}) altına düşürülemez.");
        depo.Guncelle(mevcut, kurs);
    }

    public void Sil(int id)
    {
        using var db = DbContextFactory.Create();
        if (db.Kayitlar.Any(k => k.KursId == id))
            throw new IslemKuraliException(
                "Bu kursa ait öğrenci kayıtları var (iptal edilenler dahil). Önce kayıtları silin veya kursu pasif yapın.");
        var kurs = new Repository<Kurs>(db).Bul(id)
            ?? throw new IslemKuraliException("Silinecek kurs bulunamadı.");
        new Repository<Kurs>(db).Sil(kurs);
    }

    private static void EgitmenKontrol(AppDbContext db, Kurs kurs)
    {
        if (!db.Egitmenler.Any(e => e.Id == kurs.EgitmenId))
            throw new IslemKuraliException("Seçilen eğitmen bulunamadı.");
    }

    private static void Dogrula(Kurs kurs)
    {
        if (string.IsNullOrWhiteSpace(kurs.Ad))
            throw new IslemKuraliException("Kurs adı boş bırakılamaz.");
        KisiDogrulama.Uzunluk("Kurs adı", kurs.Ad, AlanSinirlari.KursAd);
        if (kurs.EgitmenId <= 0)
            throw new IslemKuraliException("Kurs için bir eğitmen seçin.");
        if (kurs.Ucret < 0)
            throw new IslemKuraliException("Ücret negatif olamaz.");
        if (kurs.Kontenjan <= 0)
            throw new IslemKuraliException("Kontenjan en az 1 olmalıdır.");
        if (kurs.BitisTarihi.Date <= kurs.BaslangicTarihi.Date)
            throw new IslemKuraliException("Bitiş tarihi başlangıç tarihinden sonra olmalıdır.");
    }
}