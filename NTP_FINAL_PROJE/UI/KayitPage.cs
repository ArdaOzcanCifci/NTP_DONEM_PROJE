using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.UI;

public class KayitPage : UserControl, IYenilenebilir
{
    private readonly KayitService _servis = new();
    private List<Kayit> _kayitlar = new();

    private readonly GridView _view;
    private readonly LookUpEdit _ogrenci = new();
    private readonly LookUpEdit _kurs = new();
    private readonly ComboBoxEdit _durum = new();
    private readonly CheckEdit _notVar = new() { Text = "Not girildi" };
    private readonly SpinEdit _not = new();

    public KayitPage()
    {
        var (grid, view) = Ui.GridOlustur();
        _view = view;

        Ui.Kolon(_view, "Id", "No", 45, "orta");
        Ui.Kolon(_view, "Ogrenci", "Öğrenci", 160);
        Ui.Kolon(_view, "Kurs", "Satın Alınan Kurs", 210);
        Ui.Kolon(_view, "Ucret", "Ücret", 100, "para");
        Ui.Kolon(_view, "KayitTarihi", "Kayıt Tarihi", 100, "tarih");
        Ui.Kolon(_view, "Durum", "Durum", 110, "rozet");
        Ui.Kolon(_view, "Not", "Not", 60, "orta");

        var panel = new EditorPaneli("Kayıt Bilgileri", "Yeni kayıtta öğrenci ve kurs seçilir; mevcut kayıtta durum ve not güncellenir.");
        _durum.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _durum.Properties.Items.AddRange(Ui.DurumAdlari);
        panel.Ekle("Öğrenci", _ogrenci);
        panel.Ekle("Kurs", _kurs);
        panel.Ekle("Durum", _durum);
        panel.Ekle("", _notVar);
        _not.Properties.IsFloatValue = false;
        _not.Properties.MinValue = 0;
        _not.Properties.MaxValue = 100;
        panel.Ekle("Not (0-100)", _not);

        _notVar.CheckedChanged += (_, _) => _not.Enabled = _notVar.Checked;
        panel.CrudButonlari(Yenile, Ekle, Guncelle, Sil, "Kayıt Ekle");

        Ui.SayfaKur(this, Ui.GridAlani(grid, "Kayıt Listesi", (_, _) => Temizle()), panel);

        Ui.SecimIzle(_view, Doldur);
        Ui.HataYakala(Yenile);
    }

    public void Yenile()
    {
        int? secili = SeciliId();
        _kayitlar = _servis.Listele();
        var ogrenciler = new OgrenciService().Listele();
        var kurslar = new KursService().Listele();

        Ui.LookupBagla(_ogrenci, ogrenciler, nameof(Ogrenci.TamAd), nameof(Ogrenci.Id), "Öğrenci");
        Ui.LookupBagla(_kurs, kurslar, nameof(Kurs.Ad), nameof(Kurs.Id), "Kurs");

        var satirlar = _kayitlar.Select(k => new
        {
            k.Id,
            Ogrenci = k.Ogrenci?.TamAd ?? "",
            Kurs = k.Kurs?.Ad ?? "",
            Ucret = k.Kurs?.Ucret ?? 0,
            k.KayitTarihi,
            Durum = Ui.Ad(k.Durum),
            k.Not
        }).ToList();

        if (Ui.ListeyiYukle(_view, satirlar, secili)) Doldur(); else Temizle();
    }

    private int? SeciliId() => Ui.SeciliId(_view);

    private void Doldur()
    {
        int? id = SeciliId();
        if (id == null) return;
        var kayit = _kayitlar.FirstOrDefault(k => k.Id == id);
        if (kayit == null) return;

        FormModu(yeniKayit: false);
        _ogrenci.EditValue = kayit.OgrenciId;
        _kurs.EditValue = kayit.KursId;
        _durum.SelectedIndex = (int)kayit.Durum;
        _notVar.Checked = kayit.Not.HasValue;
        _not.Value = kayit.Not ?? 0;
    }

    private void Temizle()
    {
        Ui.YeniKayitModu(_view, true);
        FormModu(yeniKayit: true);
        _ogrenci.EditValue = null;
        _kurs.EditValue = null;
        _durum.SelectedIndex = 0;
        _notVar.Checked = false;
        _not.Value = 0;
    }

    // Eklemede yalnizca ogrenci/kurs, guncellemede yalnizca durum/not kaydedilir;
    // kaydedilmeyecek alanlar kapatilir.
    private void FormModu(bool yeniKayit)
    {
        _ogrenci.Enabled = _kurs.Enabled = yeniKayit;
        _durum.Enabled = _notVar.Enabled = !yeniKayit;
        _not.Enabled = !yeniKayit && _notVar.Checked;
    }

    private void Ekle()
    {
        if (SeciliId() != null)
            throw new IslemKuraliException("Yeni kayıt eklemek için önce \"Yeni Kayıt\" düğmesine basın.");
        int ogrenciId = _ogrenci.EditValue == null ? 0 : Convert.ToInt32(_ogrenci.EditValue);
        int kursId = _kurs.EditValue == null ? 0 : Convert.ToInt32(_kurs.EditValue);
        _servis.Ekle(ogrenciId, kursId);
        Yenile();
        Ui.Bilgi("Kayıt eklendi.");
    }

    private void Guncelle()
    {
        int? id = SeciliId();
        if (id == null) throw new IslemKuraliException("Güncellenecek kaydı listeden seçin.");
        _servis.Guncelle(id.Value, (KayitDurumu)Math.Max(0, _durum.SelectedIndex),
            _notVar.Checked ? (int)_not.Value : null);
        Yenile();
        Ui.Bilgi("Kayıt güncellendi.");
    }

    private void Sil()
    {
        int? id = SeciliId();
        if (id == null) throw new IslemKuraliException("Silinecek kaydı listeden seçin.");
        if (!Ui.Onay("Seçili kayıt silinsin mi?")) return;
        _servis.Sil(id.Value);
        Yenile();
    }
}