using DevExpress.Utils;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;

namespace NTP_FINAL_PROJE.UI;

// Ana pencere: solda AccordionControl menusu, sagda baslik seridi ve NavigationFrame icinde sayfalar.
public class MainForm : XtraForm
{
    private readonly AccordionControl _menu = new();
    private readonly NavigationFrame _cerceve = new();
    private readonly Label _baslik = new();
    private readonly Label _aciklama = new();
    private readonly PictureBox _baslikIkon = new();

    // Her menu ogesine ait sayfa bilgisi (generic Dictionary).
    private readonly Dictionary<AccordionControlElement, (NavigationPage Sayfa, string Aciklama, char Sembol, Color Vurgu)>
        _sayfalar = new();

    public MainForm()
    {
        Text = "KursPro - Eğitim / Kurs Yönetim Sistemi";
        ClientSize = new Size(1340, 820);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1100, 680);
        WindowState = FormWindowState.Maximized;
        // Exe'ye gomulu uygulama ikonu (Resources/kurspro.ico) baslik cubugunda ve gorev cubugunda kullanilir.
        IconOptions.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        // --- Sol menu ---
        var yan = new Panel { Dock = DockStyle.Left, Width = 236, BackColor = Color.White };
        var cizgi = new Panel { Dock = DockStyle.Right, Width = 1, BackColor = Tema.Kenar };
        yan.Controls.Add(_menu);
        yan.Controls.Add(LogoAlani());
        yan.Controls.Add(AltBilgi());
        yan.Controls.Add(cizgi);

        _menu.Dock = DockStyle.Fill;
        _menu.AllowItemSelection = true;
        _menu.ShowFilterControl = ShowFilterControl.Never;
        _menu.ScrollBarMode = ScrollBarMode.Auto;
        _menu.Appearance.AccordionControl.BackColor = Color.White;
        _menu.Appearance.AccordionControl.Options.UseBackColor = true;
        _menu.Appearance.Item.Normal.Font = new Font("Segoe UI", 10.5F);
        _menu.Appearance.Item.Normal.ForeColor = Tema.Metin;
        _menu.Appearance.Item.Normal.Options.UseFont = true;
        _menu.Appearance.Item.Normal.Options.UseForeColor = true;
        _menu.Appearance.Item.Hovered.Font = new Font("Segoe UI", 10.5F);
        _menu.Appearance.Item.Hovered.Options.UseFont = true;
        _menu.Appearance.Item.Pressed.Font = new Font("Segoe UI Semibold", 10.5F);
        _menu.Appearance.Item.Pressed.ForeColor = Tema.Birincil;
        _menu.Appearance.Item.Pressed.Options.UseFont = true;
        _menu.Appearance.Item.Pressed.Options.UseForeColor = true;
        _menu.Appearance.Group.Normal.Font = new Font("Segoe UI Semibold", 8.25F);
        _menu.Appearance.Group.Normal.ForeColor = Tema.IkincilMetin;
        _menu.Appearance.Group.Normal.Options.UseFont = true;
        _menu.Appearance.Group.Normal.Options.UseForeColor = true;

