namespace NTP_FINAL_PROJE.Models;

public class Ogrenci : Kisi
{
    public DateTime DogumTarihi { get; set; } = DateTime.Today.AddYears(-18);
    public string Sehir { get; set; } = string.Empty;

    public ICollection<Kayit> Kayitlar { get; set; } = new List<Kayit>();

    public int Yas
    {
        get
        {
            int yas = DateTime.Today.Year - DogumTarihi.Year;
            if (DogumTarihi.Date > DateTime.Today.AddYears(-yas)) yas--; // bu yilki dogum gunu henuz gelmedi
            return Math.Max(0, yas);
        }
    }

    public override string RolBilgisi() => $"Öğrenci - {Sehir}";
}