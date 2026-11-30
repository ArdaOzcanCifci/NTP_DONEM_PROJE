namespace NTP_FINAL_PROJE.Models;

public class Kurs
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Aciklama { get; set; } = string.Empty;
    public KursKategorisi Kategori { get; set; }
    public decimal Ucret { get; set; }
    public int Kontenjan { get; set; }
    public DateTime BaslangicTarihi { get; set; } = DateTime.Today;
    public DateTime BitisTarihi { get; set; } = DateTime.Today.AddMonths(1);
    public bool Aktif { get; set; } = true;

    public int EgitmenId { get; set; }
    public Egitmen? Egitmen { get; set; }

    public ICollection<Kayit> Kayitlar { get; set; } = new List<Kayit>();

    public int AktifKayitSayisi => Kayitlar.Count(k => k.Durum != KayitDurumu.Iptal);
    public int KalanKontenjan => Kontenjan - AktifKayitSayisi;
}