        // --- Sag taraf: baslik seridi + sayfa cercevesi ---
        var sag = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Arkaplan, Padding = new Padding(24, 0, 24, 20) };
        _cerceve.Dock = DockStyle.Fill;
        _cerceve.BackColor = Tema.Arkaplan;
        _cerceve.TransitionType = DevExpress.Utils.Animation.Transitions.Fade;
        _cerceve.AllowTransitionAnimation = DefaultBoolean.True;
        // Varsayilan gecis ~1 sn (1000 kare x 1 ms); daha akici his icin ~250 ms'ye indirildi.
        _cerceve.TransitionAnimationProperties.FrameCount = 250;
        sag.Controls.Add(_cerceve);
        sag.Controls.Add(BaslikSeridi());

        Controls.Add(sag);
        Controls.Add(yan);

        var genel = Grup("GENEL");
        var ozet = SayfaEkle(genel, "Özet Panel", "Kurs merkezinin genel durumu ve kategori bazlı özet",
            Tema.Sembol.Ana, Tema.Birincil, new DashboardPage());
        var yonetim = Grup("YÖNETİM");
        SayfaEkle(yonetim, "Kurslar", "Eğitimleri ekleyin, düzenleyin ve aktiflik durumunu yönetin",
            Tema.Sembol.Kurs, Tema.Bilgi, new KursPage());
        SayfaEkle(yonetim, "Eğitmenler", "Kurslarda ders veren eğitmenlerin bilgileri",
            Tema.Sembol.Egitmen, Tema.Mor, new EgitmenPage());
        SayfaEkle(yonetim, "Öğrenciler", "Kurslara kayıt olan öğrencilerin bilgileri",
            Tema.Sembol.Ogrenci, Tema.Basari, new OgrenciPage());
        SayfaEkle(yonetim, "Kayıtlar", "Öğrencilerin satın aldığı eğitimler, durum ve notları",
            Tema.Sembol.Kayit, Tema.Uyari, new KayitPage());
        var ai = Grup("YAPAY ZEKA");
        SayfaEkle(ai, "AI Asistan", "Yapay zeka destekli kurs danışmanı ve sohbet asistanı",
            Tema.Sembol.Robot, Tema.Mor, new AsistanPage());

        _menu.ElementClick += (_, e) =>
        {
            if (e.Element.Style == ElementStyle.Item) Ac(e.Element);
        };
        Ac(ozet);
    }

    private AccordionControlElement Grup(string metin)
    {
        var grup = new AccordionControlElement(ElementStyle.Group) { Text = metin, Expanded = true };
        _menu.Elements.Add(grup);
        return grup;
    }

    private AccordionControlElement SayfaEkle(AccordionControlElement grup, string baslik, string aciklama,
        char sembol, Color vurgu, UserControl icerik)
    {
        var oge = new AccordionControlElement(ElementStyle.Item) { Text = baslik, Height = 42 };
        oge.ImageOptions.Image = Tema.Ikon(sembol, vurgu, 20);
        grup.Elements.Add(oge);

        var sayfa = new NavigationPage { Caption = baslik, BackColor = Tema.Arkaplan };
        icerik.Dock = DockStyle.Fill;
        icerik.BackColor = Tema.Arkaplan;
        sayfa.Controls.Add(icerik);
        _cerceve.Pages.Add(sayfa);

        _sayfalar[oge] = (sayfa, aciklama, sembol, vurgu);
        return oge;
    }

    private void Ac(AccordionControlElement oge)
    {
        if (!_sayfalar.TryGetValue(oge, out var bilgi)) return;
        _menu.SelectElement(oge);
        _baslik.Text = oge.Text;
        _aciklama.Text = bilgi.Aciklama;
        _baslikIkon.Image = Tema.Ikon(bilgi.Sembol, bilgi.Vurgu, 26);
        _baslikIkon.BackColor = Tema.Karistir(bilgi.Vurgu, Color.White, 0.86);
        _cerceve.SelectedPage = bilgi.Sayfa;

        if (bilgi.Sayfa.Controls.Count > 0 && bilgi.Sayfa.Controls[0] is IYenilenebilir yenilenebilir)
            Ui.HataYakala(yenilenebilir.Yenile);
    }

    private Control BaslikSeridi()
    {
        var serit = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Tema.Arkaplan };

        _baslikIkon.Size = new Size(50, 50);
        _baslikIkon.Location = new Point(0, 22);
        _baslikIkon.SizeMode = PictureBoxSizeMode.CenterImage;
        using (var yol = Tema.YuvarlakDikdortgen(new Rectangle(0, 0, 50, 50), 14))
            _baslikIkon.Region = new Region(yol);

        _baslik.Font = Tema.Baslik;
        _baslik.ForeColor = Tema.Metin;
        _baslik.AutoSize = true;
        _aciklama.Font = Tema.AltBaslik;
        _aciklama.ForeColor = Tema.IkincilMetin;
        _aciklama.AutoSize = true;
        var yazilar = Tema.Yigin(_baslik, _aciklama);
        yazilar.Location = new Point(62, 20);

        var tarih = new Label
        {
            Text = DateTime.Today.ToString("dd MMMM yyyy, dddd", new System.Globalization.CultureInfo("tr-TR")),
            Font = Tema.Kalin,
            ForeColor = Tema.IkincilMetin,
            AutoSize = false,
            Dock = DockStyle.Right,
            Width = 260,
            TextAlign = ContentAlignment.MiddleRight
        };

        serit.Controls.Add(_baslikIkon);
        serit.Controls.Add(yazilar);
        serit.Controls.Add(tarih);
        return serit;
    }

    private static Control LogoAlani()
    {
        var alan = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Color.White };
        var logo = new PictureBox
        {
            Image = Tema.Ikon(Tema.Sembol.Kurs, Color.White, 24),
            SizeMode = PictureBoxSizeMode.CenterImage,
            BackColor = Tema.Birincil,
            Size = new Size(42, 42),
            Location = new Point(20, 26)
        };
        using (var yol = Tema.YuvarlakDikdortgen(new Rectangle(0, 0, 42, 42), 11))
            logo.Region = new Region(yol);

        alan.Controls.Add(logo);
        var yazilar = Tema.Yigin(
            new Label { Text = "KursPro", Font = new Font("Segoe UI Semibold", 15F), ForeColor = Tema.Metin, AutoSize = true },
            new Label { Text = "Eğitim Yönetim Paneli", Font = new Font("Segoe UI", 8.5F), ForeColor = Tema.IkincilMetin, AutoSize = true });
        yazilar.Location = new Point(72, 22);
        alan.Controls.Add(yazilar);
        return alan;
    }

    private static Control AltBilgi()
    {
        var alan = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = Color.White, Padding = new Padding(14, 8, 14, 14) };
        var kutu = new KartPanel
        {
            Dock = DockStyle.Fill, Zemin = Tema.BirincilAcik, Cerceve = Tema.BirincilAcik, Yaricap = 10,
            Padding = new Padding(10, 0, 6, 0)
        };
        kutu.Controls.Add(new Label
        {
            Text = "Yapay zeka destekli", Dock = DockStyle.Fill, Font = Tema.Kalin, ForeColor = Tema.BirincilKoyu,
            TextAlign = ContentAlignment.MiddleLeft
        });
        kutu.Controls.Add(new PictureBox
        {
            Image = Tema.Ikon(Tema.Sembol.Ampul, Tema.Birincil, 18), SizeMode = PictureBoxSizeMode.CenterImage,
            Dock = DockStyle.Left, Width = 28
        });
        alan.Controls.Add(kutu);
        return alan;
    }
}
