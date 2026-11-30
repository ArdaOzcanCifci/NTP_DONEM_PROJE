using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.UI;

public class EgitmenPage : UserControl, IYenilenebilir
{
    private readonly EgitmenService _servis = new();
    private List<Egitmen> _egitmenler = new();

    private readonly GridView _view;
    private readonly TextEdit _ad = new();
    private readonly TextEdit _soyad = new();
    private readonly TextEdit _email = new();
    private readonly TextEdit _telefon = new();
    private readonly TextEdit _brans = new();
    private readonly MemoEdit _biyografi = new() { Height = 80 };

    public EgitmenPage()
    {
        var (grid, view) = Ui.GridOlustur();
        _view = view;

        Ui.Kolon(_view, "Id", "No", 50);
        Ui.Kolon(_view, "Ad", "Ad", 120);
        Ui.Kolon(_view, "Soyad", "Soyad", 120);
        Ui.Kolon(_view, "Email", "E-posta", 180);
        Ui.Kolon(_view, "Telefon", "Telefon", 110);
        Ui.Kolon(_view, "Brans", "Brans", 140);
        Ui.Kolon(_view, "KursSayisi", "Kurs Sayisi", 80);
        Ui.Kolon(_view, "Rol", "Rol Bilgisi", 180);

        var panel = new EditorPaneli();
        panel.Ekle("Ad", _ad);
        panel.Ekle("Soyad", _soyad);
        panel.Ekle("E-posta", _email);
        panel.Ekle("Telefon", _telefon);
        panel.Ekle("Brans", _brans);
        _biyografi.Properties.ScrollBars = ScrollBars.Vertical;
        panel.Ekle("Biyografi", _biyografi);

        panel.Buton("Yeni", (_, _) => Temizle());
        panel.Buton("Yenile", (_, _) => Ui.HataYakala(Yenile));
        panel.Buton("Ekle", (_, _) => Ui.HataYakala(Ekle));
        panel.Buton("Guncelle", (_, _) => Ui.HataYakala(Guncelle));
        panel.Buton("Sil", (_, _) => Ui.HataYakala(Sil));

        Controls.Add(grid);
        Controls.Add(panel);

        _view.FocusedRowChanged += (_, _) => Doldur();
        Ui.HataYakala(Yenile);
    }

    public void Yenile()
    {
        _egitmenler = _servis.Listele();
        _view.GridControl.DataSource = _egitmenler.Select(e => new
        {
            e.Id,
            e.Ad,
            e.Soyad,
            e.Email,
            e.Telefon,
            e.Brans,
            KursSayisi = e.Kurslar.Count,
            Rol = e.RolBilgisi()
        }).ToList();

        if (_view.RowCount > 0) _view.FocusedRowHandle = 0; else Temizle();
    }

    private int? SeciliId()
    {
        if (_view.FocusedRowHandle < 0) return null;
        return Convert.ToInt32(_view.GetFocusedRowCellValue("Id"));
    }

    private void Doldur()
    {
        int? id = SeciliId();
        if (id == null) return;
        var egitmen = _egitmenler.FirstOrDefault(e => e.Id == id);
        if (egitmen == null) return;

        _ad.Text = egitmen.Ad;
        _soyad.Text = egitmen.Soyad;
        _email.Text = egitmen.Email;
        _telefon.Text = egitmen.Telefon;
        _brans.Text = egitmen.Brans;
        _biyografi.Text = egitmen.Biyografi;
    }

    private void Temizle()
    {
        _ad.Text = _soyad.Text = _email.Text = _telefon.Text = _brans.Text = _biyografi.Text = "";
    }

    private Egitmen EditorlerdenOku() => new()
    {
        Ad = _ad.Text.Trim(),
        Soyad = _soyad.Text.Trim(),
        Email = _email.Text.Trim(),
        Telefon = _telefon.Text.Trim(),
        Brans = _brans.Text.Trim(),
        Biyografi = _biyografi.Text.Trim()
    };

    private void Ekle()
    {
        _servis.Ekle(EditorlerdenOku());
        Yenile();
        Ui.Bilgi("Egitmen eklendi.");
    }

    private void Guncelle()
    {
        int? id = SeciliId();
        if (id == null) throw new IslemKuraliException("Guncellenecek egitmeni listeden secin.");
        var egitmen = EditorlerdenOku();
        egitmen.Id = id.Value;
        _servis.Guncelle(egitmen);
        Yenile();
        Ui.Bilgi("Egitmen guncellendi.");
    }

    private void Sil()
    {
        int? id = SeciliId();
        if (id == null) throw new IslemKuraliException("Silinecek egitmeni listeden secin.");
        if (!Ui.Onay("Secili egitmen silinsin mi?")) return;
        _servis.Sil(id.Value);
        Yenile();
    }
}