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
    private readonly CheckEdit _aktif = new() { Text = "Kurs aktif" };

    public KursPage()
    {
        var (grid, view) = Ui.GridOlustur();
        _view = view;

        Ui.Kolon(_view, "Id", "No", 50);
        Ui.Kolon(_view, "Ad", "Kurs Adi", 200);
        Ui.Kolon(_view, "Kategori", "Kategori", 110);
        Ui.Kolon(_view, "Egitmen", "Egitmen", 150);
        Ui.Kolon(_view, "Ucret", "Ucret (TL)", 90, "para");
        Ui.Kolon(_view, "Kontenjan", "Kontenjan", 80);
        Ui.Kolon(_view, "Dolu", "Kayitli", 70);
        Ui.Kolon(_view, "BaslangicTarihi", "Baslangic", 95, "tarih");
        Ui.Kolon(_view, "BitisTarihi", "Bitis", 95, "tarih");
        Ui.Kolon(_view, "Aktif", "Aktif", 60);

        var panel = new EditorPaneli();
        panel.Ekle("Kurs Adi", _ad);
        _aciklama.Properties.ScrollBars = ScrollBars.Vertical;
        panel.Ekle("Aciklama", _aciklama);
        _kategori.Properties.Items.AddRange(Enum.GetNames<KursKategorisi>());
        _kategori.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        panel.Ekle("Kategori", _kategori);
        panel.Ekle("Egitmen", _egitmen);
        _ucret.Properties.IsFloatValue = true;
        _ucret.Properties.MaxValue = 1_000_000;
        _ucret.Properties.Increment = 50;
        panel.Ekle("Ucret (TL)", _ucret);
        _kontenjan.Properties.IsFloatValue = false;
        _kontenjan.Properties.MinValue = 1;
        _kontenjan.Properties.MaxValue = 500;
        panel.Ekle("Kontenjan", _kontenjan);
        panel.Ekle("Baslangic Tarihi", _baslangic);
        panel.Ekle("Bitis Tarihi", _bitis);
        panel.Ekle("", _aktif);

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
        _kurslar = _servis.Listele();
        var egitmenler = _egitmenServis.Listele();

        Ui.LookupBagla(_egitmen, egitmenler, nameof(Egitmen.TamAd), nameof(Egitmen.Id), "Egitmen");

        _view.GridControl.DataSource = _kurslar.Select(k => new
        {
            k.Id,
            k.Ad,
            Kategori = k.Kategori.ToString(),
            Egitmen = k.Egitmen?.TamAd ?? "",
            k.Ucret,
            k.Kontenjan,
            Dolu = k.AktifKayitSayisi,
            k.BaslangicTarihi,
            k.BitisTarihi,
            k.Aktif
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
        if (id == null) throw new IslemKuraliException("Guncellenecek kursu listeden secin.");
        var kurs = EditorlerdenOku();
        kurs.Id = id.Value;
        _servis.Guncelle(kurs);
        Yenile();
        Ui.Bilgi("Kurs guncellendi.");
    }

    private void Sil()
    {
        int? id = SeciliId();
        if (id == null) throw new IslemKuraliException("Silinecek kursu listeden secin.");
        if (!Ui.Onay("Secili kurs silinsin mi?")) return;
        _servis.Sil(id.Value);
        Yenile();
    }
}