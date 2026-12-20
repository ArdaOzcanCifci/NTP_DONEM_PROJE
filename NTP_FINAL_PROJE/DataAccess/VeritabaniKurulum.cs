using Npgsql;

namespace NTP_FINAL_PROJE.DataAccess;

// Uygulama ilk kez acildiginda veritabanini ve tablolari kendisi olusturur.
// Tablolardan biri bile varsa hicbir sey yapmaz; mevcut veriler korunur.
public static class VeritabaniKurulum
{
    private const string SqlKaynagi = "kurs_yonetim.sql";

    public static void Hazirla()
    {
        var ayar = new NpgsqlConnectionStringBuilder(AppConfig.ConnectionString);
        try
        {
            TablolariOlustur(ayar.ConnectionString);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.InvalidCatalogName)
        {
            VeritabaniOlustur(ayar);
            NpgsqlConnection.ClearAllPools();
            TablolariOlustur(ayar.ConnectionString);
        }
    }

    private static void VeritabaniOlustur(NpgsqlConnectionStringBuilder ayar)
    {
        string ad = ayar.Database!.Replace("\"", "\"\"");
        var yonetim = new NpgsqlConnectionStringBuilder(ayar.ConnectionString) { Database = "postgres" };
        using var baglanti = new NpgsqlConnection(yonetim.ConnectionString);
        baglanti.Open();
        using var komut = new NpgsqlCommand($"CREATE DATABASE \"{ad}\" ENCODING 'UTF8' TEMPLATE template0", baglanti);
        komut.ExecuteNonQuery();
    }

    private static void TablolariOlustur(string baglantiDizesi)
    {
        using var baglanti = new NpgsqlConnection(baglantiDizesi);
        baglanti.Open();

        // Script tablolari silip yeniden kurdugu icin yalnizca hicbir tablo yokken calistirilir.
        using var kontrol = new NpgsqlCommand(
            "SELECT count(*) FROM unnest(ARRAY['egitmenler','ogrenciler','kurslar','kayitlar']) t " +
            "WHERE to_regclass(t) IS NOT NULL", baglanti);
        if (Convert.ToInt32(kontrol.ExecuteScalar()) > 0) return;

        using var akis = typeof(VeritabaniKurulum).Assembly.GetManifestResourceStream(SqlKaynagi)
            ?? throw new InvalidOperationException("Veritabanı kurulum dosyası uygulama içinde bulunamadı.");
        using var okuyucu = new StreamReader(akis);
        using var islem = baglanti.BeginTransaction();
        using var kurulum = new NpgsqlCommand(okuyucu.ReadToEnd(), baglanti, islem);
        kurulum.ExecuteNonQuery();
        islem.Commit();
    }
}
