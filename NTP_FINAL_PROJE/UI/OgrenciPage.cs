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

        Ui.Kolon(_view, "Id", "No", 45, "orta");
        Ui.Kolon(_view, "Ad", "Ad", 120);
        Ui.Kolon(_view, "Soyad", "Soyad", 120);
        Ui.Kolon(_view, "Email", "E-posta", 180);
        Ui.Kolon(_view, "Telefon", "Telefon", 110);
        Ui.Kolon(_view, "DogumTarihi", "Doğum Tarihi", 105, "tarih");
        Ui.Kolon(_view, "Yas", "Yaş", 50, "orta");
        Ui.Kolon(_view, "Sehir", "Şehir", 100);
        Ui.Kolon(_view, "KayitSayisi", "Satın Aldığı Kurs", 110, "orta");

        var panel = new EditorPaneli("Öğrenci Bilgileri", "Kurs satın alan öğrencinin kişisel ve iletişim bilgileri.");
        _ad.Properties.MaxLength = AlanSinirlari.KisiAd;
        _soyad.Properties.MaxLength = AlanSinirlari.KisiAd;
        _email.Properties.MaxLength = AlanSinirlari.Email;
        _telefon.Properties.MaxLength = AlanSinirlari.Telefon;
        _sehir.Properties.MaxLength = AlanSinirlari.Sehir;
        panel.Ekle("Ad", _ad);
        panel.Ekle("Soyad", _soyad);
        panel.Ekle("E-posta", _email);
        panel.Ekle("Telefon", _telefon);
        panel.Ekle("Doğum Tarihi", _dogumTarihi);
        panel.Ekle("Şehir", _sehir);

        panel.CrudButonlari(Yenile, Ekle, Guncelle, Sil);

        Ui.SayfaKur(this, Ui.GridAlani(grid, "Öğrenci Listesi", (_, _) => Temizle()), panel);

        Ui.SecimIzle(_view, Doldur);
        Ui.HataYakala(Yenile);
    }

    public void Yenile()
    {
        int? secili = SeciliId();
        _ogrenciler = _servis.Listele();
        var satirlar = _ogrenciler.Select(o => new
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

        if (Ui.ListeyiYukle(_view, satirlar, secili)) Doldur(); else Temizle();
    }

    private int? SeciliId() => Ui.SeciliId(_view);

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
        Ui.YeniKayitModu(_view, true);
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
        Ui.Bilgi("Öğrenci eklendi.");
    }

    private void Guncelle()
    {
        int? id = SeciliId();
        if (id == null) throw new IslemKuraliException("Güncellenecek öğrenciyi listeden seçin.");
        var ogrenci = EditorlerdenOku();
        ogrenci.Id = id.Value;
        _servis.Guncelle(ogrenci);
        Yenile();
        Ui.Bilgi("Öğrenci güncellendi.");
    }

    private void Sil()
    {
        int? id = SeciliId();
        if (id == null) throw new IslemKuraliException("Silinecek öğrenciyi listeden seçin.");
        if (!Ui.Onay("Seçili öğrenci silinsin mi?")) return;
        _servis.Sil(id.Value);
        Yenile();
    }
}