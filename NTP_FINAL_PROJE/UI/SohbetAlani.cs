using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using DevExpress.XtraEditors;

namespace NTP_FINAL_PROJE.UI;

public enum BalonTuru
{
    Kullanici,
    Asistan,
    Hata
}

// Sohbet mesajlarini balonlar halinde alt alta dizen, kaydirilabilir alan.
internal class SohbetAlani : Panel
{
    private readonly List<MesajSatiri> _satirlar = new();

    public SohbetAlani()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        AutoScroll = true;
        BackColor = Tema.Renk("#F8F9FC");
        Padding = new Padding(18, 14, 18, 14);
    }

    public MesajSatiri Ekle(BalonTuru tur, string metin)
    {
        var satir = new MesajSatiri(tur, metin);
        _satirlar.Add(satir);
        Controls.Add(satir);
        Yerlestir();
        return satir;
    }

    public void Kaldir(MesajSatiri satir)
    {
        _satirlar.Remove(satir);
        Controls.Remove(satir);
        satir.Dispose();
        Yerlestir();
    }

    public void Temizle()
    {
        foreach (var s in _satirlar) { Controls.Remove(s); s.Dispose(); }
        _satirlar.Clear();
        Yerlestir();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Yerlestir();
    }

    // Tum satirlari yeni genislige gore yeniden hesaplar ve en alta kaydirir.
    public void Yerlestir()
    {
        if (_satirlar.Count == 0) return;
        SuspendLayout();
        int genislik = ClientSize.Width - Padding.Horizontal;
        int y = Padding.Top + AutoScrollPosition.Y;
        foreach (var s in _satirlar)
        {
            s.Hesapla(Math.Max(240, genislik));
            s.Location = new Point(Padding.Left, y);
            y += s.Height + 12;
        }
        ResumeLayout();
        // En alta kaydir (deger otomatik olarak sinirlanir).
        AutoScrollPosition = new Point(0, y - AutoScrollPosition.Y + Padding.Bottom);
    }
}

// Tek bir mesaj satiri: (asistan icin) avatar + balon + saat.
internal class MesajSatiri : Control
{
    private const int AvatarBoyut = 34;
    private const int Ic = 12;

    private readonly BalonTuru _tur;
    private readonly LabelControl _etiket = new();
    private readonly Label _saat = new();
    private readonly ContextMenuStrip _menu = new();
    private Rectangle _balon;
    private string _metin;

    public MesajSatiri(BalonTuru tur, string metin)
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        _tur = tur;
        _metin = metin;
        BackColor = Color.Transparent;

        _etiket.AllowHtmlString = true;
        _etiket.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _etiket.Appearance.Font = new Font("Segoe UI", 10F);
        _etiket.Appearance.ForeColor = tur == BalonTuru.Kullanici ? Color.White
            : tur == BalonTuru.Hata ? Tema.Renk("#991B1B") : Tema.Metin;
        _etiket.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _etiket.Appearance.BackColor = Color.Transparent;
        _etiket.Appearance.Options.UseFont = true;
        _etiket.Appearance.Options.UseForeColor = true;
        _etiket.Appearance.Options.UseBackColor = true;
        _etiket.Appearance.Options.UseTextOptions = true;
        _etiket.Text = HtmlYap(metin);

        _saat.Text = DateTime.Now.ToString("HH:mm");
        _saat.Font = new Font("Segoe UI", 7.75F);
        _saat.ForeColor = Tema.IkincilMetin;
        _saat.AutoSize = true;
        _saat.BackColor = Color.Transparent;

        Controls.Add(_etiket);
        Controls.Add(_saat);

        _menu.Items.Add("Metni kopyala", null, (_, _) => Clipboard.SetText(_metin));
        ContextMenuStrip = _menu;
        _etiket.ContextMenuStrip = _menu;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _menu.Dispose();
        base.Dispose(disposing);
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Metin
    {
        get => _metin;
        set
        {
            _metin = value;
            _etiket.Text = HtmlYap(value);
            if (Parent != null) Hesapla(Width);
            Invalidate();
        }
    }

