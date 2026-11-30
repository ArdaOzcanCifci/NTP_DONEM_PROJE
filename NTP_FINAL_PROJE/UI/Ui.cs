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
        view.OptionsView.ColumnAutoWidth = false;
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
        Controls.Add(new Label { Text = baslik, Location = new Point(12, _y), AutoSize = true });
        editor.Location = new Point(12, _y + 24);
        editor.Width = 306;
        Controls.Add(editor);
        _y += editor.Height + 36;
        return editor;
    }

    public SimpleButton Buton(string metin, EventHandler tikla)
    {
        var buton = new SimpleButton
        {
            Text = metin,
            Width = 145,
            Height = 34,
            Location = new Point(12 + (_butonSayisi % 2) * 161, _y + (_butonSayisi / 2) * 42)
        };
        buton.Click += tikla;
        Controls.Add(buton);
        _butonSayisi++;
        return buton;
    }
}