using System.Drawing.Drawing2D;
using System.Drawing.Text;
using DevExpress.XtraEditors;

namespace NTP_FINAL_PROJE.UI;

// Uygulamanin renk paleti, yazi tipleri ve ortak stil yardimcilari tek yerde toplanir.
internal static class Tema
{
    public static readonly Color Birincil = Renk("#4F46E5");
    public static readonly Color BirincilKoyu = Renk("#4338CA");
    public static readonly Color BirincilAcik = Renk("#EEF2FF");
    public static readonly Color Arkaplan = Renk("#F4F6FB");
    public static readonly Color Kart = Color.White;
    public static readonly Color Kenar = Renk("#E5E7EB");
    public static readonly Color Metin = Renk("#1F2937");
    public static readonly Color IkincilMetin = Renk("#6B7280");
    public static readonly Color Basari = Renk("#10B981");
    public static readonly Color Uyari = Renk("#F59E0B");
    public static readonly Color Tehlike = Renk("#EF4444");
    public static readonly Color Bilgi = Renk("#0EA5E9");
    public static readonly Color Mor = Renk("#8B5CF6");

    public static readonly Font Baslik = new("Segoe UI Semibold", 17F);
    public static readonly Font AltBaslik = new("Segoe UI", 9.5F);
    public static readonly Font KartBaslik = new("Segoe UI Semibold", 11F);
    public static readonly Font Normal = new("Segoe UI", 9.75F);
    public static readonly Font Kalin = new("Segoe UI Semibold", 9.75F);

    // Segoe ikon fontundaki bazi semboller.
    public static class Sembol
    {
        public const char Ana = '';
        public const char Kurs = '';
        public const char Egitmen = '';
        public const char Ogrenci = '';
        public const char Kayit = '';
        public const char Robot = '';
        public const char Gonder = '';
        public const char Yenile = '';
        public const char Ekle = '';
        public const char Kaydet = '';
        public const char Sil = '';
        public const char Ampul = '';
        public const char Temizle = '';
        public const char Takvim = '';
        public const char Para = '';
        public const char Onay = '';
        public const char Sohbet = '';
    }

    private static readonly string IkonFontu =
        new InstalledFontCollection().Families.Any(f => f.Name == "Segoe Fluent Icons")
            ? "Segoe Fluent Icons"
            : "Segoe MDL2 Assets";

    private static readonly Dictionary<(char, int, int), Image> IkonOnbellek = new();

    public static Color Renk(string hex) => ColorTranslator.FromHtml(hex);

    public static Color Karistir(Color a, Color b, double oran) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * oran), (int)(a.G + (b.G - a.G) * oran), (int)(a.B + (b.B - a.B) * oran));

    // Ikon fontundan istenen renkte ve boyutta bir resim uretir (sonuc onbellekte tutulur).
    public static Image Ikon(char sembol, Color renk, int boyut = 18)
    {
        var anahtar = (sembol, renk.ToArgb(), boyut);
        if (IkonOnbellek.TryGetValue(anahtar, out var hazir)) return hazir;

        var bmp = new Bitmap(boyut, boyut);
        using (var g = Graphics.FromImage(bmp))
        using (var font = new Font(IkonFontu, boyut * 0.72F, GraphicsUnit.Pixel))
        using (var firca = new SolidBrush(renk))
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(sembol.ToString(), font, firca, new RectangleF(0, 0, boyut, boyut), bicim);
        }
        IkonOnbellek[anahtar] = bmp;
        return bmp;
    }

    // Ust uste iki etiketi (baslik + aciklama) DPI'dan bagimsiz sekilde dizer.
    public static FlowLayoutPanel Yigin(params Control[] ogeler)
    {
        var yigin = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        foreach (var o in ogeler)
        {
            o.Margin = new Padding(0, 0, 0, 2);
            yigin.Controls.Add(o);
        }
        return yigin;
    }

    public static GraphicsPath YuvarlakDikdortgen(Rectangle r, int yaricap)
    {
        int d = yaricap * 2;
        var yol = new GraphicsPath();
        if (yaricap <= 0) { yol.AddRectangle(r); return yol; }
        yol.AddArc(r.X, r.Y, d, d, 180, 90);
        yol.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        yol.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    // Butonu verilen vurgu rengiyle (dolu, beyaz yazili) boyar ve istege bagli ikon ekler.
    public static SimpleButton Boya(SimpleButton b, Color renk, char? sembol = null)
    {
        b.Appearance.BackColor = renk;
        b.Appearance.ForeColor = Color.White;
        b.Appearance.Font = Kalin;
        b.Appearance.Options.UseBackColor = true;
        b.Appearance.Options.UseForeColor = true;
        b.Appearance.Options.UseFont = true;
        b.AppearanceHovered.BackColor = Karistir(renk, Color.Black, 0.12);
        b.AppearanceHovered.Options.UseBackColor = true;
        b.AppearancePressed.BackColor = Karistir(renk, Color.Black, 0.22);
        b.AppearancePressed.Options.UseBackColor = true;
        b.Cursor = Cursors.Hand;
        if (sembol.HasValue) IkonEkle(b, sembol.Value, Color.White);
        return b;
    }

    // Beyaz zeminli, ikincil (cerceveli) buton gorunumu.
    public static SimpleButton IkincilBoya(SimpleButton b, char? sembol = null)
    {
        b.Appearance.Font = Kalin;
        b.Appearance.ForeColor = Metin;
        b.Appearance.Options.UseFont = true;
        b.Appearance.Options.UseForeColor = true;
        b.Cursor = Cursors.Hand;
        if (sembol.HasValue) IkonEkle(b, sembol.Value, Birincil);
        return b;
    }

    private static void IkonEkle(SimpleButton b, char sembol, Color renk)
    {
        b.ImageOptions.Image = Ikon(sembol, renk, 16);
        b.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        b.ImageOptions.ImageToTextIndent = 8;
    }
}

// Yuvarlak koseli, ince cerceveli beyaz kart paneli.
internal class KartPanel : Panel
{
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int Yaricap { get; set; } = 12;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color Zemin { get; set; } = Tema.Kart;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color Cerceve { get; set; } = Tema.Kenar;

    public KartPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Padding = new Padding(16);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Arkaplan);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var yol = Tema.YuvarlakDikdortgen(r, Yaricap);
        using var firca = new SolidBrush(Zemin);
        using var kalem = new Pen(Cerceve);
        e.Graphics.FillPath(firca, yol);
        e.Graphics.DrawPath(kalem, yol);
    }

    // Icerdeki kontroller kendi arka planlarini kartin rengiyle boyasin.
    public override Color BackColor { get => Zemin; set => Zemin = value; }
}
