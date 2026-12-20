using System.Drawing.Drawing2D;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.UI;

public interface IYenilenebilir
{
    void Yenile();
}

public enum ButonTuru
{
    Birincil,
    Basari,
    Tehlike,
    Ikincil
}

internal static class Ui
{
    // Enum degerlerinin ekranda gorunen Turkce karsiliklari (sira enum sirasiyla aynidir).
    public static readonly string[] KategoriAdlari = { "Yazılım", "Tasarım", "İşletme", "Yabancı Dil", "Kişisel Gelişim" };
    public static readonly string[] DurumAdlari = { "Aktif", "Tamamlandı", "İptal" };

    public static string Ad(KursKategorisi k) => KategoriAdlari[(int)k];
    public static string Ad(KayitDurumu d) => DurumAdlari[(int)d];

    // Durum rozetlerinin renkleri (metin -> renk).
    private static readonly Dictionary<string, Color> RozetRenkleri = new()
    {
        ["Aktif"] = Tema.Basari,
        ["Tamamlandı"] = Tema.Bilgi,
        ["İptal"] = Tema.Tehlike,
        ["Pasif"] = Tema.IkincilMetin,
        ["Dolu"] = Tema.Uyari
    };

    public static (GridControl Grid, GridView View) GridOlustur()
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        var view = new GridView();
        grid.MainView = view;
        grid.ViewCollection.Add(view);
        view.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False;
        view.OptionsView.ColumnAutoWidth = true;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.RowHeight = 38;
        view.ColumnPanelRowHeight = 40;

        view.Appearance.HeaderPanel.Font = new Font("Segoe UI Semibold", 9F);
        view.Appearance.HeaderPanel.ForeColor = Tema.IkincilMetin;
        view.Appearance.HeaderPanel.Options.UseFont = true;
        view.Appearance.HeaderPanel.Options.UseForeColor = true;
        view.Appearance.Row.Font = Tema.Normal;
        view.Appearance.Row.ForeColor = Tema.Metin;
        view.Appearance.Row.Options.UseFont = true;
        view.Appearance.Row.Options.UseForeColor = true;
        view.Appearance.EvenRow.BackColor = Tema.Renk("#FAFBFE");
        view.Appearance.EvenRow.Options.UseBackColor = true;
        foreach (var a in new[] { view.Appearance.FocusedRow, view.Appearance.SelectedRow, view.Appearance.HideSelectionRow })
        {
            a.BackColor = Tema.BirincilAcik;
            a.ForeColor = Tema.Metin;
            a.Options.UseBackColor = true;
            a.Options.UseForeColor = true;
        }

        view.OptionsFind.AlwaysVisible = true;
        view.OptionsFind.ShowFindButton = false;
        view.OptionsFind.ShowClearButton = false;
        view.OptionsFind.FindNullPrompt = "Listede ara...";
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.FocusRectStyle = DrawFocusRectStyle.None;

