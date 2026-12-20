using System.Text.RegularExpressions;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.Business;

internal static class KisiDogrulama
{
    // ad@site.com: tek @, alan adinda bos olmayan parcalar ve en az 2 karakterli uzanti.
    private const string EpostaDeseni = @"^[^@\s]+@([^@\s.]+\.)+[^@\s.]{2,}$";

    public static void Dogrula(Kisi kisi)
    {
        if (string.IsNullOrWhiteSpace(kisi.Ad))
            throw new IslemKuraliException("Ad boş bırakılamaz.");
        if (string.IsNullOrWhiteSpace(kisi.Soyad))
            throw new IslemKuraliException("Soyad boş bırakılamaz.");
        if (!Regex.IsMatch(kisi.Email, EpostaDeseni))
            throw new IslemKuraliException("Geçerli bir e-posta adresi girin (örnek: ad@site.com).");

        Uzunluk("Ad", kisi.Ad, AlanSinirlari.KisiAd);
        Uzunluk("Soyad", kisi.Soyad, AlanSinirlari.KisiAd);
        Uzunluk("E-posta", kisi.Email, AlanSinirlari.Email);
        Uzunluk("Telefon", kisi.Telefon, AlanSinirlari.Telefon);
    }

    public static void Uzunluk(string alan, string deger, int enFazla)
    {
        if (deger.Length > enFazla)
            throw new IslemKuraliException($"{alan} en fazla {enFazla} karakter olabilir.");
    }
}