    // Verilen satir genisligine gore balon boyutunu ve konumlari hesaplar.
    public void Hesapla(int satirGenisligi)
    {
        bool sag = _tur == BalonTuru.Kullanici;
        int solBosluk = sag ? 0 : AvatarBoyut + 10;
        int azami = Math.Min(680, (int)((satirGenisligi - solBosluk) * 0.78));

        int dogal = 0;
        foreach (string satir in DuzMetin(_metin).Split('\n'))
            dogal = Math.Max(dogal, TextRenderer.MeasureText(satir, _etiket.Appearance.Font).Width);
        int metinGenisligi = Math.Max(40, Math.Min(azami, dogal + 6));

        _etiket.Width = metinGenisligi;
        int balonG = metinGenisligi + Ic * 2;
        int balonY = _etiket.Height + Ic * 2 - 4;

        int x = sag ? satirGenisligi - balonG : solBosluk;
        _balon = new Rectangle(x, 0, balonG, balonY);
        _etiket.Location = new Point(x + Ic, Ic - 2);
        _saat.Location = sag
            ? new Point(_balon.Right - _saat.PreferredWidth - 2, _balon.Bottom + 3)
            : new Point(_balon.X + 2, _balon.Bottom + 3);

        Size = new Size(satirGenisligi, _balon.Bottom + 3 + _saat.PreferredHeight);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_tur != BalonTuru.Kullanici)
        {
            var avatar = new Rectangle(0, 0, AvatarBoyut, AvatarBoyut);
            Color renk = _tur == BalonTuru.Hata ? Tema.Tehlike : Tema.Birincil;
            using (var lg = new LinearGradientBrush(avatar, renk, Tema.Mor, 45F))
                g.FillEllipse(lg, avatar);
            char sembol = _tur == BalonTuru.Hata ? '' : Tema.Sembol.Robot;
            var ikon = Tema.Ikon(sembol, Color.White, 20);
            g.DrawImage(ikon, avatar.X + (AvatarBoyut - 20) / 2, avatar.Y + (AvatarBoyut - 20) / 2);
        }

        Color zemin = _tur switch
        {
            BalonTuru.Kullanici => Tema.Birincil,
            BalonTuru.Hata => Tema.Renk("#FEF2F2"),
            _ => Color.White
        };
        Color cerceve = _tur switch
        {
            BalonTuru.Kullanici => Tema.Birincil,
            BalonTuru.Hata => Tema.Renk("#FECACA"),
            _ => Tema.Kenar
        };

        var r = _balon with { Width = _balon.Width - 1, Height = _balon.Height - 1 };
        using var yol = BalonYolu(r, 14, _tur == BalonTuru.Kullanici);
        using var firca = new SolidBrush(zemin);
        using var kalem = new Pen(cerceve);
        g.FillPath(firca, yol);
        g.DrawPath(kalem, yol);
    }

    // Kullanici balonunun sag ust, asistan balonunun sol ust kosesi sivri cizilir.
    private static GraphicsPath BalonYolu(Rectangle r, int y, bool sag)
    {
        int d = y * 2;
        var p = new GraphicsPath();
        if (sag) p.AddArc(r.X, r.Y, d, d, 180, 90); else p.AddLine(r.X, r.Y + 4, r.X + 4, r.Y);
        if (!sag) p.AddArc(r.Right - d, r.Y, d, d, 270, 90); else p.AddLine(r.Right - 4, r.Y, r.Right, r.Y + 4);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // *egik* metin (kalin icin kullanilan ** haric).
    private const string EgikDeseni = @"(?<![\*\w])\*(?!\s)(.+?)(?<!\s)\*(?!\*)";

    // Modelin markdown ciktisini DevExpress HTML etiketlerine cevirir.
    private static string HtmlYap(string metin)
    {
        var satirlar = metin.Replace("\r", "").Replace("<", "‹").Replace(">", "›").Split('\n');
        for (int i = 0; i < satirlar.Length; i++)
        {
            string s = satirlar[i];
            var madde = Regex.Match(s, @"^(\s*)[\*\-]\s+(.*)$");
            if (madde.Success) s = madde.Groups[1].Value + "  •  " + madde.Groups[2].Value;
            s = Regex.Replace(s, @"^#{1,6}\s*(.*)$", "<b>$1</b>");
            s = Regex.Replace(s, @"\*\*(.+?)\*\*", "<b>$1</b>");
            s = Regex.Replace(s, EgikDeseni, "<i>$1</i>");
            s = s.Replace("`", "");
            satirlar[i] = s;
        }
        return string.Join("<br>", satirlar);
    }

    // Olcum icin etiketsiz duz metin.
    private static string DuzMetin(string metin)
    {
        metin = Regex.Replace(metin.Replace("\r", ""), @"^([ \t]*)[\*\-][ \t]+", "$1  •  ", RegexOptions.Multiline);
        metin = Regex.Replace(metin, @"\*\*|^#{1,6}\s*|`", "", RegexOptions.Multiline);
        return Regex.Replace(metin, EgikDeseni, "$1");
    }
}
