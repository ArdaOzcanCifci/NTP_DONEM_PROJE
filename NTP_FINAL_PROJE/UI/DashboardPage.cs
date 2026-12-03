using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.UI;

// Ozet panel: istatistik kartlari, kategori ozeti ve yaklasan/aktif kurslar.
public class DashboardPage : UserControl, IYenilenebilir
{
    private readonly KursService _kursServis = new();
    private readonly EgitmenService _egitmenServis = new();
    private readonly OgrenciService _ogrenciServis = new();
    private readonly KayitService _kayitServis = new();

    // Generic Dictionary: kart anahtari -> (deger etiketi, alt bilgi etiketi)
    private readonly Dictionary<string, (Label Deger, Label Alt)> _kartlar = new();
    private readonly GridView _kategoriView;
    private readonly GridView _kursView;

    public DashboardPage()
    {
        // --- Istatistik kartlari (6 esit kolon) ---
        var kartSatiri = new TableLayoutPanel
        {
            Dock = DockStyle.Top, Height = 118, ColumnCount = 6, RowCount = 1,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        for (int i = 0; i < 6; i++) kartSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 6));

        var tanimlar = new (string Anahtar, string Baslik, char Sembol, Color Renk)[]
        {
            ("kurs", "Aktif Kurs", Tema.Sembol.Kurs, Tema.Birincil),
            ("egitmen", "Eğitmen", Tema.Sembol.Egitmen, Tema.Mor),
            ("ogrenci", "Öğrenci", Tema.Sembol.Ogrenci, Tema.Basari),
            ("kayit", "Aktif Kayıt", Tema.Sembol.Kayit, Tema.Uyari),
            ("doluluk", "Ortalama Doluluk", Tema.Sembol.Onay, Tema.Bilgi),
            ("gelir", "Toplam Satış", Tema.Sembol.Para, Tema.Tehlike)
        };
        for (int i = 0; i < tanimlar.Length; i++)
        {
            var t = tanimlar[i];
            var kart = IstatistikKarti(t.Anahtar, t.Baslik, t.Sembol, t.Renk);
            kart.Margin = new Padding(i == 0 ? 0 : 8, 0, i == tanimlar.Length - 1 ? 0 : 8, 0);
            kartSatiri.Controls.Add(kart, i, 0);
        }

        // --- Alt bolum: kategori ozeti + aktif kurslar ---
        var (kategoriGrid, kategoriView) = Ui.GridOlustur();
        _kategoriView = kategoriView;
        _kategoriView.OptionsFind.AlwaysVisible = false;
        Ui.Kolon(_kategoriView, "Kategori", "Kategori", 130);
        Ui.Kolon(_kategoriView, "KursSayisi", "Kurs", 60, "orta");
        Ui.Kolon(_kategoriView, "AktifKayit", "Aktif Kayıt", 85, "orta");
        Ui.Kolon(_kategoriView, "Doluluk", "Doluluk", 120, "yuzde");
        Ui.Kolon(_kategoriView, "Gelir", "Satış Tutarı", 110, "para");

        var (kursGrid, kursView) = Ui.GridOlustur();
        _kursView = kursView;
        _kursView.OptionsFind.AlwaysVisible = false;
        Ui.Kolon(_kursView, "Ad", "Kurs", 190);
        Ui.Kolon(_kursView, "Egitmen", "Eğitmen", 120);
        Ui.Kolon(_kursView, "Baslangic", "Başlangıç", 90, "tarih");
        Ui.Kolon(_kursView, "Kalan", "Boş Yer", 70, "orta");
        Ui.Kolon(_kursView, "Durum", "Durum", 90, "rozet");

        var alt = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        var solKart = BolumKarti("Kategori Özeti", "Kategorilere göre kurs, kayıt, doluluk ve satış", kategoriGrid);
        solKart.Margin = new Padding(0, 0, 8, 0);
        var sagKart = BolumKarti("Aktif Eğitimler", "Satıştaki kurslar, başlangıç tarihine göre", kursGrid);
        sagKart.Margin = new Padding(8, 0, 0, 0);
        alt.Controls.Add(solKart, 0, 0);
        alt.Controls.Add(sagKart, 1, 0);

