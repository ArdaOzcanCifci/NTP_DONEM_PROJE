using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using NTP_FINAL_PROJE.Business;

namespace NTP_FINAL_PROJE.UI;

public interface IYenilenebilir
{
    void Yenile();
}

internal static class Ui
{
    public static (GridControl Grid, GridView View) GridOlustur()
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        var view = new GridView();
        grid.MainView = view;
        grid.ViewCollection.Add(view);
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ColumnAutoWidth = true;
        view.RowHeight = 28;
        view.Appearance.HeaderPanel.Options.UseTextOptions = true;
        view.Appearance.HeaderPanel.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        view.OptionsFind.AlwaysVisible = true;
        view.OptionsFind.FindNullPrompt = "Ara...";
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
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
            kolon.DisplayFormat.FormatString = "n2";
        }
    }

    public static void LookupBagla(LookUpEdit edit, object veri, string display, string value, string baslik)
    {
        edit.Properties.DataSource = veri;
        edit.Properties.DisplayMember = display;
        edit.Properties.ValueMember = value;
        edit.Properties.NullText = "Seciniz";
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
            XtraMessageBox.Show(ex.Message, "Uyari", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show("Beklenmeyen hata: " + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public static async Task HataYakalaAsync(Func<Task> islem)
    {
        try
        {
            await islem();
        }
        catch (IslemKuraliException ex)
        {
            XtraMessageBox.Show(ex.Message, "Uyari", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show("Beklenmeyen hata: " + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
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
            if (id.ToString().Contains("Find")) return "Ara";
            return base.GetLocalizedString(id);
        }
    }

    // Grid'in ustune "Yeni" butonlu inceden bir arac cubugu yerlestirir.
    public static Panel GridAlani(GridControl grid, EventHandler yeniTikla)
    {
        var orta = new Panel { Dock = DockStyle.Fill };
        var arac = new DevExpress.XtraEditors.PanelControl { Dock = DockStyle.Top, Height = 46 };
        var btn = new SimpleButton { Text = "Yeni", Size = new Size(110, 30), Location = new Point(10, 8) };
        btn.Click += yeniTikla;
        arac.Controls.Add(btn);
        orta.Controls.Add(grid);
        orta.Controls.Add(arac);
        return orta;
    }
}

// Sag taraftaki dikey editor paneli; etiket + kontrol ciftlerini otomatik dizer.
internal class EditorPaneli : Panel
{
    private int _y = 12;
    private int _butonSayisi;

    public EditorPaneli()
    {
        Dock = DockStyle.Right;
        Width = 340;
        AutoScroll = true;
        Padding = new Padding(8);
    }

    public T Ekle<T>(string baslik, T editor) where T : Control
    {
        Controls.Add(new Label
        {
            Text = baslik,
            Location = new Point(12, _y),
            AutoSize = true,
            ForeColor = Color.FromArgb(95, 105, 125)
        });
        editor.Location = new Point(12, _y + 24);
        editor.Width = 306;
        Controls.Add(editor);
        _y += editor.Height + 40;
        return editor;
    }

    public SimpleButton Buton(string metin, EventHandler tikla)
    {
        var buton = new SimpleButton
        {
            Text = metin,
            Width = 148,
            Height = 38,
            Location = new Point(12 + (_butonSayisi % 2) * 158, _y + (_butonSayisi / 2) * 46)
        };
        buton.Click += tikla;
        Controls.Add(buton);
        _butonSayisi++;
        return buton;
    }
}