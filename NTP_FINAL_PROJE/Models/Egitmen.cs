namespace NTP_FINAL_PROJE.Models;

public class Egitmen : Kisi
{
    public string Brans { get; set; } = string.Empty;
    public string Biyografi { get; set; } = string.Empty;

    public ICollection<Kurs> Kurslar { get; set; } = new List<Kurs>();

    public override string RolBilgisi() => $"Egitmen - {Brans}";
}