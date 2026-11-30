namespace NTP_FINAL_PROJE.Business;

// Is kurallari ihlal edildiginde firlatilan ozel istisna.
public class IslemKuraliException : Exception
{
    public IslemKuraliException(string mesaj) : base(mesaj) { }
}