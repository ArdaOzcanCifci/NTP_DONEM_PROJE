using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using NTP_FINAL_PROJE.DataAccess;
using NTP_FINAL_PROJE.UI;

namespace NTP_FINAL_PROJE
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.SetDefaultFont(new Font("Segoe UI", 9.25F));
            WindowsFormsSettings.SetPerMonitorDpiAware();
            GC.KeepAlive(typeof(DevExpress.UserSkins.BonusSkins)); // BonusSkins assembly'sini yukleyip skinleri kaydettirir
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
            WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.75F);
            DevExpress.XtraGrid.Localization.GridLocalizer.Active = new Ui.TrGridLocalizer();

            try
            {
                using var db = DbContextFactory.Create();
                if (!db.Database.CanConnect())
                {
                    XtraMessageBox.Show(
                        "PostgreSQL veritabanina baglanilamadi.\n\n" +
                        "1. PostgreSQL servisinin calistigindan emin olun.\n" +
                        "2. appsettings.json icindeki baglanti dizesini kontrol edin.\n" +
                        "3. database/kurs_yonetim.sql dosyasini calistirarak veritabanini olusturun.",
                        "Veritabani Hatasi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Baslatma Hatasi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Application.Run(new MainForm());
        }
    }
}