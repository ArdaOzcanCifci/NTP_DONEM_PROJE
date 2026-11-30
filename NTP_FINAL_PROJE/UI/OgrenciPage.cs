using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.UI;

public class OgrenciPage : UserControl, IYenilenebilir
{
    private readonly OgrenciService _servis = new();
    private List<Ogrenci> _ogrenciler = new();

    private readonly GridView _view;
    private readonly TextEdit _ad = new();
    private readonly TextEdit _soyad = new();
    private readonly TextEdit _email = new();
    private readonly TextEdit _telefon = new();
    private readonly DateEdit _dogumTarihi = new();
    private readonly TextEdit _sehir = new();

    public OgrenciPage()
    {
        var (grid, view) = Ui.GridOlustur();
        _view = view;

        Ui.Kolon(_view, "Id", "No", 50);
        Ui.Kolon(_view, "Ad", "Ad", 120);
        Ui.Kolon(_view, "Soyad", "Soyad", 120);
        Ui.Kolon(_view, "Email", "E-posta", 180);
        Ui.Kolon(_view, "Telefon", "Telefon", 110);
        Ui.Kolon(_view, "DogumTarihi", "Dogum Tarihi", 105, "tarih");
        Ui.Kolon(_view, "Yas", "Yas", 50);
        Ui.Kolon(_view, "Sehir", "Sehir", 100);
        Ui.Kolon(_view, "KayitSayisi", "Kayit Sayisi", 80);

        var panel = new EditorPaneli();
        panel.Ekle("Ad", _ad);
        panel.Ekle("Soyad", _soyad);
        panel.Ekle("E-posta", _email);
        panel.Ekle("Telefon", _telefon);
        panel.Ekle("Dogum Tarihi", _dogumTarihi);
        panel.Ekle("Sehir", _sehir);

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
        _ogrenciler = _servis.Listele();
        _view.GridControl.DataSource = _ogrenciler.Select(o => new
        {
            o.Id,
            o.Ad,
            o.Soyad,
            o.Email,
            o.Telefon,
            o.DogumTarihi,
            o.Yas,
            o.Sehir,
            KayitSayisi = o.Kayitlar.Count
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
        var ogrenci = _ogrenciler.FirstOrDefault(o => o.Id == id);
        if (ogrenci == null) return;

        _ad.Text = ogrenci.Ad;
        _soyad.Text = ogrenci.Soyad;
        _email.Text = ogrenci.Email;
        _telefon.Text = ogrenci.Telefon;
        _dogumTarihi.DateTime = ogrenci.DogumTarihi;
        _sehir.Text = ogrenci.Sehir;
    }

    private void Temizle()
    {
        _ad.Text = _soyad.Text = _email.Text = _telefon.Text = _sehir.Text = "";
        _dogumTarihi.DateTime = DateTime.Today.AddYears(-18);
    }

    private Ogrenci EditorlerdenOku() => new()
    {
        Ad = _ad.Text.Trim(),
        Soyad = _soyad.Text.Trim(),
        Email = _email.Text.Trim(),
        Telefon = _telefon.Text.Trim(),
        DogumTarihi = _dogumTarihi.DateTime.Date,
        Sehir = _sehir.Text.Trim()
    };

    private void Ekle()
    {
        _servis.Ekle(EditorlerdenOku());
        Yenile();
        Ui.Bilgi("Ogrenci eklendi.");
    }

    private void Guncelle()
    {
        int? id = SeciliId();
        if (id == null) throw new IslemKuraliException("Guncellenecek ogrenciyi listeden secin.");
        var ogrenci = EditorlerdenOku();
        ogrenci.Id = id.Value;
        _servis.Guncelle(ogrenci);
        Yenile();
        Ui.Bilgi("Ogrenci guncellendi.");
    }

    private void Sil()
    {
        int? id = SeciliId();
        if (id == null) throw new IslemKuraliException("Silinecek ogrenciyi listeden secin.");
        if (!Ui.Onay("Secili ogrenci silinsin mi?")) return;
        _servis.Sil(id.Value);
        Yenile();
    }
}