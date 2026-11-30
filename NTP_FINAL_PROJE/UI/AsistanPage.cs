using DevExpress.XtraEditors;
using NTP_FINAL_PROJE.AI;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.UI;

public class AsistanPage : UserControl, IYenilenebilir
{
    private readonly IAIService _ai = new GeminiService();
    private readonly KursService _kursServis = new();
    private readonly OgrenciService _ogrenciServis = new();
    private readonly KayitService _kayitServis = new();

    private List<Kurs> _kurslar = new();
    private List<Ogrenci> _ogrenciler = new();
    private List<Kayit> _kayitlar = new();

    private readonly LookUpEdit _ogrenci = new() { Width = 260 };
    private readonly SimpleButton _oneriBtn = new() { Text = "Kurs Onerisi Al", Width = 150 };
    private readonly MemoEdit _sonuc = new() { Dock = DockStyle.Fill };
    private readonly MemoEdit _soru = new() { Height = 56 };
    private readonly SimpleButton _sorBtn = new() { Text = "Asistana Sor", Width = 150 };

    public AsistanPage()
    {
        var ust = new Panel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(12, 10, 12, 0) };
        var lbl = new Label { Text = "Ogrenci:", AutoSize = true, Location = new Point(12, 14) };
        _ogrenci.Location = new Point(80, 10);
        _oneriBtn.Location = new Point(356, 9);
        ust.Controls.AddRange(new Control[] { lbl, _ogrenci, _oneriBtn });

        var alt = new Panel { Dock = DockStyle.Bottom, Height = 110, Padding = new Padding(12) };
        var sorLbl = new Label { Text = "Asistana sor (orn: \"Yazilim kategorisinde hangi kurslar var?\")", AutoSize = true, Location = new Point(12, 6) };
        _soru.Location = new Point(12, 28);
        _soru.Width = 600;
        _soru.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        _sorBtn.Location = new Point(628, 28);
        _sorBtn.Anchor = AnchorStyles.Right | AnchorStyles.Top;
        alt.Controls.AddRange(new Control[] { sorLbl, _soru, _sorBtn });

        _sonuc.Properties.ReadOnly = true;
        _sonuc.Properties.ScrollBars = ScrollBars.Vertical;
        _sonuc.Text = "Bir ogrenci secip 'Kurs Onerisi Al' butonuna basin veya asagidan soru sorun.";

        Controls.Add(_sonuc);
        Controls.Add(ust);
        Controls.Add(alt);

        _oneriBtn.Click += async (_, _) => await OneriAl();
        _sorBtn.Click += async (_, _) => await Sor();

        Ui.HataYakala(Yenile);
    }

    public void Yenile()
    {
        _kurslar = _kursServis.Listele();
        _ogrenciler = _ogrenciServis.Listele();
        _kayitlar = _kayitServis.Listele();

        Ui.LookupBagla(_ogrenci, _ogrenciler, nameof(Ogrenci.TamAd), nameof(Ogrenci.Id), "Ogrenci");
    }

    private async Task OneriAl()
    {
        await Ui.HataYakalaAsync(async () =>
        {
            if (_ogrenci.EditValue == null)
                throw new IslemKuraliException("Oneri icin bir ogrenci secin.");
            int id = Convert.ToInt32(_ogrenci.EditValue);
            var ogrenci = _ogrenciler.First(o => o.Id == id);
            var gecmis = _kayitlar.Where(k => k.OgrenciId == id).ToList();

            _oneriBtn.Enabled = _sorBtn.Enabled = false;
            _sonuc.Text = "Gemini'den oneri bekleniyor...";
            try
            {
                _sonuc.Text = await _ai.KursOnerisiAl(ogrenci, gecmis, _kurslar);
            }
            finally
            {
                _oneriBtn.Enabled = _sorBtn.Enabled = true;
            }
        });
    }

    private async Task Sor()
    {
        await Ui.HataYakalaAsync(async () =>
        {
            _oneriBtn.Enabled = _sorBtn.Enabled = false;
            _sonuc.Text = "Gemini'den yanit bekleniyor...";
            try
            {
                _sonuc.Text = await _ai.AsistanYanitla(_soru.Text.Trim(), _kurslar);
            }
            finally
            {
                _oneriBtn.Enabled = _sorBtn.Enabled = true;
            }
        });
    }
}