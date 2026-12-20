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

        Ui.Kolon(_view, "Id", "No", 45, "orta");
        Ui.Kolon(_view, "Ad", "Ad", 120);
        Ui.Kolon(_view, "Soyad", "Soyad", 120);
        Ui.Kolon(_view, "Email", "E-posta", 180);
        Ui.Kolon(_view, "Telefon", "Telefon", 110);
        Ui.Kolon(_view, "Brans", "Branş", 140);
        Ui.Kolon(_view, "KursSayisi", "Kurs Sayısı", 80, "orta");
        Ui.Kolon(_view, "Rol", "Rol Bilgisi", 170);

        var panel = new EditorPaneli("Eğitmen Bilgileri", "Kurslarda ders veren eğitmenin iletişim ve branş bilgileri.");
        _ad.Properties.MaxLength = AlanSinirlari.KisiAd;
        _soyad.Properties.MaxLength = AlanSinirlari.KisiAd;
        _email.Properties.MaxLength = AlanSinirlari.Email;
        _telefon.Properties.MaxLength = AlanSinirlari.Telefon;
        _brans.Properties.MaxLength = AlanSinirlari.Brans;
        panel.Ekle("Ad", _ad);
        panel.Ekle("Soyad", _soyad);
        panel.Ekle("E-posta", _email);
        panel.Ekle("Telefon", _telefon);
        panel.Ekle("Branş", _brans);
        _biyografi.Properties.ScrollBars = ScrollBars.Vertical;
        panel.Ekle("Biyografi", _biyografi);

        panel.CrudButonlari(Yenile, Ekle, Guncelle, Sil);

        Ui.SayfaKur(this, Ui.GridAlani(grid, "Eğitmen Listesi", (_, _) => Temizle()), panel);

        Ui.SecimIzle(_view, Doldur);
        Ui.HataYakala(Yenile);
    }

    public void Yenile()
    {
        int? secili = SeciliId();
        _egitmenler = _servis.Listele();
        var satirlar = _egitmenler.Select(e => new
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

        if (Ui.ListeyiYukle(_view, satirlar, secili)) Doldur(); else Temizle();
    }

    private int? SeciliId() => Ui.SeciliId(_view);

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
        Ui.YeniKayitModu(_view, true);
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
        Ui.Bilgi("Eğitmen eklendi.");
    }

    private void Guncelle()
    {
        int? id = SeciliId();
        if (id == null) throw new IslemKuraliException("Güncellenecek eğitmeni listeden seçin.");
        var egitmen = EditorlerdenOku();
        egitmen.Id = id.Value;
        _servis.Guncelle(egitmen);
        Yenile();
        Ui.Bilgi("Eğitmen güncellendi.");
    }

    private void Sil()
    {
        int? id = SeciliId();
        if (id == null) throw new IslemKuraliException("Silinecek eğitmeni listeden seçin.");
        if (!Ui.Onay("Seçili eğitmen silinsin mi?")) return;
        _servis.Sil(id.Value);
        Yenile();
    }
}