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
                VeritabaniKurulum.Hazirla();
            }
            catch (Npgsql.NpgsqlException ex)
            {
                XtraMessageBox.Show(
                    "PostgreSQL veritabanına bağlanılamadı.\n\n" +
                    "1. PostgreSQL'in kurulu ve servisinin çalışır durumda olduğundan emin olun.\n" +
                    "2. Şu dosyadaki sunucu, kullanıcı adı ve parolayı kontrol edin:\n" +
                    Path.Combine(AppContext.BaseDirectory, "appsettings.json") + "\n\n" +
                    "Ayrıntı: " + ex.Message,
                    "Veritabanı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Başlatma Hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Application.Run(new MainForm());
        }
    }
}