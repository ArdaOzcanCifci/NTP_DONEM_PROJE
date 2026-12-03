using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using NTP_FINAL_PROJE.Business;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.UI;

public class KursPage : UserControl, IYenilenebilir
{
    private readonly KursService _servis = new();
    private readonly EgitmenService _egitmenServis = new();
    private List<Kurs> _kurslar = new();

    private readonly GridView _view;
    private readonly TextEdit _ad = new();
    private readonly MemoEdit _aciklama = new() { Height = 64 };
    private readonly ComboBoxEdit _kategori = new();
    private readonly LookUpEdit _egitmen = new();
    private readonly SpinEdit _ucret = new();
    private readonly SpinEdit _kontenjan = new();
    private readonly DateEdit _baslangic = new();
    private readonly DateEdit _bitis = new();
    private readonly CheckEdit _aktif = new() { Text = "Kurs aktif (satışta)" };

    public KursPage()
    {
        var (grid, view) = Ui.GridOlustur();
        _view = view;

        Ui.Kolon(_view, "Id", "No", 45, "orta");
        Ui.Kolon(_view, "Ad", "Kurs Adı", 210);
        Ui.Kolon(_view, "Kategori", "Kategori", 110);
        Ui.Kolon(_view, "Egitmen", "Eğitmen", 140);
        Ui.Kolon(_view, "Ucret", "Ücret", 100, "para");
        Ui.Kolon(_view, "KayitDurumu", "Kayıt / Kont.", 95, "orta");
        Ui.Kolon(_view, "Doluluk", "Doluluk", 120, "yuzde");
        Ui.Kolon(_view, "BaslangicTarihi", "Başlangıç", 95, "tarih");
        Ui.Kolon(_view, "BitisTarihi", "Bitiş", 95, "tarih");
        Ui.Kolon(_view, "Durum", "Durum", 90, "rozet");

        var panel = new EditorPaneli("Kurs Bilgileri", "Listeden bir kurs seçerek düzenleyin veya \"Yeni Kayıt\" ile boş form açın.");
        panel.Ekle("Kurs Adı", _ad);
        _aciklama.Properties.ScrollBars = ScrollBars.Vertical;
        panel.Ekle("Açıklama", _aciklama);
        _kategori.Properties.Items.AddRange(Ui.KategoriAdlari);
        _kategori.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        panel.Ekle("Kategori", _kategori);
        panel.Ekle("Eğitmen", _egitmen);
        _ucret.Properties.IsFloatValue = true;
        _ucret.Properties.MaxValue = 1_000_000;
        _ucret.Properties.Increment = 50;
        panel.Ekle("Ücret (₺)", _ucret);
        _kontenjan.Properties.IsFloatValue = false;
        _kontenjan.Properties.MinValue = 1;
        _kontenjan.Properties.MaxValue = 500;
        panel.Ekle("Kontenjan", _kontenjan);
        panel.Ekle("Başlangıç Tarihi", _baslangic);
        panel.Ekle("Bitiş Tarihi", _bitis);
        panel.Ekle("", _aktif);

        panel.CrudButonlari(Yenile, Ekle, Guncelle, Sil);

        Ui.SayfaKur(this, Ui.GridAlani(grid, "Kurs Listesi", (_, _) => Temizle()), panel);

        _view.FocusedRowChanged += (_, _) => Doldur();
        Ui.HataYakala(Yenile);
    }

    public void Yenile()
    {
        _kurslar = _servis.Listele();
        var egitmenler = _egitmenServis.Listele();

        Ui.LookupBagla(_egitmen, egitmenler, nameof(Egitmen.TamAd), nameof(Egitmen.Id), "Eğitmen");

        _view.GridControl.DataSource = _kurslar.Select(k => new
        {
            k.Id,
            k.Ad,
            Kategori = Ui.Ad(k.Kategori),
            Egitmen = k.Egitmen?.TamAd ?? "",
            k.Ucret,
            KayitDurumu = $"{k.AktifKayitSayisi} / {k.Kontenjan}",
            Doluluk = k.Kontenjan == 0 ? 0 : Math.Min(100, k.AktifKayitSayisi * 100 / k.Kontenjan),
            k.BaslangicTarihi,
            k.BitisTarihi,
            Durum = !k.Aktif ? "Pasif" : k.KalanKontenjan <= 0 ? "Dolu" : "Aktif"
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
        var kurs = _kurslar.FirstOrDefault(k => k.Id == id);
        if (kurs == null) return;

        _ad.Text = kurs.Ad;
        _aciklama.Text = kurs.Aciklama;
        _kategori.SelectedIndex = (int)kurs.Kategori;
        _egitmen.EditValue = kurs.EgitmenId;
        _ucret.Value = kurs.Ucret;
        _kontenjan.Value = kurs.Kontenjan;
        _baslangic.DateTime = kurs.BaslangicTarihi;
        _bitis.DateTime = kurs.BitisTarihi;
        _aktif.Checked = kurs.Aktif;
    }

    private void Temizle()
    {
        _ad.Text = "";
        _aciklama.Text = "";
        _kategori.SelectedIndex = 0;
        _egitmen.EditValue = null;
        _ucret.Value = 0;
        _kontenjan.Value = 10;
        _baslangic.DateTime = DateTime.Today;
        _bitis.DateTime = DateTime.Today.AddMonths(1);
        _aktif.Checked = true;
    }

    private Kurs EditorlerdenOku() => new()
    {
        Ad = _ad.Text.Trim(),
        Aciklama = _aciklama.Text.Trim(),
        Kategori = (KursKategorisi)Math.Max(0, _kategori.SelectedIndex),
        EgitmenId = _egitmen.EditValue == null ? 0 : Convert.ToInt32(_egitmen.EditValue),
        Ucret = _ucret.Value,
        Kontenjan = (int)_kontenjan.Value,
        BaslangicTarihi = _baslangic.DateTime.Date,
        BitisTarihi = _bitis.DateTime.Date,
        Aktif = _aktif.Checked
    };

    private void Ekle()
    {
        _servis.Ekle(EditorlerdenOku());
        Yenile();
        Ui.Bilgi("Kurs eklendi.");
    }

    private void Guncelle()
    {
        int? id = SeciliId();
        if (id == null) throw new IslemKuraliException("Güncellenecek kursu listeden seçin.");
        var kurs = EditorlerdenOku();
        kurs.Id = id.Value;
        _servis.Guncelle(kurs);
        Yenile();
        Ui.Bilgi("Kurs güncellendi.");
    }

    private void Sil()
    {
        int? id = SeciliId();
        if (id == null) throw new IslemKuraliException("Silinecek kursu listeden seçin.");
        if (!Ui.Onay("Seçili kurs silinsin mi?")) return;
        _servis.Sil(id.Value);
        Yenile();
    }
}