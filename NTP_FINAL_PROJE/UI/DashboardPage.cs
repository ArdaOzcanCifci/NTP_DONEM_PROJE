using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.UI;

public class DashboardPage : UserControl, IYenilenebilir
{
    private readonly KursService _kursServis = new();
    private readonly EgitmenService _egitmenServis = new();
    private readonly OgrenciService _ogrenciServis = new();
    private readonly KayitService _kayitServis = new();

    private readonly Dictionary<string, LabelControl> _kartlar = new();
    private readonly GridView _view;

    public DashboardPage()
    {
        var (grid, view) = Ui.GridOlustur();
        _view = view;
        Ui.Kolon(_view, "Kategori", "Kategori", 180);
        Ui.Kolon(_view, "KursSayisi", "Kurs Sayisi", 120);
        Ui.Kolon(_view, "AktifKayit", "Aktif Kayit Sayisi", 140);
        Ui.Kolon(_view, "Gelir", "Toplam Ucret (TL)", 150, "para");

        var ust = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 110,
            Padding = new Padding(12),
            WrapContents = false
        };
        foreach (string baslik in new[]
                 { "Toplam Kurs", "Aktif Kurs", "Egitmen", "Ogrenci", "Aktif Kayit", "Toplam Gelir (TL)" })
        {
            var kart = new Panel
            {
                Width = 170,
                Height = 80,
                Margin = new Padding(0, 0, 12, 0),
                BackColor = Color.FromArgb(240, 244, 250)
            };
            var baslikLbl = new Label
            {
                Text = baslik,
                AutoSize = true,
                Location = new Point(10, 8),
                ForeColor = Color.FromArgb(90, 100, 120)
            };
            var degerLbl = new LabelControl
            {
                Text = "-",
                Location = new Point(10, 32),
                Appearance = { Font = new Font("Segoe UI", 16F, FontStyle.Bold) }
            };
            kart.Controls.Add(baslikLbl);
            kart.Controls.Add(degerLbl);
            ust.Controls.Add(kart);
            _kartlar[baslik] = degerLbl;
        }

        var yenileBtn = new SimpleButton { Text = "Yenile", Dock = DockStyle.Bottom, Height = 34 };
        yenileBtn.Click += (_, _) => Ui.HataYakala(Yenile);

        Controls.Add(grid);
        Controls.Add(ust);
        Controls.Add(yenileBtn);

        Ui.HataYakala(Yenile);
    }

    public void Yenile()
    {
        var kurslar = _kursServis.Listele();
        var egitmenler = _egitmenServis.Listele();
        var ogrenciler = _ogrenciServis.Listele();
        var kayitlar = _kayitServis.Listele();

        var aktifKayitlar = kayitlar.Where(k => k.Durum != KayitDurumu.Iptal).ToList();
        decimal gelir = aktifKayitlar.Sum(k => k.Kurs?.Ucret ?? 0);

        _kartlar["Toplam Kurs"].Text = kurslar.Count.ToString();
        _kartlar["Aktif Kurs"].Text = kurslar.Count(k => k.Aktif).ToString();
        _kartlar["Egitmen"].Text = egitmenler.Count.ToString();
        _kartlar["Ogrenci"].Text = ogrenciler.Count.ToString();
        _kartlar["Aktif Kayit"].Text = aktifKayitlar.Count.ToString();
        _kartlar["Toplam Gelir (TL)"].Text = gelir.ToString("n0");

        // Generic Dictionary ile kategori bazli ozet.
        Dictionary<KursKategorisi, List<Kurs>> kategoriler = kurslar
            .GroupBy(k => k.Kategori)
            .ToDictionary(g => g.Key, g => g.ToList());

        _view.GridControl.DataSource = Enum.GetValues<KursKategorisi>()
            .Select(k =>
            {
                var liste = kategoriler.GetValueOrDefault(k) ?? new List<Kurs>();
                return new
                {
                    Kategori = k.ToString(),
                    KursSayisi = liste.Count,
                    AktifKayit = liste.Sum(x => x.AktifKayitSayisi),
                    Gelir = aktifKayitlar
                        .Where(x => x.Kurs != null && x.Kurs.Kategori == k)
                        .Sum(x => x.Kurs!.Ucret)
                };
            }).ToList();
    }
}