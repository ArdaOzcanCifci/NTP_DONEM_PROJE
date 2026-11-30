namespace NTP_FINAL_PROJE.Models;

// Kalitim: Egitmen ve Ogrenci bu soyut siniftan turer.
public abstract class Kisi
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Soyad { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Telefon { get; set; } = string.Empty;
    public DateTime KayitTarihi { get; set; } = DateTime.Today;

    public string TamAd => $"{Ad} {Soyad}";

    // Cok bicimlilik: her alt sinif kendi rol bilgisini dondurur.
    public abstract string RolBilgisi();
}