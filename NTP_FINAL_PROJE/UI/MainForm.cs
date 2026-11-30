using DevExpress.XtraTab;

namespace NTP_FINAL_PROJE.UI;

public class MainForm : Form
{
    private readonly XtraTabControl _sekmeler = new() { Dock = DockStyle.Fill };

    public MainForm()
    {
        Text = "Egitim / Kurs Yonetim Sistemi";
        ClientSize = new Size(1250, 760);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 640);

        SekmeEkle("Ozet", new DashboardPage());
        SekmeEkle("Kurslar", new KursPage());
        SekmeEkle("Egitmenler", new EgitmenPage());
        SekmeEkle("Ogrenciler", new OgrenciPage());
        SekmeEkle("Kayitlar", new KayitPage());
        SekmeEkle("AI Asistan", new AsistanPage());

        _sekmeler.SelectedPageChanged += (_, _) =>
        {
            if (_sekmeler.SelectedTabPage?.Controls[0] is IYenilenebilir sayfa)
                Ui.HataYakala(sayfa.Yenile);
        };

        Controls.Add(_sekmeler);
    }

    private void SekmeEkle(string baslik, UserControl icerik)
    {
        var sayfa = new XtraTabPage { Text = baslik };
        icerik.Dock = DockStyle.Fill;
        icerik.Padding = new Padding(12);
        sayfa.Controls.Add(icerik);
        _sekmeler.TabPages.Add(sayfa);
    }
}