        Controls.Add(alt);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 16 });
        Controls.Add(kartSatiri);

        Ui.HataYakala(Yenile);
    }

    private Control IstatistikKarti(string anahtar, string baslik, char sembol, Color renk)
    {
        var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 14, 12, 12) };

        var ikon = new PictureBox
        {
            Image = Tema.Ikon(sembol, renk, 22),
            SizeMode = PictureBoxSizeMode.CenterImage,
            BackColor = Tema.Karistir(renk, Color.White, 0.87),
            Size = new Size(40, 40),
            Dock = DockStyle.Right
        };
        using (var yol = Tema.YuvarlakDikdortgen(new Rectangle(0, 0, 40, 40), 11))
            ikon.Region = new Region(yol);
        var ikonKutu = new Panel { Dock = DockStyle.Right, Width = 40 };
        ikonKutu.Controls.Add(ikon);
        ikon.Dock = DockStyle.Top;

        var deger = new Label
        {
            Text = "-", Font = new Font("Segoe UI Semibold", 19F), ForeColor = Tema.Metin, AutoSize = true
        };
        var alt = new Label { Font = new Font("Segoe UI", 8.25F), ForeColor = Tema.IkincilMetin, AutoSize = true };
        var yazilar = Tema.Yigin(
            new Label { Text = baslik, Font = new Font("Segoe UI Semibold", 9F), ForeColor = Tema.IkincilMetin, AutoSize = true },
            deger, alt);
        yazilar.Location = new Point(16, 12);

        kart.Controls.Add(yazilar);
        kart.Controls.Add(ikonKutu);
        _kartlar[anahtar] = (deger, alt);
        return kart;
    }

    private static Control BolumKarti(string baslik, string aciklama, Control icerik)
    {
        var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(1, 1, 1, 10) };
        var ust = new Panel { Dock = DockStyle.Top, Height = 62 };
        var yazilar = Tema.Yigin(
            new Label { Text = baslik, Font = Tema.KartBaslik, ForeColor = Tema.Metin, AutoSize = true },
            new Label { Text = aciklama, Font = new Font("Segoe UI", 8.75F), ForeColor = Tema.IkincilMetin, AutoSize = true });
        yazilar.Location = new Point(18, 10);
        ust.Controls.Add(yazilar);

        kart.Controls.Add(icerik);
        kart.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Tema.Kenar });
        kart.Controls.Add(ust);
        return kart;
    }

    private void KartYaz(string anahtar, string deger, string alt)
    {
        _kartlar[anahtar].Deger.Text = deger;
        _kartlar[anahtar].Alt.Text = alt;
    }

    public void Yenile()
    {
        var kurslar = _kursServis.Listele();
        var egitmenler = _egitmenServis.Listele();
        var ogrenciler = _ogrenciServis.Listele();
        var kayitlar = _kayitServis.Listele();

        var aktifKurslar = kurslar.Where(k => k.Aktif).ToList();
        var gecerliKayitlar = kayitlar.Where(k => k.Durum != KayitDurumu.Iptal).ToList();
        decimal gelir = gecerliKayitlar.Sum(k => k.Kurs?.Ucret ?? 0);
        int toplamKontenjan = aktifKurslar.Sum(k => k.Kontenjan);
        int doluluk = toplamKontenjan == 0 ? 0 : aktifKurslar.Sum(k => k.AktifKayitSayisi) * 100 / toplamKontenjan;

        KartYaz("kurs", aktifKurslar.Count.ToString(), $"Toplam {kurslar.Count} kurs");
        KartYaz("egitmen", egitmenler.Count.ToString(), "Kayıtlı eğitmen");
        KartYaz("ogrenci", ogrenciler.Count.ToString(), $"{gecerliKayitlar.Select(k => k.OgrenciId).Distinct().Count()} öğrenci kurs aldı");
        KartYaz("kayit", kayitlar.Count(k => k.Durum == KayitDurumu.Aktif).ToString(),
            $"{kayitlar.Count(k => k.Durum == KayitDurumu.Tamamlandi)} tamamlandı, {kayitlar.Count(k => k.Durum == KayitDurumu.Iptal)} iptal");
        KartYaz("doluluk", $"%{doluluk}", $"{toplamKontenjan} toplam kontenjan");
        KartYaz("gelir", $"{gelir:#,##0} ₺", "İptaller hariç");

        // Generic Dictionary ile kategori bazli ozet.
        Dictionary<KursKategorisi, List<Kurs>> kategoriler = kurslar
            .GroupBy(k => k.Kategori)
            .ToDictionary(g => g.Key, g => g.ToList());

        _kategoriView.GridControl.DataSource = Enum.GetValues<KursKategorisi>()
            .Select(k =>
            {
                var liste = kategoriler.GetValueOrDefault(k) ?? new List<Kurs>();
                int kontenjan = liste.Sum(x => x.Kontenjan);
                int aktifKayit = liste.Sum(x => x.AktifKayitSayisi);
                return new
                {
                    Kategori = Ui.Ad(k),
                    KursSayisi = liste.Count,
                    AktifKayit = aktifKayit,
                    Doluluk = kontenjan == 0 ? 0 : Math.Min(100, aktifKayit * 100 / kontenjan),
                    Gelir = gecerliKayitlar
                        .Where(x => x.Kurs != null && x.Kurs.Kategori == k)
                        .Sum(x => x.Kurs!.Ucret)
                };
            }).ToList();

        _kursView.GridControl.DataSource = aktifKurslar
            .OrderBy(k => k.BaslangicTarihi)
            .Select(k => new
            {
                k.Ad,
                Egitmen = k.Egitmen?.TamAd ?? "",
                Baslangic = k.BaslangicTarihi,
                Kalan = Math.Max(0, k.KalanKontenjan),
                Durum = k.KalanKontenjan <= 0 ? "Dolu" : "Aktif"
            }).ToList();
    }
}
