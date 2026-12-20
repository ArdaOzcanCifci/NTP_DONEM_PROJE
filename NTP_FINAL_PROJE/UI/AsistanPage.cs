using DevExpress.XtraEditors;
using NTP_FINAL_PROJE.AI;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.UI;

// OpenRouter destekli sohbet asistani ve ogrenciye ozel kurs danismani.
public class AsistanPage : UserControl, IYenilenebilir
{
    private readonly IAIService _ai = new OpenRouterService();
    private readonly KursService _kursServis = new();
    private readonly OgrenciService _ogrenciServis = new();
    private readonly KayitService _kayitServis = new();

    private List<Kurs> _kurslar = new();
    private List<Ogrenci> _ogrenciler = new();
    private List<Kayit> _kayitlar = new();
    private readonly List<SohbetMesaji> _gecmis = new();
    private CancellationTokenSource? _iptal;

    private readonly SohbetAlani _sohbet = new() { Dock = DockStyle.Fill };
    private readonly MemoEdit _soru = new() { Dock = DockStyle.Fill };
    private readonly SimpleButton _gonderBtn = new() { Dock = DockStyle.Right, Width = 118, Text = "Gönder" };
    private readonly Label _durum = new();
    private readonly LookUpEdit _ogrenci = new() { Dock = DockStyle.Top };
    private readonly Label _ogrenciBilgi = new();
    private readonly SimpleButton _oneriBtn = new() { Dock = DockStyle.Top, Height = 40, Text = "Kurs Önerisi Al" };
    private readonly List<SimpleButton> _hizliButonlar = new();
    private readonly System.Windows.Forms.Timer _yaziyorZamanlayici = new() { Interval = 380 };

    private static readonly string[] HizliSorular =
    {
        "Hangi kurslarda hâlâ boş kontenjan var?",
        "Bu ay başlayan kurslar hangileri?",
        "En uygun fiyatlı yazılım kursu hangisi?",
        "Eğitmenlere göre kursları özetle"
    };

    public AsistanPage()
    {
        var yan = DanismanPaneli();
        var bosluk = new Panel { Dock = DockStyle.Right, Width = 16, BackColor = Tema.Arkaplan };

        var sohbetKart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(1) };
        sohbetKart.Controls.Add(_sohbet);
        sohbetKart.Controls.Add(SohbetBasligi());
        sohbetKart.Controls.Add(GirisAlani());

        Controls.Add(sohbetKart);
        Controls.Add(bosluk);
        Controls.Add(yan);