        view.CustomDrawCell += RozetCiz;
        return (grid, view);
    }

    public static void Kolon(GridView view, string alan, string baslik, int genislik = 0, string bicim = "")
    {
        var kolon = view.Columns.AddField(alan);
        kolon.Caption = baslik;
        kolon.VisibleIndex = view.Columns.Count - 1;
        if (genislik > 0) kolon.Width = genislik;
        if (bicim == "tarih")
        {
            kolon.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            kolon.DisplayFormat.FormatString = "dd.MM.yyyy";
        }
        else if (bicim == "para")
        {
            kolon.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            kolon.DisplayFormat.FormatString = "#,##0.00 ₺";
        }
        else if (bicim == "rozet")
        {
            kolon.Tag = "rozet";
            kolon.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            kolon.AppearanceCell.Options.UseTextOptions = true;
        }
        else if (bicim == "yuzde")
        {
            // 0-100 arasi degeri ilerleme cubugu olarak gosterir (orn. kurs doluluk orani).
            var cubuk = new RepositoryItemProgressBar
            {
                ShowTitle = true,
                PercentView = true,
                Minimum = 0,
                Maximum = 100,
                StartColor = Tema.Birincil,
                EndColor = Tema.Mor,
                ProgressViewStyle = DevExpress.XtraEditors.Controls.ProgressViewStyle.Solid
            };
            cubuk.LookAndFeel.UseDefaultLookAndFeel = false;
            cubuk.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
            view.GridControl.RepositoryItems.Add(cubuk);
            kolon.ColumnEdit = cubuk;
        }
        else if (bicim == "orta")
        {
            kolon.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            kolon.AppearanceCell.Options.UseTextOptions = true;
        }
    }

    // "rozet" bicimli hucreleri renkli, yuvarlak bir etiket olarak cizer.
    private static void RozetCiz(object? sender, DevExpress.XtraGrid.Views.Base.RowCellCustomDrawEventArgs e)
    {
        if (!Equals(e.Column.Tag, "rozet")) return;
        string metin = e.DisplayText;
        if (!RozetRenkleri.TryGetValue(metin, out var renk)) return;

        e.DefaultDraw();
        var font = Tema.Kalin;
        var boyut = TextRenderer.MeasureText(metin, font);
        int g = boyut.Width + 18, y = Math.Min(e.Bounds.Height - 10, boyut.Height + 6);
        var r = new Rectangle(e.Bounds.X + (e.Bounds.Width - g) / 2, e.Bounds.Y + (e.Bounds.Height - y) / 2, g, y);

        e.Cache.FillRectangle(e.Appearance.GetBackColor(e.Cache), e.Bounds);
        var eski = e.Graphics.SmoothingMode;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var yol = Tema.YuvarlakDikdortgen(r, y / 2))
        using (var firca = new SolidBrush(Tema.Karistir(renk, Color.White, 0.85)))
            e.Graphics.FillPath(firca, yol);
        e.Graphics.SmoothingMode = eski;
        TextRenderer.DrawText(e.Graphics, metin, font, r, Tema.Karistir(renk, Color.Black, 0.25),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        e.Handled = true;
    }

    public static void LookupBagla(LookUpEdit edit, object veri, string display, string value, string baslik)
    {
        edit.Properties.DataSource = veri;
        edit.Properties.DisplayMember = display;
        edit.Properties.ValueMember = value;
        edit.Properties.NullText = "Seçiniz";
        edit.Properties.ShowHeader = false;
        edit.Properties.ShowFooter = false;
        edit.Properties.Columns.Clear();
        edit.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(display, baslik));
    }

    public static void HataYakala(Action islem)
    {
        try
        {
            islem();
        }
        catch (IslemKuraliException ex)
        {
            XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            // Veritabani hatalarinda asil neden ic istisnadadir.
            XtraMessageBox.Show("Beklenmeyen hata: " + ex.GetBaseException().Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // "Yeni Kayit" modu: GridView odaktaki satiri tamamen birakmaya izin vermedigi icin mod ayrica tutulur.
    // Bu modda satir vurgusu kapanir ve SeciliId null doner; Guncelle/Sil onceki kayda uygulanmaz.
    public static void YeniKayitModu(GridView view, bool acik)
    {
        view.Tag = acik;
        view.OptionsSelection.EnableAppearanceFocusedRow = !acik;
        view.OptionsSelection.EnableAppearanceHideSelection = !acik;
    }

    public static bool YeniKayitModunda(GridView view) => view.Tag is true;

    public static int? SeciliId(GridView view)
    {
        if (YeniKayitModunda(view) || view.FocusedRowHandle < 0) return null;
        return Convert.ToInt32(view.GetFocusedRowCellValue("Id"));
    }

    // Satir secilince formu doldurur ve yeni kayit modundan cikar (ayni satira yeniden tiklansa bile).
    public static void SecimIzle(GridView view, Action doldur)
    {
        view.FocusedRowChanged += (_, e) =>
        {
            if (e.FocusedRowHandle < 0) return;
            YeniKayitModu(view, false);
            doldur();
        };
        view.RowClick += (_, _) =>
        {
            if (!YeniKayitModunda(view)) return;
            YeniKayitModu(view, false);
            doldur();
        };
    }

    // Listeyi yeniler, ayni kaydi (yoksa ilk satiri) secili birakir. Satir kalmadiysa false doner.
    public static bool ListeyiYukle(GridView view, object veri, int? seciliId)
    {
        view.GridControl.DataSource = veri;
        if (view.RowCount == 0) return false;
        int satir = seciliId == null ? GridControl.InvalidRowHandle : view.LocateByValue("Id", seciliId.Value);
        view.FocusedRowHandle = satir >= 0 ? satir : 0;
        YeniKayitModu(view, false);
        return true;
    }

    public static bool Onay(string mesaj) =>
        XtraMessageBox.Show(mesaj, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            == DialogResult.Yes;

    public static void Bilgi(string mesaj) =>
        XtraMessageBox.Show(mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);

    // Grid uzerindeki Find/ara metinlerini Turkcelestirir.
    public class TrGridLocalizer : DevExpress.XtraGrid.Localization.GridLocalizer
    {
        public override string GetLocalizedString(DevExpress.XtraGrid.Localization.GridStringId id)
        {
            return id switch
            {
                DevExpress.XtraGrid.Localization.GridStringId.FindControlFindButton => "Ara",
                DevExpress.XtraGrid.Localization.GridStringId.FindControlClearButton => "Temizle",
                DevExpress.XtraGrid.Localization.GridStringId.FindControlNextButton => "Sonraki",
                DevExpress.XtraGrid.Localization.GridStringId.FindControlPrevButton => "Önceki",
                DevExpress.XtraGrid.Localization.GridStringId.FindNullPrompt => "Listede ara...",
                DevExpress.XtraGrid.Localization.GridStringId.MenuColumnFindFilterShow => "Arama Panelini Göster",
                DevExpress.XtraGrid.Localization.GridStringId.MenuColumnFindFilterHide => "Arama Panelini Gizle",
                _ => base.GetLocalizedString(id)
            };
        }
    }

    // Grid'i baslik, kayit sayisi ve "Yeni" butonu olan bir kartin icine yerlestirir.
    public static Control GridAlani(GridControl grid, string baslik, EventHandler yeniTikla)
    {
        var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(1, 1, 1, 10) };
        var arac = new Panel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(18, 12, 14, 12) };

        var sayac = new Label { Font = new Font("Segoe UI", 8.75F), ForeColor = Tema.IkincilMetin, AutoSize = true };
        var yazilar = Tema.Yigin(
            new Label { Text = baslik, Font = Tema.KartBaslik, ForeColor = Tema.Metin, AutoSize = true }, sayac);
        yazilar.Location = new Point(18, 8);

        var btn = Tema.Boya(new SimpleButton { Text = "Yeni Kayıt", Dock = DockStyle.Right, Width = 130 },
            Tema.Birincil, Tema.Sembol.Ekle);
        btn.Click += yeniTikla;

        if (grid.MainView is GridView view)
            view.RowCountChanged += (_, _) => sayac.Text = $"{view.RowCount} kayıt listeleniyor";

        arac.Controls.Add(yazilar);
        arac.Controls.Add(btn);
        kart.Controls.Add(grid);
        kart.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Tema.Kenar });
        kart.Controls.Add(arac);
        return kart;
    }

    // Sayfayi sol (grid karti) ve sag (editor karti) olarak, aralarinda bosluk birakarak kurar.
    public static void SayfaKur(UserControl sayfa, Control sol, Control sag)
    {
        sayfa.Controls.Add(sol);
        sayfa.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 16 });
        sayfa.Controls.Add(sag);
    }
}

