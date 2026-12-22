using System;
using System.IO;
using System.Windows;
using Repaircafe.Core.Models;
using Repaircafe.Core.Services;
using Repaircafe.Data.Database;
using Repaircafe.Data.Repositories;
using Repaircafe.Data.Services;
using Repaircafe.Core.Abstractions;
using Repaircafe.Print.Printing;
using Repaircafe.Sync.Services;
using Repaircafe.UI.Views;

namespace Repaircafe.UI;

public partial class App : Application
{
    public static string DbPath { get; private set; } = string.Empty;
    public static IAuftragRepository Repository { get; private set; } = null!;
    public static IAktiverRepository AktiverRepository { get; private set; } = null!;
    public static IBenutzerRepository BenutzerRepository { get; private set; } = null!;
    public static IIdGenerator IdGenerator { get; private set; } = null!;
    public static SettingsService SettingsService { get; private set; } = null!;
    public static PrintService PrintService { get; private set; } = null!;
    public static ISyncQueueRepository SyncQueueRepository { get; private set; } = null!;
    public static SyncService SyncService { get; private set; } = null!;

    public static string AktuellerBenutzerName { get; set; } = "Unbekannt";

    static App()
    {
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            var ex = e.ExceptionObject as Exception;
            var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            var errorFile = Path.Combine(desktopPath, "Repaircafe_Absturz.txt");
            File.WriteAllText(errorFile, ex?.ToString() ?? "Unbekannter Fehler");
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Deutsche Kultur für die gesamte App (Dezimaltrennzeichen = Komma, Datum = TT.MM.JJJJ)
        var culture = new System.Globalization.CultureInfo("de-DE");
        System.Threading.Thread.CurrentThread.CurrentCulture = culture;
        System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = culture;
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = culture;

        PdfSharp.Fonts.GlobalFontSettings.UseWindowsFontsUnderWindows = true;

        SettingsService = new SettingsService();

        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        DbPath = Path.Combine(appDataPath, "Repaircafe", "repaircafe.db");
        DatabaseInitializer.Initialize(DbPath);

        Repository = new AuftragRepository(DbPath);
        AktiverRepository = new AktiverRepository(DbPath);
        BenutzerRepository = new BenutzerRepository(DbPath);
        IdGenerator = new IdGenerator(DbPath);
        PrintService = new PrintService();
        SyncQueueRepository = new SyncQueueRepository(DbPath);
        SyncService = new SyncService(SyncQueueRepository, SettingsService.AktuelleEinstellungen);

        // Prüfung: Anonymisierung notwendig? (nur ab Februar)
        bool anonymisierungNotwendig = false;
        if (DateTime.Now.Month >= 2)
        {
            try
            {
                var anonService = new AnonymisierungService(DbPath, Repository);
                int anzahl = anonService.AnzahlZuLoeschenAsync(SettingsService.AktuelleEinstellungen.AnonymisierungMonate)
                                          .GetAwaiter().GetResult();
                anonymisierungNotwendig = anzahl > 0;
            }
            catch
            {
                // Prüfung darf den Start nicht blockieren
            }
        }

        // Login-Fenster anzeigen
        var loginWindow = new LoginWindow(BenutzerRepository, anonymisierungNotwendig);
        var result = loginWindow.ShowDialog();

        if (result == true)
        {
            AktuellerBenutzerName = loginWindow.AktuellerBenutzer?.Benutzername ?? "Unbekannt";

            var mainWindow = new MainWindow(loginWindow);
            mainWindow.Show();

            ShutdownMode = ShutdownMode.OnMainWindowClose;
            MainWindow = mainWindow;
        }
        else
        {
            Shutdown();
        }
    }
}