using System.IO;
using DevExpress.XtraEditors;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PcBuilder.Business.Extensions;
using PcBuilder.DataAccess.Context;
using PcBuilder.DataAccess.Extensions;
using PcBuilder.DataAccess.Seed;
using PcBuilder.UI.Helpers;
using PcBuilder.UI.Views;

namespace PcBuilder.UI;

internal static class Program
{
    /// <summary>
    /// The main entry point for the application.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Apply modern Windows 11 WXI vector skin with crisp Sharpness Light palette by default.
        WindowsFormsSettings.AllowRoundedWindowCorners = DevExpress.Utils.DefaultBoolean.True;
        UiThemeHelper.ApplyLightPalette();

        var appSettingsPath = ResolveAppSettingsPath();
        if (appSettingsPath is null)
        {
            XtraMessageBox.Show(
                "Yapılandırma dosyası (appsettings.json) bulunamadı.\n\n" +
                "Lütfen 'PcBuilder.UI/appsettings.example.json' dosyasını 'appsettings.json' olarak kopyalayıp " +
                "yerel PostgreSQL bağlantı bilgilerinizi tanımlayın.",
                "Yapılandırma Eksik",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        IConfiguration configuration;
        try
        {
            configuration = new ConfigurationBuilder()
                .SetBasePath(Path.GetDirectoryName(appSettingsPath)!)
                .AddJsonFile(Path.GetFileName(appSettingsPath), optional: false, reloadOnChange: false)
                .Build();

            if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection")))
            {
                XtraMessageBox.Show(
                    "'appsettings.json' içinde 'ConnectionStrings:DefaultConnection' değeri boş veya eksik.\n" +
                    "Lütfen PostgreSQL bağlantı cümlenizi kontrol edin.",
                    "Geçersiz Yapılandırma",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(
                $"Yapılandırma dosyası (appsettings.json) okunurken hata oluştu:\n\n{ex.Message}",
                "Yapılandırma Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddDataAccess(configuration);
        services.AddBusiness(configuration);

        // Register MainForm shell and transient views (each view uses IServiceScopeFactory per action to isolate DbContext instances).
        services.AddSingleton<MainForm>();
        services.AddTransient<DashboardView>();
        services.AddTransient<CustomersView>();
        services.AddTransient<RepairTicketsView>();
        services.AddTransient<PartsInventoryView>();
        services.AddTransient<PcBuilderView>();

        using var serviceProvider = services.BuildServiceProvider();

        // Run idempotent database seeder inside a dedicated startup scope before opening MainForm.
        using (var seedScope = serviceProvider.CreateScope())
        {
            try
            {
                var dbContext = seedScope.ServiceProvider.GetRequiredService<AppDbContext>();
                DbSeeder.SeedAsync(dbContext).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    "PostgreSQL veritabanına bağlanılamadı veya başlangıç verileri yüklenemedi.\n\n" +
                    "Lütfen şunları kontrol edin:\n" +
                    "1. Yerel PostgreSQL servisinin çalıştığından emin olun.\n" +
                    "2. 'dotnet ef database update' komutuyla 'pcbuilder_db' tablolarının oluşturulduğunu doğrulayın.\n" +
                    "3. 'appsettings.json' içindeki kullanıcı adı ve şifrenizi kontrol edin.\n\n" +
                    $"Teknik Detay: {ex.Message}",
                    "Veritabanı Bağlantı Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }
        }

        var mainForm = serviceProvider.GetRequiredService<MainForm>();
        Application.Run(mainForm);
    }

    private static string? ResolveAppSettingsPath()
    {
        var baseDirCandidate = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (File.Exists(baseDirCandidate))
        {
            return baseDirCandidate;
        }

        var current = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (current is not null)
        {
            var directCandidate = Path.Combine(current.FullName, "appsettings.json");
            if (File.Exists(directCandidate))
            {
                return directCandidate;
            }

            var uiSubdirCandidate = Path.Combine(current.FullName, "PcBuilder.UI", "appsettings.json");
            if (File.Exists(uiSubdirCandidate))
            {
                return uiSubdirCandidate;
            }

            current = current.Parent;
        }

        return null;
    }
}