// Sag taraftaki kart gorunumlu editor paneli: ustte baslik, ortada kaydirilabilir alanlar,
// altta sabit CRUD butonlari. Etiket + kontrol ciftlerini otomatik dizer.
internal class EditorPaneli : KartPanel
{
    private const int Sol = 20;
    private const int EditorGenislik = 290;
    private readonly Panel _alanlar = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly Panel _butonlar = new() { Dock = DockStyle.Bottom, Height = 118 };
    private int _y = 4;
    private int _butonSayisi;

    public EditorPaneli(string baslik, string aciklama)
    {
        Dock = DockStyle.Right;
        Width = 340;
        Padding = new Padding(1, 1, 1, 8);

        var ust = new Panel { Dock = DockStyle.Top, Height = 90 };
        var yazilar = Tema.Yigin(
            new Label { Text = baslik, Font = Tema.KartBaslik, ForeColor = Tema.Metin, AutoSize = true },
            new Label
            {
                Text = aciklama, Font = new Font("Segoe UI", 8.75F), ForeColor = Tema.IkincilMetin,
                AutoSize = true, MaximumSize = new Size(EditorGenislik, 0)
            });
        yazilar.Location = new Point(Sol, 14);
        ust.Controls.Add(yazilar);
        ust.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Tema.Kenar });

        _butonlar.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Tema.Kenar });

        Controls.Add(_alanlar);
        Controls.Add(_butonlar);
        Controls.Add(ust);
        _alanlar.Padding = new Padding(0, 12, 0, 0);
    }

    public T Ekle<T>(string baslik, T editor) where T : Control
    {
        if (baslik.Length > 0)
        {
            var etiket = new Label
            {
                Text = baslik,
                Location = new Point(Sol, _y + 10),
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 8.75F),
                ForeColor = Tema.IkincilMetin
            };
            _alanlar.Controls.Add(etiket);
            _y += etiket.PreferredHeight + 4;
        }
        editor.Location = new Point(Sol, _y + 10);
        editor.Width = EditorGenislik;
        _alanlar.Controls.Add(editor);
        _y += editor.Height + 14;
        return editor;
    }

    public SimpleButton Buton(string metin, EventHandler tikla, ButonTuru tur = ButonTuru.Ikincil, char? sembol = null)
    {
        var buton = new SimpleButton
        {
            Text = metin,
            Width = (EditorGenislik - 10) / 2,
            Height = 40,
            Location = new Point(Sol + (_butonSayisi % 2) * ((EditorGenislik + 10) / 2), 14 + (_butonSayisi / 2) * 50)
        };
        if (tur == ButonTuru.Ikincil) Tema.IkincilBoya(buton, sembol);
        else Tema.Boya(buton, tur switch
        {
            ButonTuru.Basari => Tema.Basari,
            ButonTuru.Tehlike => Tema.Tehlike,
            _ => Tema.Birincil
        }, sembol);
        buton.Click += tikla;
        _butonlar.Controls.Add(buton);
        _butonSayisi++;
        return buton;
    }

    // Standart dort CRUD butonunu ekler.
    public void CrudButonlari(Action yenile, Action ekle, Action guncelle, Action sil, string ekleMetni = "Ekle")
    {
        Buton(ekleMetni, (_, _) => Ui.HataYakala(ekle), ButonTuru.Basari, Tema.Sembol.Ekle);
        Buton("Güncelle", (_, _) => Ui.HataYakala(guncelle), ButonTuru.Birincil, Tema.Sembol.Kaydet);
        Buton("Yenile", (_, _) => Ui.HataYakala(yenile), ButonTuru.Ikincil, Tema.Sembol.Yenile);
        Buton("Sil", (_, _) => Ui.HataYakala(sil), ButonTuru.Tehlike, Tema.Sembol.Sil);
    }
}
