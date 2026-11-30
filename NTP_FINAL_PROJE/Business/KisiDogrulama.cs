using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.Business;

internal static class KisiDogrulama
{
    public static void Dogrula(Kisi kisi)
    {
        if (string.IsNullOrWhiteSpace(kisi.Ad))
            throw new IslemKuraliException("Ad bos birakilamaz.");
        if (string.IsNullOrWhiteSpace(kisi.Soyad))
            throw new IslemKuraliException("Soyad bos birakilamaz.");
        if (string.IsNullOrWhiteSpace(kisi.Email) ||
            !kisi.Email.Contains('@') || !kisi.Email.Contains('.'))
            throw new IslemKuraliException("Gecerli bir e-posta adresi girin (ornek: ad@site.com).");
    }
}