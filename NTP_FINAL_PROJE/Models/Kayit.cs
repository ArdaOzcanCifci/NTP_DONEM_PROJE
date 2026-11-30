namespace NTP_FINAL_PROJE.Models;

// Ogrenci-Kurs arasindaki coka-cok iliskiyi tasiyan ara tablo.
public class Kayit
{
    public int Id { get; set; }
    public int OgrenciId { get; set; }
    public int KursId { get; set; }
    public DateTime KayitTarihi { get; set; } = DateTime.Today;
    public KayitDurumu Durum { get; set; } = KayitDurumu.Aktif;

    private int? _not;
    public int? Not
    {
        get => _not;
        set
        {
            if (value.HasValue && (value < 0 || value > 100))
                throw new ArgumentOutOfRangeException(nameof(Not), "Not 0-100 araliginda olmalidir.");
            _not = value;
        }
    }

    public Ogrenci? Ogrenci { get; set; }
    public Kurs? Kurs { get; set; }
}