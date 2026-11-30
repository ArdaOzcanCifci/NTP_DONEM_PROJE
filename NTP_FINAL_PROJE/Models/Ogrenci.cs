namespace NTP_FINAL_PROJE.Models;

public class Ogrenci : Kisi
{
    public DateTime DogumTarihi { get; set; } = DateTime.Today.AddYears(-18);
    public string Sehir { get; set; } = string.Empty;

    public ICollection<Kayit> Kayitlar { get; set; } = new List<Kayit>();

    public int Yas => Math.Max(0, (DateTime.Today - DogumTarihi).Days / 365);

    public override string RolBilgisi() => $"Ogrenci - {Sehir}";
}