        _yaziyorZamanlayici.Tick += (_, _) => YaziyorAnimasyonu();
        Karsilama();
        Ui.HataYakala(Yenile);
    }

    // ---------------- Arayuz parcalari ----------------

    private Control SohbetBasligi()
    {
        var serit = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = Color.White, Padding = new Padding(18, 0, 18, 0) };
        var avatar = new PictureBox
        {
            Image = Tema.Ikon(Tema.Sembol.Robot, Color.White, 24),
            SizeMode = PictureBoxSizeMode.CenterImage,
            BackColor = Tema.Birincil,
            Size = new Size(42, 42),
            Location = new Point(18, 13)
        };
        using (var yol = new System.Drawing.Drawing2D.GraphicsPath())
        {
            yol.AddEllipse(0, 0, 42, 42);
            avatar.Region = new Region(yol);
        }

        _durum.Text = "● Hazır";
        _durum.ForeColor = Tema.Basari;
        _durum.Font = new Font("Segoe UI", 8.75F);
        _durum.AutoSize = true;

        var yazilar = Tema.Yigin(
            new Label { Text = "Kurs Asistanı", Font = Tema.KartBaslik, ForeColor = Tema.Metin, AutoSize = true },
            _durum);
        yazilar.Location = new Point(70, 12);

        var temizle = Tema.IkincilBoya(new SimpleButton { Text = "Yeni Sohbet", Width = 130, Dock = DockStyle.Right }, Tema.Sembol.Temizle);
        temizle.Click += (_, _) => SohbetiSifirla();
        var sagKutu = new Panel { Dock = DockStyle.Right, Width = 130, Padding = new Padding(0, 16, 0, 16), BackColor = Color.White };
        sagKutu.Controls.Add(temizle);

        serit.Controls.Add(avatar);
        serit.Controls.Add(yazilar);
        serit.Controls.Add(sagKutu);
        serit.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Tema.Kenar });
        return serit;
    }

    private Control GirisAlani()
    {
        var alan = new Panel { Dock = DockStyle.Bottom, Height = 104, BackColor = Color.White, Padding = new Padding(16, 12, 16, 8) };

        _soru.Properties.NullValuePrompt = "Kurslar, kontenjanlar veya eğitmenler hakkında bir şey sorun...";
        _soru.Properties.ScrollBars = ScrollBars.None;
        _soru.Properties.WordWrap = true;
        _soru.Font = new Font("Segoe UI", 10.5F);
        _soru.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                _ = Sor(_soru.Text);
            }
        };

        Tema.Boya(_gonderBtn, Tema.Birincil, Tema.Sembol.Gonder);
        _gonderBtn.Click += async (_, _) =>
        {
            if (_iptal != null) _iptal.Cancel();
            else await Sor(_soru.Text);
        };

        var ipucu = new Label
        {
            Text = "Enter: gönder   •   Shift+Enter: yeni satır   •   Yanıtlar yapay zeka ile üretilir, kontrol ederek kullanın.",
            Dock = DockStyle.Bottom, Height = 22, ForeColor = Tema.IkincilMetin,
            Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.BottomLeft
        };

        var satir = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        satir.Controls.Add(_soru);
        satir.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 10, BackColor = Color.White });
        satir.Controls.Add(_gonderBtn);

        alan.Controls.Add(satir);
        alan.Controls.Add(ipucu);
        alan.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Tema.Kenar });
        return alan;
    }

    private Control DanismanPaneli()
    {
        var kart = new KartPanel { Dock = DockStyle.Right, Width = 312, Padding = new Padding(18, 16, 18, 16) };

        // Dock=Top kontroller ters sirayla eklenir; bu yuzden once listede toplayip sonra ters ekliyoruz.
        var ogeler = new List<Control>();

        ogeler.Add(KucukBaslik("Kurs Danışmanı", Tema.Sembol.Ampul, Tema.Uyari));
        ogeler.Add(new Label
        {
            Text = "Öğrenci seçin; geçmiş kayıtlarına göre katalogdan en uygun 3 kursu önersin.",
            Dock = DockStyle.Top, Height = 44, ForeColor = Tema.IkincilMetin, Font = new Font("Segoe UI", 8.75F)
        });
        ogeler.Add(Bosluk(6));
        _ogrenci.Properties.NullText = "Öğrenci seçin...";
        _ogrenci.EditValueChanged += (_, _) => OgrenciBilgisiGoster();
        ogeler.Add(_ogrenci);
        _ogrenciBilgi.Dock = DockStyle.Top;
        _ogrenciBilgi.Height = 42;
        _ogrenciBilgi.ForeColor = Tema.IkincilMetin;
        _ogrenciBilgi.Font = new Font("Segoe UI", 8.75F);
        _ogrenciBilgi.Padding = new Padding(2, 6, 0, 0);
        ogeler.Add(_ogrenciBilgi);
        Tema.Boya(_oneriBtn, Tema.Uyari, Tema.Sembol.Ampul);
        _oneriBtn.Click += async (_, _) => await OneriAl();
        ogeler.Add(_oneriBtn);

        ogeler.Add(Bosluk(22));
        ogeler.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Tema.Kenar });
        ogeler.Add(Bosluk(16));
        ogeler.Add(KucukBaslik("Hızlı Sorular", Tema.Sembol.Sohbet, Tema.Birincil));
        ogeler.Add(Bosluk(6));
        foreach (string soru in HizliSorular)
        {
            var btn = Tema.IkincilBoya(new SimpleButton { Text = soru, Dock = DockStyle.Top, Height = 38 });
            btn.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
            btn.Appearance.Options.UseTextOptions = true;
            btn.Appearance.Font = new Font("Segoe UI", 9F);
            btn.Click += async (_, _) => await Sor(soru);
            _hizliButonlar.Add(btn);
            ogeler.Add(btn);
            ogeler.Add(Bosluk(8));
        }

        for (int i = ogeler.Count - 1; i >= 0; i--) kart.Controls.Add(ogeler[i]);
        return kart;
    }

    private static Control KucukBaslik(string metin, char sembol, Color renk)
    {
        var p = new Panel { Dock = DockStyle.Top, Height = 30 };
        p.Controls.Add(new Label
        {
            Text = metin, Dock = DockStyle.Fill, Font = Tema.KartBaslik, ForeColor = Tema.Metin,
            TextAlign = ContentAlignment.MiddleLeft
        });
        p.Controls.Add(new PictureBox
        {
            Image = Tema.Ikon(sembol, renk, 20), Dock = DockStyle.Left, Width = 28,
            SizeMode = PictureBoxSizeMode.CenterImage
        });
        return p;
    }

    private static Control Bosluk(int yukseklik) => new Panel { Dock = DockStyle.Top, Height = yukseklik };

    // ---------------- Veri ----------------

    public void Yenile()
    {
        _kurslar = _kursServis.Listele();
        _ogrenciler = _ogrenciServis.Listele();
        _kayitlar = _kayitServis.Listele();

        object? secili = _ogrenci.EditValue;
        Ui.LookupBagla(_ogrenci, _ogrenciler, nameof(Ogrenci.TamAd), nameof(Ogrenci.Id), "Öğrenci");
        _ogrenci.Properties.NullText = "Öğrenci seçin...";
        // Secili ogrenci baska bir ekrandan silinmis olabilir.
        _ogrenci.EditValue = secili != null && _ogrenciler.Any(o => o.Id == Convert.ToInt32(secili)) ? secili : null;
        OgrenciBilgisiGoster();
    }

    private void OgrenciBilgisiGoster()
    {
        if (_ogrenci.EditValue == null) { _ogrenciBilgi.Text = ""; return; }
        int id = Convert.ToInt32(_ogrenci.EditValue);
        var o = _ogrenciler.FirstOrDefault(x => x.Id == id);
        if (o == null) { _ogrenciBilgi.Text = ""; return; }
        int kayit = _kayitlar.Count(k => k.OgrenciId == id && k.Durum != KayitDurumu.Iptal);
        _ogrenciBilgi.Text = $"{o.Yas} yaş  •  {o.Sehir}  •  {kayit} aktif/tamamlanan kayıt";
    }

    // ---------------- Sohbet akisi ----------------

    private void Karsilama()
    {
        _sohbet.Ekle(BalonTuru.Asistan,
            "Merhaba! Ben **Kurs Asistanı**. Kurs kataloğunuzu biliyorum ve size yardımcı olabilirim.\n" +
            "- Kontenjan, ücret ve tarih sorularını yanıtlayabilirim\n" +
            "- Sağdaki panelden bir öğrenci seçerek **kişiye özel kurs önerisi** alabilirsiniz\n" +
            "Aşağıya sorunuzu yazın veya hızlı sorulardan birine tıklayın.");
    }

    private void SohbetiSifirla()
    {
        IstegiBirak();
        Mesgul(false);
        _gecmis.Clear();
        _sohbet.Temizle();
        Karsilama();
        _soru.Focus();
    }

    // Suren istegi iptal eder ve sahipsiz birakir; Calistir sonucu artik ekrana yazmaz.
    private void IstegiBirak()
    {
        var iptal = _iptal;
        _iptal = null;
        iptal?.Cancel();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            IstegiBirak();
            _yaziyorZamanlayici.Dispose();
        }
        base.Dispose(disposing);
    }

    private async Task Sor(string soru)
    {
        soru = soru.Trim();
        if (soru.Length == 0 || _iptal != null) return;
        _soru.Text = "";
        _sohbet.Ekle(BalonTuru.Kullanici, soru);

        // Gecmis, yeni soru eklenmeden once gonderilir (soru ayrica eklenir).
        var gecmisKopya = _gecmis.ToList();
        await Calistir(iptal => _ai.AsistanYanitla(soru, _kurslar, gecmisKopya, iptal), soru);
    }

    private async Task OneriAl()
    {
        if (_iptal != null) return;
        int? id = _ogrenci.EditValue == null ? null : Convert.ToInt32(_ogrenci.EditValue);
        var ogrenci = _ogrenciler.FirstOrDefault(o => o.Id == id);
        if (ogrenci == null)
        {
            _sohbet.Ekle(BalonTuru.Hata, "Öneri almak için önce sağ panelden bir **öğrenci** seçin.");
            return;
        }

        var gecmis = _kayitlar.Where(k => k.OgrenciId == id).ToList();
        string istek = $"{ogrenci.TamAd} için kurs önerisi istiyorum.";
        _sohbet.Ekle(BalonTuru.Kullanici, istek);

        await Calistir(iptal => _ai.KursOnerisiAl(ogrenci, gecmis, _kurslar, iptal), istek);
    }

    // Ortak akis: "yaziyor" balonu, iptal destegi, hata balonu ve sohbet gecmisi.
    private async Task Calistir(Func<CancellationToken, Task<string>> istek, string kullaniciMetni)
    {
        using var iptal = new CancellationTokenSource();
        _iptal = iptal;
        var yaziyor = _sohbet.Ekle(BalonTuru.Asistan, "Yazıyor");
        Mesgul(true);

        var tur = BalonTuru.Hata;
        string sonuc;
        try
        {
            sonuc = await istek(iptal.Token);
            tur = BalonTuru.Asistan;
        }
        catch (OperationCanceledException)
        {
            sonuc = "İstek durduruldu.";
        }
        catch (IslemKuraliException ex)
        {
            sonuc = ex.Message;
        }
        catch (Exception ex)
        {
            sonuc = "Beklenmeyen hata: " + ex.Message;
        }

        // Bu sirada "Yeni Sohbet"e basildiysa sonuc eski sohbete aittir, yok sayilir.
        if (_iptal != iptal) return;

        _iptal = null;
        _sohbet.Kaldir(yaziyor);
        _sohbet.Ekle(tur, sonuc);
        if (tur == BalonTuru.Asistan)
        {
            _gecmis.Add(new SohbetMesaji(true, kullaniciMetni));
            _gecmis.Add(new SohbetMesaji(false, sonuc));
        }
        Mesgul(false);
        _soru.Focus();
    }

    private int _nokta;
    private MesajSatiri? YaziyorBalonu => _sohbet.Controls.OfType<MesajSatiri>().LastOrDefault();

    private void YaziyorAnimasyonu()
    {
        _nokta = (_nokta + 1) % 4;
        if (YaziyorBalonu is { } b && b.Metin.StartsWith("Yazıyor"))
            b.Metin = "Yazıyor" + new string('.', _nokta);
    }

    private void Mesgul(bool mesgul)
    {
        if (mesgul) _yaziyorZamanlayici.Start(); else _yaziyorZamanlayici.Stop();
        _durum.Text = mesgul ? "● Yanıt hazırlanıyor..." : "● Hazır" + (_ai.SonKullanilanModel is { } m ? $"  •  {m}" : "");
        _durum.ForeColor = mesgul ? Tema.Uyari : Tema.Basari;
        _gonderBtn.Text = mesgul ? "Durdur" : "Gönder";
        Tema.Boya(_gonderBtn, mesgul ? Tema.Tehlike : Tema.Birincil, mesgul ? '' : Tema.Sembol.Gonder);
        _oneriBtn.Enabled = !mesgul;
        foreach (var b in _hizliButonlar) b.Enabled = !mesgul;
    }
}
