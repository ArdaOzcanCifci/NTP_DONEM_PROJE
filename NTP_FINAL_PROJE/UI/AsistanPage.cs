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

    private readonly LookUpEdit _ogrenci = new() { Width = 300 };
    private readonly SimpleButton _oneriBtn = new()
        { Text = "Kurs Onerisi Al", Dock = DockStyle.Right, Width = 180 };
    private readonly MemoEdit _sonuc = new() { Dock = DockStyle.Fill };
    private readonly MemoEdit _soru = new() { Dock = DockStyle.Fill };
    private readonly SimpleButton _gonderBtn = new()
        { Text = "Gonder  (Enter)", Dock = DockStyle.Top, Height = 42 };
    private readonly SimpleButton _temizleBtn = new()
        { Text = "Temizle", Dock = DockStyle.Top, Height = 38 };

    public AsistanPage()
    {
        // --- Ust serit: ogrenci secimi + oneri butonu (Dock ile tasma olmaz) ---
        var ust = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(0, 8, 0, 8) };
        var sol = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 2, 0, 0) };
        sol.Controls.Add(new Label { Text = "Ogrenci:", AutoSize = true, Margin = new Padding(0, 8, 6, 0) });
        sol.Controls.Add(_ogrenci);
        var oneriKutu = new Panel { Dock = DockStyle.Right, Width = 190, Padding = new Padding(8, 0, 0, 0) };
        oneriKutu.Controls.Add(_oneriBtn);
        ust.Controls.Add(sol);
        ust.Controls.Add(oneriKutu);

        // --- Sonuc alani ---
        _sonuc.Properties.ReadOnly = true;
        _sonuc.Properties.ScrollBars = ScrollBars.Vertical;
        _sonuc.Text = "Bir ogrenci secip 'Kurs Onerisi Al' butonuna basin veya asagidan soru sorun.";

        // --- Alt serit: soru + Gonder (Enter ile de gonderilir) ---
        var alt = new Panel { Dock = DockStyle.Bottom, Height = 150, Padding = new Padding(0, 8, 0, 0) };
        var baslik = new Label
        {
            Text = "Asistana sor   (Enter: gonder, Shift+Enter: yeni satir)",
            Dock = DockStyle.Top,
            Height = 26,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(95, 105, 125)
        };
        var sag = new Panel { Dock = DockStyle.Right, Width = 190, Padding = new Padding(8, 0, 0, 0) };
        var bosluk = new Panel { Dock = DockStyle.Top, Height = 8 };
        sag.Controls.Add(_temizleBtn);
        sag.Controls.Add(bosluk);
        sag.Controls.Add(_gonderBtn);
        alt.Controls.Add(_soru);
        alt.Controls.Add(sag);
        alt.Controls.Add(baslik);

        Controls.Add(_sonuc);
        Controls.Add(ust);
        Controls.Add(alt);

        _soru.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                _ = Sor();
            }
        };

        _oneriBtn.Click += async (_, _) => await OneriAl();
        _gonderBtn.Click += async (_, _) => await Sor();
        _temizleBtn.Click += (_, _) => { _soru.Text = ""; _soru.Focus(); };

        Ui.HataYakala(Yenile);
    }

    public void Yenile()
    {
        _kurslar = _kursServis.Listele();
        _ogrenciler = _ogrenciServis.Listele();
        _kayitlar = _kayitServis.Listele();

        Ui.LookupBagla(_ogrenci, _ogrenciler, nameof(Ogrenci.TamAd), nameof(Ogrenci.Id), "Ogrenci");
    }

    private void Butonlar(bool acik)
    {
        _oneriBtn.Enabled = acik;
        _gonderBtn.Enabled = acik;
        _temizleBtn.Enabled = acik;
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

            Butonlar(false);
            _sonuc.Text = "Gemini'den oneri bekleniyor...";
            try
            {
                _sonuc.Text = await _ai.KursOnerisiAl(ogrenci, gecmis, _kurslar);
            }
            finally
            {
                Butonlar(true);
            }
        });
    }

    private async Task Sor()
    {
        await Ui.HataYakalaAsync(async () =>
        {
            Butonlar(false);
            _sonuc.Text = "Gemini'den yanit bekleniyor...";
            try
            {
                _sonuc.Text = await _ai.AsistanYanitla(_soru.Text.Trim(), _kurslar, Array.Empty<SohbetMesaji>());
            }
            finally
            {
                Butonlar(true);
            }
        });
    }
}